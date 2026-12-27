// Solo para fotografiar a los operadores desde el editor (PrepararSoldado): no va en el juego.
// El color, el metal, el brillo y el grano vienen en cada punto de la malla; las luces, de PrepararSoldado.
Shader "Hidden/LightWars/Operador"
{
    Properties
    {
        _BaseColor("Color", Color) = (1, 1, 1, 1)
        _BaseMap("Tela", 2D) = "white" {}
        _Metal("Metal", Float) = 0
        _Brillo("Brillo", Float) = 0
        _Grano("Grano", Float) = 0
        _Luz("Luz propia", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor;
        float4 _BaseMap_ST;
        float4 _Luz;
        float _Metal;
        float _Brillo;
        float _Grano;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertice
            #pragma fragment Punto
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // Las pone PrepararSoldado.
            float4 _FotoLuces[3];
            float4 _FotoColores[3];
            float4 _FotoBorde;
            float _FotoSoloLuz;

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float4 datos : TEXCOORD0;
                float2 tela : TEXCOORD1;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float3 mundo : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : COLOR;
                float4 datos : TEXCOORD2;
                float3 propia : TEXCOORD3;
                float2 tela : TEXCOORD4;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                s.mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(s.mundo);
                s.normal = TransformObjectToWorldNormal(e.normal);
                s.color = e.color;
                s.datos = e.datos;
                s.propia = e.posicion.xyz;
                s.tela = e.tela;
                return s;
            }

            float Azar(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Ruido(float3 p)
            {
                float3 c = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Azar(c), Azar(c + float3(1, 0, 0)), f.x),
                                 lerp(Azar(c + float3(0, 1, 0)), Azar(c + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Azar(c + float3(0, 0, 1)), Azar(c + float3(1, 0, 1)), f.x),
                                 lerp(Azar(c + float3(0, 1, 1)), Azar(c + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Nubes(float3 p)
            {
                return Ruido(p) * 0.53 + Ruido(p * 2.03) * 0.27 + Ruido(p * 4.1) * 0.13 + Ruido(p * 8.3) * 0.07;
            }

            // Relieve fino de cada material, en milímetros más o menos.
            float Relieve(float3 p, int grano)
            {
                if (grano == 1)
                    return (sin(p.x * 900.0) * sin(p.y * 900.0) * 0.5 + Nubes(p * 90.0) * 1.6) * 0.5;
                if (grano == 2)
                    return Nubes(p * 60.0) * 0.5 + smoothstep(0.62, 0.7, Ruido(p * float3(90, 700, 90))) * 0.12;
                if (grano == 3)
                    return Ruido(p * float3(520, 60, 520)) * 1.6 + Ruido(p * float3(210, 25, 210)) * 2.2;
                if (grano == 4)
                    return Nubes(p * 45.0) * 0.7 - smoothstep(0.035, 0.0, abs(Nubes(p * 24.0) - 0.5)) * 0.35;
                return 0.0;
            }

            // Estudio de fotos: cielo claro, suelo oscuro y dos paneles de luz, para que el metal tenga algo que reflejar.
            float3 Estudio(float3 d, float aspereza)
            {
                float ancho = lerp(0.05, 0.9, aspereza);
                float3 color = lerp(float3(0.13, 0.115, 0.1), float3(0.34, 0.38, 0.44), smoothstep(-0.5 - ancho, 0.7 + ancho, d.y));
                float calido = smoothstep(0.80 - ancho * 0.5, 0.86 + ancho * 0.4, dot(d, normalize(float3(0.75, 0.42, -0.35))));
                float frio = smoothstep(0.82 - ancho * 0.5, 0.88 + ancho * 0.4, dot(d, normalize(float3(-0.85, 0.3, -0.3))));
                float alto = smoothstep(0.88 - ancho * 0.5, 0.93 + ancho * 0.4, dot(d, normalize(float3(-0.1, 0.75, -0.65))));
                float fuerza = lerp(1.0, 0.35, aspereza);
                return color + (calido * float3(2.6, 2.0, 1.35) + frio * float3(1.1, 1.5, 2.2) + alto * float3(1.9, 1.9, 1.9)) * fuerza;
            }

            float4 Punto(Salida s, bool deFrente : SV_IsFrontFace) : SV_Target
            {
                float metal = saturate(s.datos.x + _Metal);
                float brillo = saturate(s.datos.y + _Brillo);
                int grano = (int)round(s.datos.w + _Grano);
                float3 luzPropia = s.color.rgb * s.datos.z + _Luz.rgb;
                if (_FotoSoloLuz > 0.5)
                    return float4(luzPropia, 1);

                float4 tela = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.tela);
                float3 color = s.color.rgb * _BaseColor.rgb * tela.rgb;
                float libre = s.color.a;

                float3 n = normalize(s.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(s.mundo);
                if (dot(n, v) < 0.0 && !deFrente)
                    n = -n;

                // Relieve
                const float e = 0.0006;
                float r0 = Relieve(s.propia, grano);
                float3 pendiente = float3(Relieve(s.propia + float3(e, 0, 0), grano), Relieve(s.propia + float3(0, e, 0), grano),
                    Relieve(s.propia + float3(0, 0, e), grano)) - r0;
                pendiente = TransformObjectToWorldDir(pendiente, false);
                float fuerza = grano == 3 ? 0.55 : grano == 2 ? 0.35 : 0.45;
                n = normalize(n - (pendiente - dot(pendiente, n) * n) * fuerza);

                if (grano == 1)
                    color *= 0.82 + 0.36 * Nubes(s.propia * 38.0);
                else if (grano == 2)
                {
                    // Metal usado: más mate y oscuro a manchas, y sucio en los rincones.
                    float uso = Nubes(s.propia * 26.0);
                    color *= 0.72 + 0.5 * uso;
                    brillo *= 0.72 + 0.5 * uso;
                    color = lerp(color * 0.35, color, smoothstep(0.35, 0.85, libre));
                }
                else if (grano == 3)
                    color *= 0.3 + 0.32 * r0;
                else if (grano == 4)
                    color = lerp(color * float3(0.42, 0.33, 0.24), color, smoothstep(0.3, 0.75, Nubes(s.propia * 30.0) * 0.6 + libre * 0.45)
                        * (1.0 - 0.75 * smoothstep(0.03, 0.0, abs(Nubes(s.propia * 24.0) - 0.5))));

                float aspereza = 1.0 - brillo;
                float a = max(aspereza * aspereza, 0.003);
                float3 f0 = lerp(0.04, color, metal);
                float3 mate = color * (1.0 - metal);
                float nv = saturate(dot(n, v)) + 1e-4;

                float3 total = 0;
                float sombra = MainLightRealtimeShadow(TransformWorldToShadowCoord(s.mundo + s.normal * 0.004));
                for (int i = 0; i < 3; i++)
                {
                    float3 l = _FotoLuces[i].xyz;
                    float nl = saturate(dot(n, l));
                    float3 h = normalize(l + v);
                    float nh = saturate(dot(n, h));
                    float d = a * a / (PI * pow(nh * nh * (a * a - 1.0) + 1.0, 2.0));
                    float k = (aspereza + 1.0) * (aspereza + 1.0) / 8.0;
                    float g = 1.0 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k) * 4.0);
                    float3 f = f0 + (1.0 - f0) * pow(1.0 - saturate(dot(h, v)), 5.0);
                    float llega = (i == 0 ? lerp(0.12, 1.0, sombra) : 1.0) * lerp(0.45, 1.0, libre);
                    total += (mate / PI + min(d * g, 12.0) * f) * _FotoColores[i].rgb * PI * nl * llega;
                }

                float3 cielo = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, n.y * 0.5 + 0.5);
                cielo = lerp(cielo, unity_AmbientEquator.rgb, 0.35);
                float3 fv = f0 + (max(1.0 - aspereza, f0) - f0) * pow(1.0 - nv, 5.0);
                total += mate * cielo * libre * libre;
                total += Estudio(reflect(-v, n), aspereza) * fv * lerp(libre * libre, 1.0, 0.15) * (metal > 0.5 ? 1.0 : brillo);

                // Un filo de luz del color del operador recorta la figura del fondo.
                float filo = pow(1.0 - nv, 3.2) * saturate(0.55 + 0.45 * n.y + 0.5 * abs(n.x));
                total += _FotoBorde.rgb * filo * lerp(0.35, 1.0, libre);

                // Curva de película: conserva el detalle en lo muy claro.
                total = saturate(total * (2.51 * total + 0.03) / (total * (2.43 * total + 0.59) + 0.14));
                return float4(max(total, saturate(luzPropia)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto

            float3 _LightDirection;

            float4 Vertice(float4 posicion : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(posicion.xyz),
                    TransformObjectToWorldNormal(normal), _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }

            float4 Punto() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
