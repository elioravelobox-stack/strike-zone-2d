// Chispa redonda donde pega una bala. Gira sola hacia la cámara.
Shader "LightWars/MapaChispa"
{
    Properties
    {
        _Tinte("Color", Color) = (1, 0.8, 0.4, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+11" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            CBUFFER_END

            struct Entrada
            {
                float4 posicion : POSITION;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half2 lugar : TEXCOORD0;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 centro = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float tamano = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                // Se adelanta un poco para no hundirse en la pared.
                s.posicion = TransformWViewToHClip(centro + float3(e.posicion.xy * tamano, 0.05));
                s.lugar = (half2)(e.posicion.xy * 2.0);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half r = length(s.lugar);
                half puntas = 0.75 + 0.25 * cos(atan2(s.lugar.y, s.lugar.x) * 7.0);
                half fuerza = saturate(1.0 - r / puntas);
                return half4(_Tinte.rgb * (fuerza * fuerza * 3.0), 1);
            }
            ENDHLSL
        }
    }
}
