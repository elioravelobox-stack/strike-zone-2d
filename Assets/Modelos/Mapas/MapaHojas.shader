// Plantas de los mapas: se ven por los dos lados y se mecen un poco.
Shader "LightWars/MapaHojas"
{
    Properties
    {
        _BaseMap("Textura", 2D) = "white" {}
        _Corte("Corte", Float) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }

        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Mapa.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _Corte;
            CBUFFER_END

            struct Entrada
            {
                float4 posicion : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half3 color : COLOR;
                float2 uv : TEXCOORD0;
                half4 bruma : TEXCOORD1;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                mundo.xz += sin(_Time.y * float2(1.1, 0.9) + mundo.zx * 0.7 + mundo.y) * 0.03 * saturate(mundo.y - 0.3);
                s.posicion = TransformWorldToHClip(mundo);
                // A contraluz, las hojas dejan pasar el sol y se encienden.
                half contra = saturate(dot(normalize(mundo - _WorldSpaceCameraPos), _MapaSol.xyz));
                s.color = e.color.rgb * (2.0 + 1.1 * contra * contra * contra);
                s.uv = e.uv;
                s.bruma = Bruma(mundo);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half4 hoja = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv);
                clip(hoja.a - _Corte);
                return half4(lerp(Revelar(hoja.rgb * s.color), s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }
    }
}
