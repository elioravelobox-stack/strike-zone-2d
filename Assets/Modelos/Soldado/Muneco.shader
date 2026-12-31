// Personajes en 3D de los mapas (PrepararMunecos.cs). Una sola pasada: sol, cielo, brillo del metal y un filo de luz.
Shader "LightWars/Muneco"
{
    Properties
    {
        [NoScaleOffset] _Camuflaje("Camuflaje", 2D) = "black" {}
        [NoScaleOffset] _Colores("Colores de las piezas", 2D) = "white" {}
        _Tela("Tela", Color) = (1, 1, 1, 1)
        _Clara("Mancha clara", Color) = (1, 1, 1, 1)
        _Oscura("Mancha oscura", Color) = (0, 0, 0, 1)
        _Chaleco("Chaleco", Color) = (0.3, 0.3, 0.3, 1)
        _Correaje("Correaje", Color) = (0.2, 0.2, 0.2, 1)
        _Guantes("Guantes", Color) = (0.1, 0.1, 0.1, 1)
        _Borde("Filo de luz", Color) = (0, 0, 0, 1)
        _Jugador("Color del jugador", Color) = (1, 1, 1, 1)
        _Escuadra("Filo de la escuadra", Color) = (0, 0, 0, 0)
        _Sombra("En sombra", Range(0, 1)) = 0
        _Aparece("Protegido", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-10" }

        HLSLINCLUDE
        #include "../Mapas/Mapa.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Tela, _Clara, _Oscura, _Chaleco, _Correaje, _Guantes, _Borde, _Jugador, _Escuadra;
        half _Sombra, _Aparece;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #pragma multi_compile_fragment _ MAPA_SOMBRAS

            TEXTURE2D(_Camuflaje); SAMPLER(sampler_Camuflaje);
            TEXTURE2D(_Colores); SAMPLER(sampler_Colores);

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR; // solo la cuarta cifra: cuánta luz llega a ese rincón
                float2 tela : TEXCOORD0;
                half4 datos : TEXCOORD1; // metal, brillo y qué parte es; 0, las piezas
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 tela : TEXCOORD0;
                half4 datos : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 mirada : TEXCOORD3;
                half4 bruma : TEXCOORD4;
                float3 mundo : TEXCOORD5;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(mundo);
                s.normal = (half3)TransformObjectToWorldNormal(e.normal);
                s.mirada = (half3)normalize(_WorldSpaceCameraPos - mundo);
                s.tela = e.tela;
                s.datos = half4(e.datos.xy, e.color.a, e.datos.w);
                s.bruma = Bruma(mundo);
                s.mundo = mundo;
                return s;
            }

            half4 Punto(Salida s, bool deFrente : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(s.normal);
                half3 v = normalize(s.mirada);
                n = dot(n, v) < 0.0 && !deFrente ? -n : n;

                half3 color;
                half propia = 0.0;
                half parte = round(s.datos.w);
                half4 pieza = SAMPLE_TEXTURE2D(_Colores, sampler_Colores, s.tela);
                half3 c = SAMPLE_TEXTURE2D(_Camuflaje, sampler_Camuflaje, s.tela).rgb;
                if (parte < 0.5)
                {
                    color = pieza.rgb;
                    propia = pieza.a;
                }
                else
                {
                    if (parte < 1.5) // mangas: del color del jugador
                        color = _Jugador.rgb * lerp(lerp(1.0, 1.2, c.r), 0.62, c.g);
                    else if (parte < 2.5)
                        color = lerp(_Chaleco.rgb, _Jugador.rgb * 0.5, 0.45);
                    else if (parte < 3.5)
                        color = lerp(lerp(_Tela.rgb, _Clara.rgb, c.r), _Oscura.rgb, c.g);
                    else
                        color = parte < 4.5 ? _Guantes.rgb : _Correaje.rgb;
                    color *= c.b * c.b * 1.15;
                }

                half libre = s.datos.z;
                half metal = s.datos.x;
                half brillo = s.datos.y;
                half3 l = (half3)_MapaSol.xyz;
                half3 sol = _MapaColorSol.rgb * (lerp(1.0, 0.1, _Sombra) * lerp(0.1, 1.0, SombraEnCuerpo(s.mundo)));
                half3 cielo = lerp(_MapaSuelo.rgb, _MapaCielo.rgb, n.y * 0.5 + 0.5) * (0.35 + 0.65 * libre);
                half nl = saturate(dot(n, l));
                half3 luz = sol * nl * lerp(0.5, 1.0, libre) + cielo;

                // El metal cambia el color plano por reflejos del cielo y del sol.
                half3 r = reflect(-v, n);
                half3 espejo = lerp(_MapaSuelo.rgb * 0.7, _MapaCielo.rgb * 1.7, smoothstep(-0.25, 0.6, r.y));
                espejo = lerp(espejo, CieloReflejado(r, 1.0 - brillo) * 1.7, 0.55 * smoothstep(-0.05, 0.3, r.y));
                half punta = exp2(3.0 + brillo * 6.0);
                half destello = pow(saturate(dot(r, l)), punta) * (0.25 + brillo * brillo * 3.0);
                half nv = saturate(dot(n, v));
                half roce = pow(1.0 - nv, 4.0);
                half3 total = color * luz * (1.0 - 0.72 * metal);
                total += color * espejo * (metal * brillo * 1.25 * libre);
                total += lerp(half3(0.05, 0.05, 0.05), color, metal) * sol * destello;
                total += (_Borde.rgb * 0.35 + _MapaCielo.rgb * 0.35) * roce * libre * (0.4 + 0.6 * saturate(n.y + 0.5));
                total = Revelar(total) + color * propia * 1.3;

                // Por escuadras, el contorno entero va de su color, también a la sombra: se sabe de qué lado es sin fijarse en la ropa.
                half filo = smoothstep(0.52, 1.0, 1.0 - nv) * _Escuadra.a;
                total = lerp(total, _Escuadra.rgb, filo * 0.85);

                // Quien acaba de aparecer late con un brillo claro: todavía no se le puede herir.
                total += _Aparece * (0.25 + 0.75 * roce) * (0.55 + 0.45 * sin(_Time.y * 14.0)) * half3(0.5, 0.75, 1.0);
                return half4(lerp(total, s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }

        // Lo que tapa el sol, para la sombra en vivo de los gráficos altos.
        Pass
        {
            Name "Sombra"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex VerticeSombra
            #pragma fragment PuntoSombra

            float4 VerticeSombra(float4 posicion : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float3 mundo = TransformObjectToWorld(posicion.xyz);
                return LoQueTapa(mundo, TransformObjectToWorldNormal(normal));
            }

            half4 PuntoSombra() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
