// Cielo y horizonte de los mapas: una foto de vuelta entera en una cúpula, detrás de todo.
Shader "LightWars/MapaCielo"
{
    Properties { _BaseMap("Textura", 2D) = "white" {} _Altura("A qué altura de la foto está el sol", Range(0, 1)) = 0.5 }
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
            #include "Mapa.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half _Altura;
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

            half4 Punto(Salida s) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv).rgb;
                // El sol y la luna deslumbran; una nube blanca, no: por eso cuenta también hacia dónde se mira.
                half haciaSol = saturate(1.0 - length((s.uv - half2(0.5, _Altura)) * half2(9.0, 4.0)));
                return half4(c + c * (smoothstep(0.86, 1.0, min(c.r, c.g)) * haciaSol * 3.0 * _MapaResplandor), 1);
            }
            ENDHLSL
        }
    }
}
