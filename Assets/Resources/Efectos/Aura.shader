// Efectos que flotan alrededor de un personaje o de un arma (Aura.cs): brasas, llamas, copos, hojas, burbujas, rayos, estrellas, esquirlas y humo.
// Todas las partículas van en una sola malla y las mueve la tarjeta gráfica: el teléfono no hace cuentas por cada una.
Shader "LightWars/Aura"
{
    Properties
    {
        // Dos clases de partícula a la vez. Cada una: radio de dentro y de fuera, y de qué altura a qué altura nace.
        _Zona1("Zona 1", Vector) = (0.2, 0.4, 0, 1.6)
        _Zona2("Zona 2", Vector) = (0.2, 0.4, 0, 1.6)
        // Metros por segundo hacia arriba, vueltas, cuánto se menea y segundos que dura.
        _Mueve1("Mueve 1", Vector) = (0.4, 0.5, 0.05, 1.5)
        _Mueve2("Mueve 2", Vector) = (0.4, 0.5, 0.05, 1.5)
        // Tamaño al nacer y al morir, cuánto se alarga y qué forma tiene.
        _Talla1("Talla 1", Vector) = (0.03, 0.01, 1, 0)
        _Talla2("Talla 2", Vector) = (0.03, 0.01, 1, 0)
        // La cuarta cifra: lo fuerte que se ve, y cuánto tapa lo de detrás en vez de sumarle luz.
        [HDR] _Nace1("Nace 1", Color) = (1, 1, 1, 1)
        [HDR] _Muere1("Muere 1", Color) = (1, 1, 1, 0)
        [HDR] _Nace2("Nace 2", Color) = (1, 1, 1, 1)
        [HDR] _Muere2("Muere 2", Color) = (1, 1, 1, 0)
        // Si no es cero, las partículas nacen a lo largo del cañón, de aquí hasta aquí.
        _Largo("Largo", Vector) = (0, 0, 0, 0)
        // Cuánto arrastra a las de cada clase hacia la boca del cañón.
        _Entra("Entra", Vector) = (0, 0, 0, 0)
        _Arrastre("Velocidad de quien lo lleva", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }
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
            float4 _Zona1, _Zona2, _Mueve1, _Mueve2, _Talla1, _Talla2, _Largo, _Entra, _Arrastre;
            half4 _Nace1, _Muere1, _Nace2, _Muere2;
            CBUFFER_END
            // Qué parte se deja sin dibujar, de 0 a 1, en los teléfonos más justos.
            float _AuraMenos;
            // La energía de los últimos disparos, de 0 a 1, en los camuflajes que responden.
            float4 _Pulso;

            struct Entrada
            {
                float4 posicion : POSITION; // la esquina, de -1 a 1
                float4 azar : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 esquina : TEXCOORD0;
                half4 color : TEXCOORD1;
                half4 forma : TEXCOORD2; // cuál, cuánto tapa, un número al azar y la edad
            };

            float4 Azar(float4 p)
            {
                p = frac(p * float4(0.1031, 0.1030, 0.0973, 0.1099));
                p += dot(p, p.wzxy + 33.33);
                return frac((p.xxyz + p.yzzw) * p.zywx);
            }

            Salida Vertice(Entrada e)
            {
                Salida s = (Salida)0;
                float cual = step(0.5, e.azar.w);
                float4 zona = lerp(_Zona1, _Zona2, cual);
                float4 mueve = lerp(_Mueve1, _Mueve2, cual);
                float4 talla = lerp(_Talla1, _Talla2, cual);
                half4 nace = lerp(_Nace1, _Nace2, (half)cual);
                half4 muere = lerp(_Muere1, _Muere2, (half)cual);

                float vida = mueve.w * (0.7 + 0.6 * e.azar.y);
                float vueltas = _Time.y / vida + e.azar.x;
                float edad = frac(vueltas);
                float4 r = Azar(float4(e.azar.xyz * 97.0, fmod(floor(vueltas), 61.0) + 1.0) * 13.7);

                float escala = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float giro = r.x * 6.2832 + mueve.y * edad * vida;
                // Cada vez más deprisa, hasta desaparecer dentro.
                float traga = lerp(_Entra.x, _Entra.y, cual) * edad * edad;
                float radio = lerp(zona.x, zona.y, sqrt(r.y)) * (1.0 - traga);
                float menea = mueve.z * sin(edad * vida * 3.1 + r.z * 20.0);
                float3 centro;
                if (_Largo.y > _Largo.x)
                {
                    centro = float3(cos(giro) * radio, lerp(zona.z, zona.w, r.z) * (1.0 - traga) + sin(giro) * radio, lerp(lerp(_Largo.x, _Largo.y, r.w), _Largo.y, traga));
                    centro = TransformObjectToWorld(centro + float3(menea, 0, 0));
                }
                else
                    centro = TransformObjectToWorld(float3(cos(giro) * (radio + menea), lerp(zona.z, zona.w, r.z), sin(giro) * (radio + menea)));
                centro.y += mueve.x * edad * vida * escala;
                // Lo que ya salió se queda atrás cuando su dueño corre.
                centro -= _Arrastre.xyz * (edad * vida * 0.55);

                float tam = lerp(talla.x, talla.y, edad) * (0.65 + 0.7 * r.w) * escala * (1.0 + 0.45 * _Pulso.x);
                tam *= saturate(edad * 7.0) * step(e.azar.z, 1.0 - _AuraMenos);
                float2 p = e.posicion.xy;
                s.esquina = p;
                // Las que se alargan van de pie; las demás giran sobre sí mismas.
                float g = talla.z > 1.01 ? (r.x - 0.5) * 0.5 : r.x * 6.28 + edad * vida * (r.y - 0.5) * 5.0;
                p.y *= talla.z;
                p = float2(p.x * cos(g) - p.y * sin(g), p.x * sin(g) + p.y * cos(g));
                float3 vista = TransformWorldToView(centro);
                vista.xy += p * tam;
                s.posicion = TransformWViewToHClip(vista);
                half4 color = lerp(nace, muere, (half)edad);
                s.color = half4(color.rgb, nace.a * (half)((1.0 + 0.8 * _Pulso.x) * saturate(edad * 6.0) * saturate((1.0 - edad) * 2.5)));
                s.forma = half4(talla.w, muere.a, r.z, edad);
                return s;
            }

            half Hoja(half2 p)
            {
                // Dos arcos que se cruzan, con su nervio.
                half d = length(half2(abs(p.x) + 0.75, p.y)) - 1.2;
                return smoothstep(0.03, -0.05, d) * (1.0 - 0.45 * smoothstep(0.07, 0.0, abs(p.x)));
            }

            half Copo(half2 p)
            {
                half r = length(p);
                half a = atan2(p.y, p.x);
                half rayo = abs(frac(a / 1.0472 + 0.5) - 0.5) * 1.0472 * r;
                half brazos = smoothstep(0.075, 0.02, rayo) * smoothstep(0.95, 0.75, r);
                half puntas = smoothstep(0.06, 0.02, abs(rayo - abs(r - 0.55) * 0.8)) * step(0.4, r) * smoothstep(0.82, 0.7, r);
                return saturate(brazos + puntas * 0.8 + smoothstep(0.2, 0.05, r));
            }

            half4 Punto(Salida s) : SV_Target
            {
                half2 p = (half2)s.esquina;
                half r = length(p);
                half cual = s.forma.x;
                half f;
                half blanco = 0.0;
                if (cual < 0.5) // luz suave
                    f = pow(saturate(1.0 - r), 2.0);
                else if (cual < 1.5) // brasa: un punto vivo con su resplandor
                {
                    f = pow(saturate(1.0 - r), 3.0) * 0.6 + smoothstep(0.34, 0.12, r);
                    blanco = smoothstep(0.24, 0.0, r) * 0.7;
                }
                else if (cual < 2.5)
                    f = Hoja(p);
                else if (cual < 3.5)
                    f = Copo(p);
                else if (cual < 4.5) // humo
                {
                    half n = sin(p.x * 5.0 + s.forma.z * 31.0) * sin(p.y * 4.3 + s.forma.z * 17.0 + s.forma.w * 3.0);
                    f = smoothstep(1.0, 0.1, r + n * 0.16) * 0.55;
                }
                else if (cual < 5.5) // burbuja
                {
                    f = smoothstep(0.16, 0.0, abs(r - 0.8)) * 0.7 + smoothstep(0.85, 0.5, r) * 0.1;
                    blanco = smoothstep(0.26, 0.1, length(p - half2(-0.35, 0.4)));
                    f = saturate(f + blanco);
                }
                else if (cual < 6.5) // rayo
                {
                    // Cada uno, hacia un lado.
                    half g = s.forma.z * 25.0;
                    p = half2(p.x * cos(g) - p.y * sin(g), p.x * sin(g) + p.y * cos(g));
                    half y = p.y * 3.0 + s.forma.z * 40.0;
                    half zig = (abs(frac(y) - 0.5) - 0.25) * 0.9 + (abs(frac(y * 2.3) - 0.5) - 0.25) * 0.4;
                    half d = abs(p.x - zig * (1.0 - abs(p.y)));
                    half vive = step(0.35, frac(s.forma.w * 7.0 + s.forma.z));
                    f = (smoothstep(0.07, 0.015, d) + smoothstep(0.4, 0.0, d) * 0.2) * smoothstep(1.0, 0.6, r) * vive;
                    blanco = smoothstep(0.06, 0.0, d);
                }
                else if (cual < 7.5) // estrella de cuatro puntas
                {
                    half2 q = abs(p);
                    f = saturate(0.035 / (q.x * q.y * 6.0 + 0.02 + r * r * 0.35) - 0.09) * smoothstep(1.0, 0.6, r);
                    f *= 0.55 + 0.45 * sin(s.forma.w * 18.0 + s.forma.z * 20.0);
                    blanco = smoothstep(0.2, 0.0, r);
                }
                else if (cual > 8.5) // esquirla: un triángulo roto con el canto vivo
                {
                    half d = max(max(dot(p, half2(0.9, 0.44)), dot(p, half2(-0.74, 0.67))), dot(p, half2(0.1 + s.forma.z * 0.3, -0.98)));
                    f = smoothstep(0.46, 0.4, d);
                    blanco = smoothstep(0.1, 0.0, abs(d - 0.37)) * 0.35;
                }
                else // llama: ancha abajo y en punta arriba
                {
                    half alto = p.y * 0.5 + 0.5;
                    half ondea = sin(p.y * 4.0 - s.forma.w * 9.0 + s.forma.z * 20.0) * 0.22 * alto;
                    half ancho = 0.62 * sqrt(saturate(1.0 - alto)) * (0.45 + 0.55 * smoothstep(0.0, 0.3, alto)) + 0.001;
                    half d = abs(p.x + ondea) / ancho;
                    f = smoothstep(1.0, 0.1, d) * smoothstep(1.0, 0.75, alto) * smoothstep(0.0, 0.35, alto);
                    // El centro, más caliente pero del mismo color.
                    s.color.rgb = lerp(s.color.rgb, sqrt(s.color.rgb * max(s.color.r, max(s.color.g, s.color.b))), smoothstep(0.6, 0.0, d) * (1.0 - alto * 0.7));
                }
                half a = saturate(f) * s.color.a;
                half3 c = lerp(s.color.rgb, half3(1, 1, 1) * max(s.color.r, max(s.color.g, s.color.b)), blanco);
                return half4(c * a, a * s.forma.y);
            }
            ENDHLSL
        }
    }
}
