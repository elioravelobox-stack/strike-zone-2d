// El cuerpo de los personajes míticos (PrepararMilitares.Miticos.cs): el mismo para todos, con los colores de cada uno y vetas de luz
// que suben por la ropa.
Shader "LightWars/Mitico"
{
    Properties
    {
        [NoScaleOffset] _Partes("Mancha, pliegues, qué parte es y lo que se tiñe", 2D) = "gray" {}
        [NoScaleOffset] _Relieve("Relieve en RG y brillo en B", 2D) = "bump" {}
        _Tela("Tela", Color) = (1, 1, 1, 1)
        _Clara("Mancha clara", Color) = (1, 1, 1, 1)
        _Oscura("Mancha oscura", Color) = (0, 0, 0, 1)
        _Chaleco("Chaleco", Color) = (0.3, 0.3, 0.3, 1)
        _Correaje("Botas", Color) = (0.2, 0.2, 0.2, 1)
        _Guantes("Guantes", Color) = (0.1, 0.1, 0.1, 1)
        _Vena("Vetas de luz", Color) = (0, 0, 0, 1)
        _Tenido("Cuánto se tiñe", Range(0, 1)) = 0.9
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
        half4 _Tela, _Clara, _Oscura, _Chaleco, _Correaje, _Guantes, _Vena, _Borde, _Jugador, _Escuadra;
        half _Tenido, _Sombra, _Aparece;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #pragma multi_compile_fragment _ MAPA_SOMBRAS

            TEXTURE2D(_Partes); SAMPLER(sampler_Partes);
            TEXTURE2D(_Relieve); SAMPLER(sampler_Relieve);

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                float4 tangente : TANGENT;
                float2 dibujo : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 dibujo : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 tangente : TEXCOORD2;
                half3 cruzada : TEXCOORD3;
                half3 mirada : TEXCOORD4;
                half4 bruma : TEXCOORD5;
                float alto : TEXCOORD6;
                float3 mundo : TEXCOORD7;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(mundo);
                s.normal = (half3)TransformObjectToWorldNormal(e.normal);
                s.tangente = (half3)TransformObjectToWorldDir(e.tangente.xyz);
                s.cruzada = cross(s.normal, s.tangente) * (half)(e.tangente.w * GetOddNegativeScale());
                s.mirada = (half3)normalize(_WorldSpaceCameraPos - mundo);
                s.dibujo = e.dibujo;
                s.bruma = Bruma(mundo);
                s.mundo = mundo;
                s.alto = mundo.y;
                return s;
            }

            half4 Punto(Salida s, bool deFrente : SV_IsFrontFace) : SV_Target
            {
                half4 partes = SAMPLE_TEXTURE2D_BIAS(_Partes, sampler_Partes, s.dibujo, -0.5);
                half3 relieve = SAMPLE_TEXTURE2D(_Relieve, sampler_Relieve, s.dibujo).rgb;
                half2 xy = relieve.rg * 2.0 - 1.0;
                half3 lisa = normalize(s.normal) * (deFrente ? 1.0 : -1.0);
                half3 n = normalize(xy.x * s.tangente + xy.y * s.cruzada + lisa * sqrt(saturate(1.0 - dot(xy, xy))));
                half3 v = normalize(s.mirada);

                half m = partes.r;
                half cual = partes.b * 3.0;
                half3 tela = m < 0.5 ? lerp(_Oscura.rgb, _Tela.rgb, m * 2.0) : lerp(_Tela.rgb, _Clara.rgb, m * 2.0 - 1.0);
                half gris = 0.35 + m * 1.1;
                tela = lerp(tela, _Jugador.rgb * gris, partes.a * _Tenido);
                half3 puesto = lerp(_Guantes.rgb * (0.5 + m * 1.3), _Correaje.rgb * (0.45 + m * 1.2), saturate(cual - 2.0));
                half3 color = lerp(lerp(tela, _Chaleco.rgb * (0.4 + m * 1.35), saturate(cual)), puesto, saturate(cual - 1.0)) * (partes.g * 1.7);

                half3 l = (half3)_MapaSol.xyz;
                half3 sol = _MapaColorSol.rgb * (lerp(1.0, 0.1, _Sombra) * lerp(0.1, 1.0, SombraEnCuerpo(s.mundo)));
                half hundido = saturate(dot(n, lisa) * 1.6 - 0.6);
                half3 cielo = lerp(_MapaSuelo.rgb, _MapaCielo.rgb, n.y * 0.5 + 0.5) * (0.55 + 0.45 * hundido);
                half3 luz = sol * saturate(dot(n, l)) + cielo;

                half brillo = relieve.b;
                half nv = saturate(dot(n, v));
                half3 h = normalize(l + v);
                half dureza = exp2(2.0 + brillo * 7.5);
                half destello = pow(saturate(dot(n, h)), dureza) * (dureza + 8.0) * 0.04 * (0.03 + brillo * brillo * 0.5);
                half roce = pow(1.0 - nv, 5.0);
                half3 r = reflect(-v, n);
                half3 espejo = lerp(_MapaSuelo.rgb * 0.7, _MapaCielo.rgb * 1.5, smoothstep(-0.25, 0.6, r.y));

                half3 total = color * luz;
                total += sol * (destello * saturate(dot(n, l) * 4.0));
                total += espejo * (brillo * brillo * (0.05 + 0.6 * roce));
                total += (_Borde.rgb * 0.5 + _MapaCielo.rgb * 0.22) * (roce * hundido * (0.4 + 0.6 * saturate(n.y + 0.5)));
                total = Revelar(total);

                // Entre mancha y mancha corre una veta de luz que sube desde las botas.
                half onda = 0.5 + 0.5 * sin((float)s.alto * 6.0 - _Time.y * 2.6);
                half veta = smoothstep(0.13, 0.02, abs(m - 0.5)) * (1.0 - saturate(cual * 2.0)) * (1.0 - partes.a);
                total += _Vena.rgb * (veta * (0.12 + 0.95 * onda * onda * onda));

                half filo = smoothstep(0.52, 1.0, 1.0 - saturate(dot(lisa, v))) * _Escuadra.a;
                total = lerp(total, _Escuadra.rgb, filo * 0.85);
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
