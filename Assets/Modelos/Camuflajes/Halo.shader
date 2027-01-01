// El resplandor de las luces de un camuflaje en relieve: un cuadro que siempre mira a la cámara y suma luz.
Shader "LightWars/Halo"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Relieve.hlsl"

            // La energía de los últimos disparos, de 0 a 1. La pone ModeloArma en los camuflajes que responden.
            float4 _Pulso;

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                float2 esquina : TEXCOORD0;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 centro = TransformWorldToView(TransformObjectToWorld(Girado(e.posicion.xyz, e.giro, e.eje.xyz, true)));
                float talla = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                half late = 0.88 + 0.12 * sin(_Time.y * 3.1 + e.acabado.w * 6.28);
                centro.xy += e.acabado.xy * e.acabado.z * talla * late;
                // Un poco hacia delante, para que la propia bola no lo corte por la mitad.
                centro.z += e.acabado.z * talla * e.normal.x;
                s.posicion = TransformWViewToHClip(centro);
                s.color = e.color;
                // Los ojos son una brasa hasta que se dispara.
                s.color.a *= lerp(1.0 + 0.7 * _Pulso.x, 0.3 + 1.6 * _Pulso.x, e.normal.y);
                s.esquina = e.acabado.xy;
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half lejos = saturate(1.0 - length(s.esquina));
                half rayos = saturate(1.0 - 14.0 * abs(s.esquina.x * s.esquina.y)) * lejos;
                return half4(s.color.rgb * s.color.a * (lejos * lejos * lejos * 0.9 + rayos * rayos * 0.25), 0);
            }
            ENDHLSL
        }
    }
}
