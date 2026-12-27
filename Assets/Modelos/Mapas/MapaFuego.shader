// Llamas de las antorchas: una lámina que mira siempre a quien juega y se retuerce hacia arriba.
Shader "LightWars/MapaFuego"
{
    Properties { _BaseMap("Textura", 2D) = "white" {} _Fuerza("Fuerza", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _Fuerza;
            CBUFFER_END

            struct Salida { float4 posicion : SV_POSITION; float2 uv : TEXCOORD0; float fase : TEXCOORD1; };

            Salida Vertice(float4 posicion : POSITION, float2 uv : TEXCOORD0)
            {
                Salida s;
                // Los puntos llegan juntos en el pie de la llama; aquí se separan hacia los lados de la pantalla.
                float3 pie = TransformObjectToWorld(posicion.xyz);
                float3 lado = normalize(cross(float3(0, 1, 0), _WorldSpaceCameraPos - pie));
                s.fase = pie.x * 3.1 + pie.z * 1.7;
                float alto = 0.62 + 0.09 * sin(_Time.y * 9.0 + s.fase) + 0.05 * sin(_Time.y * 23.0 + s.fase);
                s.posicion = TransformWorldToHClip(pie + lado * ((uv.x - 0.5) * 0.5) + float3(0, uv.y * alto, 0));
                s.uv = uv;
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                float2 uv = s.uv;
                uv.x += (sin(uv.y * 9.0 - _Time.y * 11.0 + s.fase) * 0.08 + sin(uv.y * 17.0 - _Time.y * 19.0) * 0.04) * uv.y;
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                return half4(c.rgb * c.a * _Fuerza, 1);
            }
            ENDHLSL
        }
    }
}
