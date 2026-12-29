// Paredes, suelo y objetos de los mapas. La luz viene calculada de antemano (Obra.Luz.cs): aquí solo se mezclan texturas.
Shader "LightWars/Mapa"
{
    Properties
    {
        _BaseMap("Textura", 2D) = "white" {}
        _Encima("Musgo o losas", 2D) = "white" {}
        [NoScaleOffset] _Luces("Luz", 2D) = "white" {}
        _EscalaEncima("Escala de la segunda", Float) = 1
        _TinteEncima("Cuánto tiñe el color a la segunda", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Mapa.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Encima); SAMPLER(sampler_Encima);
            TEXTURE2D(_Luces); SAMPLER(sampler_Luces);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _EscalaEncima;
            half _TinteEncima;
            CBUFFER_END

            struct Entrada
            {
                float4 posicion : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uvLuz : TEXCOORD1;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float2 uvLuz : TEXCOORD1;
                half4 bruma : TEXCOORD2;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(mundo);
                s.color = half4(e.color.rgb * 2.0, e.color.a);
                s.uv = float4(e.uv, e.uv * _EscalaEncima);
                s.uvLuz = e.uvLuz;
                s.bruma = Bruma(mundo);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half4 guardada = SAMPLE_TEXTURE2D(_Luces, sampler_Luces, s.uvLuz);
                half3 luz = guardada.rgb * guardada.rgb * 3.0;
                half3 base = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, s.uv.xy, GRANO).rgb;
                half3 encima = SAMPLE_TEXTURE2D_BIAS(_Encima, sampler_Encima, s.uv.zw, GRANO).rgb;
                // El musgo se agarra primero a las grietas, que son lo oscuro de la piedra.
                half hueco = 0.42 - dot(base, half3(0.35, 0.5, 0.15));
                half cubre = saturate((guardada.a + s.color.a - 0.5 + hueco * 0.55) * 4.5);
                encima *= lerp(half3(1, 1, 1), s.color.rgb, _TinteEncima);
                half3 color = Revelar(lerp(base * s.color.rgb, encima, cubre) * luz);
                return half4(lerp(color, s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }
    }
}
