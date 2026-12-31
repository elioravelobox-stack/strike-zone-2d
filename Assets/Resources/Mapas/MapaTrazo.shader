// Trazo de las balas y chispa del golpe: luz que se suma, más fuerte en el centro. La chispa mira siempre a la cámara.
Shader "LightWars/MapaTrazo"
{
    Properties
    {
        _Tinte("Color", Color) = (1, 0.8, 0.4, 1)
        _Borde("Filo oscuro", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            half _Borde;
            CBUFFER_END

            struct Entrada
            {
                float4 posicion : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(e.posicion.xyz);
                s.uv = e.uv;
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half2 d = abs(s.uv * 2.0 - 1.0);
                half fuerza = saturate(1.0 - d.y) * saturate((1.0 - d.x) * 6.0);
                return half4(_Tinte.rgb * (fuerza * fuerza * 2.0), _Borde * saturate((1.0 - d.y) * 3.0) * saturate((1.0 - d.x) * 6.0));
            }
            ENDHLSL
        }
    }
}
