// Los legendarios (PrepararLegendarios.cs): como los soldados, con metal de verdad, grietas encendidas y una capa que ondea.
Shader "LightWars/Legendario"
{
    Properties
    {
        [NoScaleOffset] _Colores("Colores; la cuarta cifra, lo que se tiñe o lo encendido", 2D) = "gray" {}
        [NoScaleOffset] _Relieve("Relieve en RG, brillo en B y metal en la cuarta; en la capa, lo que se tiñe", 2D) = "bump" {}
        _Jugador("Color del jugador", Color) = (0.3, 0.3, 0.3, 1)
        _Tenido("Cuánto se tiñe", Range(0, 1)) = 0.85
        _Luz("Luz de dentro", Color) = (1, 1, 1, 1)
        _LuzPropia("La luz toma el color de lo que ilumina", Range(0, 1)) = 0
        // Para las manos de los míticos: el color y, en la cuarta cifra, cuánto cubre.
        _Tono("Tono de la piel", Color) = (1, 1, 1, 0)
        _Borde("Filo de luz", Color) = (0, 0, 0, 1)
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
        half4 _Jugador, _Borde, _Escuadra, _Tono, _Luz;
        half _Tenido, _Sombra, _Aparece, _LuzPropia;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #pragma multi_compile_fragment _ MAPA_SOMBRAS

            TEXTURE2D(_Colores); SAMPLER(sampler_Colores);
            TEXTURE2D(_Relieve); SAMPLER(sampler_Relieve);

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                float4 tangente : TANGENT;
                float2 dibujo : TEXCOORD0;
                // Cuánto cielo ve, el ritmo con el que ondea y su altura con el cuerpo quieto. La cuarta: 1 en las placas, 0 en la tela que se
                // tiñe y, en negativo, los metros que ondea la capa.
                float4 quieto : TEXCOORD1;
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
                float4 quieto : TEXCOORD6;
                float3 mundo : TEXCOORD7;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                float ondea = max(-e.quieto.w, 0.0);
                float fase = _Time.y * 2.3 + e.quieto.y;
                mundo += ondea * float3(sin(fase * 0.7), 0.25 * sin(fase * 1.9), cos(fase));
                s.quieto = e.quieto;
                s.posicion = TransformWorldToHClip(mundo);
                s.normal = (half3)TransformObjectToWorldNormal(e.normal);
                s.tangente = (half3)TransformObjectToWorldDir(e.tangente.xyz);
                s.cruzada = cross(s.normal, s.tangente) * (half)(e.tangente.w * GetOddNegativeScale());
                s.mirada = (half3)normalize(_WorldSpaceCameraPos - mundo);
                s.dibujo = e.dibujo;
                s.bruma = Bruma(mundo);
                s.mundo = mundo;
                return s;
            }

            half4 Punto(Salida s, bool deFrente : SV_IsFrontFace) : SV_Target
            {
                half4 foto = SAMPLE_TEXTURE2D_BIAS(_Colores, sampler_Colores, s.dibujo, -0.5);
                half4 relieve = SAMPLE_TEXTURE2D(_Relieve, sampler_Relieve, s.dibujo);
                bool capa = s.quieto.w < -1e-5;
                half metal = capa ? 0.0 : relieve.a;
                half2 xy = relieve.rg * 2.0 - 1.0;
                half3 lisa = normalize(s.normal) * (deFrente ? 1.0 : -1.0);
                half3 n = normalize(xy.x * s.tangente + xy.y * s.cruzada + lisa * sqrt(saturate(1.0 - dot(xy, xy))));
                half3 v = normalize(s.mirada);

                // La tela de las mangas y los hombros toma el color de cada jugador y conserva sus pliegues y su dibujo.
                half gris = dot(foto.rgb, half3(0.3, 0.59, 0.11));
                half3 color = lerp(foto.rgb, _Jugador.rgb * (0.05 + gris * 1.5), (capa ? relieve.a : foto.a * step(s.quieto.w, 1e-5)) * _Tenido);
                color = lerp(color, _Tono.rgb * (gris * 2.0), _Tono.a);

                half3 l = (half3)_MapaSol.xyz;
                half3 sol = _MapaColorSol.rgb * (lerp(1.0, 0.1, _Sombra) * lerp(0.1, 1.0, SombraEnCuerpo(s.mundo)));
                // Lo hundido del relieve también recibe menos cielo.
                half hundido = saturate(dot(n, lisa) * 1.6 - 0.6);
                half3 cielo = lerp(_MapaSuelo.rgb, _MapaCielo.rgb, n.y * 0.5 + 0.5) * ((0.55 + 0.45 * hundido) * (half)s.quieto.x);
                half3 luz = sol * saturate(dot(n, l)) + cielo;

                half brillo = relieve.b;
                half nv = saturate(dot(n, v));
                half3 h = normalize(l + v);
                half dureza = exp2(2.0 + brillo * 7.5);
                half destello = pow(saturate(dot(n, h)), dureza) * (dureza + 8.0) * 0.04 * (0.03 + brillo * brillo * 0.5);
                // Lo que ya da la espalda no lleva filo de luz: si no, se encendería entero.
                half roce = pow(1.0 - nv, 5.0) * smoothstep(-0.25, 0.0, dot(n, v)) * (0.3 + 0.7 * (half)s.quieto.x);
                half3 r = reflect(-v, n);
                half3 espejo = lerp(_MapaSuelo.rgb * 0.7, _MapaCielo.rgb * 1.5, smoothstep(-0.25, 0.6, r.y));
                // Una franja de horizonte y otra a los lados: el metal liso necesita algo que reflejar.
                half franja = smoothstep(0.1, 0.25, r.y) * (1.0 - smoothstep(0.4, 0.7, r.y)) + 0.5 * smoothstep(0.8, 0.95, abs(r.x));
                espejo = lerp(espejo, CieloReflejado(r, 1.0 - brillo) * 1.5, 0.55 * smoothstep(-0.05, 0.3, r.y));
                espejo *= (1.0 + franja * 0.7 * metal) * (0.25 + 0.75 * (half)s.quieto.x);
                half3 tinte = lerp(half3(1, 1, 1), saturate(color * 2.1 + 0.02), metal);

                half3 total = color * luz * (1.0 - 0.45 * metal);
                total += espejo * tinte * (metal * (0.12 + brillo * 0.75));
                total += sol * (destello * saturate(dot(n, l) * 4.0) * (0.35 + 0.65 * (half)s.quieto.x) * (1.0 - 0.45 * metal));
                total += espejo * (brillo * brillo * (0.05 + 0.6 * roce));
                total += (_Borde.rgb * 0.35 + _MapaCielo.rgb * 0.22) * (roce * hundido * (0.4 + 0.6 * saturate(n.y + 0.5)));
                // Como Revelar, pero sin avivar los colores: el metal y la piedra tienen que verse sobrios.
                total = lerp(dot(total, half3(0.3, 0.59, 0.11)), total, 0.92) * 0.92;
                total = saturate((total * (2.45 * total + 0.1)) / (total * (2.2 * total + 0.62) + 0.13));

                // La luz de dentro: casi blanca en el centro de la grieta y de su color alrededor, con un latido que sube por el cuerpo.
                half luz2 = capa ? foto.a : foto.a * (half)saturate(s.quieto.w);
                half late = 0.82 + 0.18 * sin(_Time.y * 1.9 - s.quieto.z * 7.0);
                half nucleo = smoothstep(0.55, 0.95, luz2);
                total += lerp(_Luz.rgb, foto.rgb * 2.2, _LuzPropia) * (luz2 * luz2 * 1.5 * late) + nucleo * lerp(half3(0.35, 0.35, 0.35), foto.rgb * 0.5, _LuzPropia);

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

            float4 VerticeSombra(float4 posicion : POSITION, float3 normal : NORMAL, float4 quieto : TEXCOORD1) : SV_POSITION
            {
                float3 mundo = TransformObjectToWorld(posicion.xyz);
                float fase = _Time.y * 2.3 + quieto.y;
                mundo += max(-quieto.w, 0.0) * float3(sin(fase * 0.7), 0.25 * sin(fase * 1.9), cos(fase));
                return LoQueTapa(mundo, TransformObjectToWorldNormal(normal));
            }

            half4 PuntoSombra() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
