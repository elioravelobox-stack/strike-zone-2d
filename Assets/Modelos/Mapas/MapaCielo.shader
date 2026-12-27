// Cielo y horizonte de los mapas: una cúpula pintada, detrás de todo.
Shader "LightWars/MapaCielo"
{
    Properties { _BaseMap("Textura", 2D) = "white" {} }
    SubShader
    {
        // Después de lo opaco: así el teléfono no pinta el cielo que va a quedar tapado.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+50" }
        Pass
        {
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            CBUFFER_END

            struct Salida { float4 posicion : SV_POSITION; float2 uv : TEXCOORD0; };

            Salida Vertice(float4 posicion : POSITION, float2 uv : TEXCOORD0)
            {
                Salida s;
                // Siempre centrado en quien mira: las montañas no se acercan al caminar.
                s.posicion = TransformWorldToHClip(posicion.xyz + _WorldSpaceCameraPos);
                // Y más lejos que cualquier cosa.
                s.posicion.z = UNITY_RAW_FAR_CLIP_VALUE * s.posicion.w;
                s.uv = uv;
                return s;
            }

            half4 Punto(Salida s) : SV_Target { return half4(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv).rgb, 1); }
            ENDHLSL
        }
    }
}
