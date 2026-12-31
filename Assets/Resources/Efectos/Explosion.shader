// La explosión de una granada (Explosion.cs). Una sola malla de esquinas sueltas: aquí se decide qué es cada trozo y por dónde va según
// los segundos que han pasado.
Shader "LightWars/Explosion"
{
    Properties
    {
        _Edad("Segundos desde que estalló", Float) = 0
        _Suelo("Altura del suelo", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+30" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Edad, _Suelo;
            CBUFFER_END
            half4 _MapaColorSol, _MapaCielo;

            struct Entrada
            {
                float4 posicion : POSITION; // la esquina, de -1 a 1
                float4 azar : TEXCOORD0;    // tres números al azar y, en el cuarto, la clase
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 esquina : TEXCOORD0;
                half4 color : TEXCOORD1; // lo fuerte que se ve
                half3 forma : TEXCOORD2; // clase, cuánto tapa y un número al azar
            };

            Salida Vertice(Entrada e)
            {
                Salida s = (Salida)0;
                float clase = floor(e.azar.w);
                float4 r = float4(e.azar.xyz, frac(e.azar.w) / 0.8);
                float t = _Edad;
                float vuelta = r.x * 6.2832;
                float3 rumbo = float3(cos(vuelta), 0, sin(vuelta));
                float3 centro = 0;
                float2 talla = 0;
                float vida = 0.1, giro = r.z * 6.28;
                half3 color = 0;
                half fuerza = 1, tapa = 0;
                // Frena enseguida, como el aire que empuja una explosión.
                float llega = 1.0 - exp(-t * 7.0);

                if (clase < 0.5)
                {
                    vida = 0.17;
                    talla = lerp(1.4, 3.6, saturate(t / 0.07)) * (1.0 - 0.4 * r.y);
                    centro.y = 0.3;
                    color = half3(3.4, 2.5, 1.35);
                    fuerza = saturate(1.0 - t / vida);
                }
                else if (clase < 1.5)
                {
                    vida = 0.34 + 0.3 * r.y;
                    float edad = saturate(t / vida);
                    centro = rumbo * (1.25 * r.z * llega) + float3(0, (0.25 + 1.25 * r.w) * llega + 0.5 * t, 0);
                    talla = lerp(0.35, 1.05, sqrt(edad)) * (0.75 + 0.5 * r.w);
                    giro += t * (r.y - 0.5) * 5.0;
                    // De amarillo casi blanco a naranja, y de ahí a hollín.
                    color = lerp(lerp(half3(2.9, 2.0, 0.85), half3(1.9, 0.62, 0.13), (half)saturate(edad * 2.2)), half3(0.1, 0.06, 0.045), (half)saturate(edad * 1.9 - 0.9));
                    fuerza = (half)saturate((1.0 - edad) * 2.6);
                    tapa = lerp(0.25, 0.9, edad);
                }
                else if (clase < 2.5)
                {
                    float nace = 0.05 + 0.12 * r.z;
                    vida = 1.5 + 0.8 * r.y;
                    float edad = saturate((t - nace) / vida);
                    centro = rumbo * ((0.5 + 0.9 * r.z) * llega) + float3(0.25 * t, 0.35 + (0.6 + 0.9 * r.w) * llega + 0.55 * t, 0.12 * t);
                    talla = lerp(0.5, 1.75, sqrt(edad)) * (0.8 + 0.4 * r.w) * step(nace, t);
                    giro += t * (r.y - 0.5) * 1.1;
                    half claro = 0.09 + 0.13 * r.w;
                    color = claro * (_MapaCielo.rgb + 0.45 * _MapaColorSol.rgb + 0.25);
                    fuerza = (half)(saturate((t - nace) * 9.0) * pow(1.0 - edad, 1.3) * 0.85);
                    tapa = 1;
                }
                else if (clase < 3.5)
                {
                    vida = 0.9 + 0.5 * r.y;
                    float edad = saturate(t / vida);
                    centro = rumbo * ((1.7 + 1.9 * r.z) * (1.0 - exp(-t * 5.0))) + float3(0, max(_Suelo, -1.0) + 0.16 + 0.35 * edad, 0);
                    talla = lerp(0.3, 1.1, sqrt(edad)) * (0.8 + 0.5 * r.w) * float2(1.0, 0.62);
                    giro = (r.z - 0.5) * 0.5;
                    color = (_MapaCielo.rgb * 0.55 + _MapaColorSol.rgb * 0.3) * half3(0.56, 0.47, 0.36);
                    fuerza = (half)(pow(1.0 - edad, 1.6) * 0.6);
                    tapa = 1;
                }
                else
                {
                    vida = 0.45 + 0.75 * r.y;
                    float edad = saturate(t / vida);
                    float3 sale = rumbo * (3.0 + 6.5 * r.z) + float3(0, 2.5 + 6.5 * r.w, 0);
                    centro = sale * t + float3(0, 0.1 - 7.5 * t * t, 0);
                    float piso = _Suelo + 0.03;
                    centro.y = max(centro.y, piso);
                    // La mitad son chispas y la otra mitad, tierra.
                    half chispa = step(0.45, r.x);
                    float3 va = TransformWorldToViewDir(TransformObjectToWorldDir(sale + float3(0, -15.0 * t, 0), false));
                    giro = atan2(va.y, va.x) - 1.5708;
                    talla = lerp(float2(0.03, 0.045), float2(0.014, 0.13 * (1.0 - 0.6 * edad)), chispa) * (centro.y > piso + 0.001 ? 1.0 : 0.6);
                    color = lerp(half3(0.07, 0.055, 0.04) * (_MapaCielo.rgb + 0.4), lerp(half3(3.2, 2.1, 0.9), half3(1.8, 0.45, 0.08), (half)edad), chispa);
                    fuerza = (half)saturate((1.0 - edad) * 4.0);
                    tapa = 1.0 - chispa;
                }

                talla *= step(t, vida + 0.25);
                float3 vista = TransformWorldToView(TransformObjectToWorld(centro));
                float2 p = e.posicion.xy;
                s.esquina = p;
                p *= talla;
                p = float2(p.x * cos(giro) - p.y * sin(giro), p.x * sin(giro) + p.y * cos(giro));
                vista.xy += p;
                // El humo y el fuego se adelantan algo, para no cortarse contra el suelo.
                vista.z += clase < 3.5 ? 0.35 : 0.0;
                s.posicion = TransformWViewToHClip(vista);
                s.color = half4(color, fuerza);
                s.forma = half3(clase, tapa, r.z);
                return s;
            }

            // Manchas redondas que se cruzan: de lejos parece humo revuelto.
            half Revuelto(half2 p, half azar)
            {
                half2 q = p * 2.3 + azar * 23.0;
                half n = sin(q.x + 1.7 * sin(q.y * 1.3 + azar * 9.0)) * sin(q.y + 1.5 * sin(q.x * 1.1));
                q = p * 5.1 + azar * 41.0;
                n = n * 0.65 + 0.35 * sin(q.x + 1.3 * sin(q.y)) * sin(q.y + 1.2 * sin(q.x * 1.2));
                return n;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half2 p = (half2)s.esquina;
                half r = length(p);
                half f;
                half3 color = s.color.rgb;
                if (s.forma.x < 0.5)
                {
                    half puntas = 0.7 + 0.3 * cos(atan2(p.y, p.x) * 9.0 + s.forma.z * 20.0);
                    f = pow(saturate(1.0 - r / puntas), 2.0) + 0.5 * pow(saturate(1.0 - r), 3.0);
                }
                else if (s.forma.x < 3.5)
                {
                    half n = Revuelto(p, s.forma.z);
                    f = smoothstep(1.0, 0.25, r + n * 0.3);
                    // Los bultos de arriba, más claros: le da volumen.
                    color *= 0.82 + 0.3 * n + 0.22 * p.y;
                }
                else
                    f = smoothstep(1.0, 0.35, r);
                half a = saturate(f) * s.color.a;
                return half4(color * a, a * s.forma.y);
            }
            ENDHLSL
        }
    }
}
