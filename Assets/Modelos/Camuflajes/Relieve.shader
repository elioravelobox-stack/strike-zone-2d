// Las piezas en relieve de un camuflaje mítico (PrepararRelieves.cs): metal, planetas y luces, todo en una malla y una pasada.
// Cada punto trae su color, su material y alrededor de qué eje gira, así que se mueven sin gastar nada del procesador.
Shader "LightWars/Relieve"
{
    Properties
    {
        [NoScaleOffset] _Patron("Dibujo del camuflaje; la cuarta cifra, su parte especial", 2D) = "black" {}
        _Metros("Lo que mide el dibujo", Float) = 0.15
        _Luz("Luz de su parte especial", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Relieve.hlsl"

            TEXTURE2D(_Patron); SAMPLER(sampler_Patron);
            CBUFFER_START(UnityPerMaterial)
            float _Metros, _Luz;
            CBUFFER_END

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                half3 normal : TEXCOORD0;
                float3 mirada : TEXCOORD1;
                half3 acabado : TEXCOORD2;
                float3 enArma : TEXCOORD3;
                half3 normalArma : TEXCOORD4;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(Girado(e.posicion.xyz, e.giro, e.eje.xyz, true));
                s.posicion = TransformWorldToHClip(mundo);
                s.color = e.color;
                s.normal = (half3)TransformObjectToWorldNormal(Girado(e.normal, e.giro, e.eje.xyz, false));
                s.mirada = GetWorldSpaceViewDir(mundo);
                s.acabado = (half3)e.acabado.xyz;
                s.enArma = e.posicion.xyz;
                s.normalArma = (half3)e.normal;
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half3 v = (half3)normalize(s.mirada);
                half3 n = normalize(s.normal);
                half metal = s.acabado.x, brillo = s.acabado.y;
                half3 color = s.color.rgb;
                half especial = 0.0;
                UNITY_BRANCH
                if (s.acabado.z > 0.01)
                {
                    half3 peso = s.normalArma * s.normalArma;
                    peso *= peso;
                    peso /= peso.x + peso.y + peso.z + 1e-4;
                    float3 p = s.enArma / _Metros;
                    float2 dx = ddx(p.zy), dy = ddy(p.zy);
                    half4 dibujo = SAMPLE_TEXTURE2D_GRAD(_Patron, sampler_Patron, p.zy, dx, dy) * peso.x + SAMPLE_TEXTURE2D_GRAD(_Patron, sampler_Patron, p.zx, dx, dy) * peso.y
                        + SAMPLE_TEXTURE2D_GRAD(_Patron, sampler_Patron, p.xy, dx, dy) * peso.z;
                    especial = dibujo.a * s.acabado.z;
                    color = lerp(color, lerp(color * (0.35 + 1.6 * dibujo.g + 0.8 * dibujo.r), dibujo.rgb, 0.65), s.acabado.z);
                    metal = lerp(metal, max(metal, 0.9 * step(_Luz, 0.3)), especial);
                }
                Light sol = GetMainLight();
                half3 luz = sol.color * saturate(dot(n, sol.direction)) + SampleSH(n);
                half3 r = reflect(-v, n);
                half franja = smoothstep(0.15, 0.3, r.y) * (1.0 - smoothstep(0.55, 0.8, r.y)) + 0.6 * smoothstep(0.86, 0.95, abs(r.x));
                half3 espejo = SampleSH(r) * (lerp(0.12, 0.95, smoothstep(-0.5, 0.7, r.y)) + franja * 2.2);
                half destello = pow(saturate(dot(r, sol.direction)), exp2(2.5 + brillo * 6.0)) * (0.2 + brillo * brillo * 2.6);
                half roce = pow(1.0 - saturate(dot(n, v)), 4.0);
                half3 total = color * luz * (1.0 - 0.82 * metal);
                total += color * (espejo + sol.color * 0.25) * (metal * brillo * 1.35);
                total += espejo * (brillo * (0.05 + 0.5 * roce) * (1.0 - metal));
                total += lerp(half3(0.06, 0.06, 0.06), color, metal) * sol.color * destello;
                // Lo encendido se ve más claro de frente y de su color en el borde.
                total += color * (especial * _Luz);
                half luce = s.color.a * 2.0;
                total = lerp(total, color * (0.75 + 0.5 * roce) + pow(saturate(dot(n, v)), 3.0) * (0.1 * max(color.r, max(color.g, color.b)) + 0.55 * color), saturate(luce));
                return half4(total, 1);
            }
            ENDHLSL
        }
    }
}
