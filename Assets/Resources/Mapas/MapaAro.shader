// Aro de luz en el suelo: señala un arma que se puede tomar y dónde va a caer una granada.
Shader "LightWars/MapaAro"
{
    Properties
    {
        _Tinte("Color", Color) = (1, 0.8, 0.4, 1)
        _Fuerza("Cuánto se ve", Float) = 1
        _Borde("Filo oscuro", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+9" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Tinte;
            half _Fuerza;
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
                half2 lugar : TEXCOORD0;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(e.posicion.xyz);
                s.lugar = (half2)(e.uv * 2.0 - 1.0);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half r = length(s.lugar);
                half late = 0.8 + 0.2 * sin(_Time.y * 4.0);
                half aro = smoothstep(0.1, 0.0, abs(r - 0.84)) + 0.32 * smoothstep(1.0, 0.0, r) * smoothstep(0.96, 0.8, r);
                return half4(_Tinte.rgb * (aro * late * _Fuerza), _Borde * smoothstep(0.16, 0.08, abs(r - 0.84)));
            }
            ENDHLSL
        }
    }
}
