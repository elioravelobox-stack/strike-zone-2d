// Agua quieta de los estanques: refleja el cielo y deja ver algo del fondo verde.
Shader "LightWars/MapaAgua"
{
    Properties { _Fondo("Fondo", Color) = (0.07, 0.19, 0.16, 1) _Reflejo("Reflejo", Color) = (0.62, 0.8, 0.82, 1) _Brillo("Brillo del sol", Color) = (1, 0.8, 0.5, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Mapa.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Fondo;
            half4 _Reflejo;
            half4 _Brillo;
            CBUFFER_END

            struct Salida { float4 posicion : SV_POSITION; float3 mundo : TEXCOORD0; half4 bruma : TEXCOORD1; };

            Salida Vertice(float4 posicion : POSITION)
            {
                Salida s;
                s.mundo = TransformObjectToWorld(posicion.xyz);
                s.posicion = TransformWorldToHClip(s.mundo);
                s.bruma = Bruma(s.mundo);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                float2 p = s.mundo.xz;
                float2 onda = float2(sin(p.x * 5.1 + _Time.y * 1.1) + sin(p.y * 7.3 - _Time.y * 0.9 + p.x * 2.0), sin(p.y * 4.7 + _Time.y) + sin(p.x * 8.1 + _Time.y * 1.3 - p.y));
                half3 n = normalize(half3(onda.x * 0.035, 1, onda.y * 0.035));
                half3 v = normalize(_WorldSpaceCameraPos - s.mundo);
                half roce = pow(1.0 - saturate(dot(n, v)), 3.0);
                half brillo = pow(saturate(dot(reflect(-v, n), (half3)_MapaSol.xyz)), 90.0);
                half3 color = lerp(_Fondo.rgb, _Reflejo.rgb, 0.12 + 0.8 * roce) + brillo * _Brillo.rgb;
                return half4(lerp(color, s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }
    }
}
