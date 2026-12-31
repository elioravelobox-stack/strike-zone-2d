// Mancha oscura bajo los pies de los personajes.
Shader "LightWars/MapaSombra"
{
    Properties { _Fuerza("Cuánto oscurece", Range(0, 1)) = 0.62 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half _Fuerza;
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
                half fuera = saturate(length(s.lugar));
                half luz = 1.0 - _Fuerza * (1.0 - fuera) * (1.0 - fuera * fuera);
                return half4(luz.xxx, 1);
            }
            ENDHLSL
        }
    }
}
