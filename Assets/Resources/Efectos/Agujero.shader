// Agujero de bala: hueco oscuro, borde desconchado y grietas. Se va borrando solo. Lo coloca Impactos.cs.
Shader "LightWars/Agujero"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _MapaSuelo;
            half4 _MapaCielo;

            struct Entrada
            {
                float4 posicion : POSITION;
                float4 datos : TEXCOORD0; // esquina, suerte y a qué hora se hizo
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 datos : TEXCOORD0;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float queda = saturate((14.0 - (_Time.y - e.datos.w)) / 3.0);
                s.posicion = queda > 0.0 && e.datos.w > -1.0 && dot(e.posicion.xyz, e.posicion.xyz) > 0.0 ? TransformWorldToHClip(e.posicion.xyz) : float4(0, 0, 0, 0);
                s.datos = half4(e.datos.xyz, queda);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half r = length(s.datos.xy);
                half g = atan2(s.datos.y, s.datos.x);
                half suerte = s.datos.z * 40.0;
                // Un borde roto, distinto en cada uno.
                half roto = 0.12 * sin(g * 3.0 + suerte) + 0.08 * sin(g * 7.0 + suerte * 2.3) + 0.05 * sin(g * 13.0 + suerte * 5.1);
                half hueco = 1.0 - smoothstep(0.16, 0.26, r + roto * 0.3);
                half concha = 1.0 - smoothstep(0.42, 0.62, r + roto);
                half grieta = smoothstep(0.86, 1.0, abs(sin(g * 2.5 + suerte * 1.7))) * (1.0 - smoothstep(0.4, 1.0, r));
                half3 clara = saturate(_MapaSuelo.rgb * 1.5 + _MapaCielo.rgb * 0.25 + 0.05);
                // La luz viene de arriba: el labio de abajo la recoge.
                half3 color = lerp(clara * (0.62 - 0.3 * s.datos.y), half3(0.015, 0.013, 0.012), max(hueco, grieta * 0.8));
                return half4(color, max(max(hueco, concha * 0.7), grieta * 0.55) * s.datos.w);
            }
            ENDHLSL
        }
    }
}
