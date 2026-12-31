// Agua casi quieta: refleja el cielo del mapa y deja ver algo del fondo.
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
            #pragma multi_compile_fragment _ MAPA_SOMBRAS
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
                // Cuatro ondas cruzadas de distinto tamaño, que de lejos se alisan para que no titilen.
                float2 p = s.mundo.xz;
                float t = _Time.y;
                float2 onda = cos(dot(p, float2(3.2, 4.4)) + t * 1.3) * float2(0.59, 0.81) + cos(dot(p, float2(-6.7, 3.0)) - t * 1.7) * float2(-0.91, 0.41) * 0.8
                    + cos(dot(p, float2(9.0, -10.7)) + t * 2.3) * float2(0.64, -0.77) * 0.55 + cos(dot(p, float2(-4.5, -17.6)) + t * 3.1) * float2(-0.25, -0.97) * 0.4;
                float3 ojo = _WorldSpaceCameraPos - s.mundo;
                half3 n = normalize(half3(onda.x, 0, onda.y) * (0.034 / (1.0 + length(ojo) * 0.05)) + half3(0, 1, 0));
                half3 v = normalize(ojo);
                // De frente se ve el fondo; de lado, el cielo de verdad.
                half roce = 0.07 + 0.86 * pow(1.0 - saturate(dot(n, v)), 4.0);
                float3 r = reflect(-v, n);
                r.y = abs(r.y);
                half3 cielo = CieloReflejado(r, 0.1) * lerp(half3(1, 1, 1), _Reflejo.rgb * 1.2, 0.4);
                float brillo = pow(saturate(dot(r, _MapaSol.xyz)), 260.0);
                half3 color = lerp(_Fondo.rgb * (0.55 + 0.45 * SombraViva(s.mundo)), cielo, roce) + brillo * 2.2 * _Brillo.rgb;
                return half4(lerp(color, s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }
    }
}
