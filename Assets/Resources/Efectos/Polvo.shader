// El polvo y las esquirlas que saltan donde pega una bala, del color del suelo de cada mapa. Los coloca Impactos.cs.
Shader "LightWars/Polvo"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+9" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _MapaSuelo;
            half4 _MapaCielo;
            half4 _MapaColorSol;

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                float4 datos : TEXCOORD0; // esquina, suerte (de 1 a 2, las esquirlas) y a qué hora saltó
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 lugar : TEXCOORD0;
                half4 color : TEXCOORD1;
            };

            float3 Azar(float s) { return frac(sin(float3(s * 91.7 + 1.0, s * 47.3 + 2.0, s * 133.1 + 3.0)) * 4375.85) * 2.0 - 1.0; }

            Salida Vertice(Entrada e)
            {
                Salida s = (Salida)0;
                float edad = _Time.y - e.datos.w;
                bool esquirla = e.datos.z >= 1.0;
                float suerte = frac(e.datos.z);
                float dura = esquirla ? 0.55 : 0.5 + 0.6 * suerte;
                if (edad < 0.0 || edad > dura)
                    return s;
                float t = edad / dura;
                float3 azar = Azar(suerte + 0.13);
                float3 hacia = normalize(e.normal + azar * (esquirla ? 0.75 : 0.45));
                float3 centro = e.posicion.xyz + e.normal * 0.03;
                float2 esquina = e.datos.xy;
                float tamano;
                if (esquirla)
                {
                    centro += hacia * (3.2 + 2.6 * suerte) * edad * (1.0 - 0.4 * t) + float3(0, -4.9 * edad * edad, 0);
                    tamano = 0.008 + 0.012 * frac(suerte * 7.0);
                }
                else
                {
                    // Sale de golpe, se frena en el aire y se abre.
                    centro += hacia * (0.42 * (1.0 - exp(-7.0 * edad)) * (0.5 + suerte)) + float3(0.1, 0.16, 0.05) * edad;
                    tamano = 0.05 + 0.24 * sqrt(t) * (0.6 + 0.6 * suerte);
                    float g = azar.x * 3.0 + edad * azar.y * 2.0;
                    esquina = float2(esquina.x * cos(g) - esquina.y * sin(g), esquina.x * sin(g) + esquina.y * cos(g));
                }
                float3 vista = TransformWorldToView(centro);
                // Con telescopio, de muy lejos, sigue viéndose dónde pega.
                vista.xy += esquina * tamano;
                s.posicion = TransformWViewToHClip(vista);
                s.lugar = half4(e.datos.xy, suerte * 10.0, esquirla ? 1.0 : 0.0);
                half3 tierra = _MapaSuelo.rgb / max(max(_MapaSuelo.r, _MapaSuelo.g), max(_MapaSuelo.b, 0.05));
                half3 luz = _MapaCielo.rgb * 0.75 + _MapaColorSol.rgb * 0.28;
                s.color = half4(saturate(tierra * luz * (esquirla ? 0.55 : 0.95)), esquirla ? 1.0 - t * t : 0.62 * (1.0 - t) * saturate(t * 14.0));
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half r = length(s.lugar.xy);
                if (s.lugar.w > 0.5)
                    return half4(s.color.rgb, s.color.a * step(r, 0.95));
                half2 p = s.lugar.xy * 2.3 + s.lugar.z;
                half nube = 0.5 + 0.25 * (sin(p.x * 2.1 + sin(p.y * 1.7)) + sin(p.y * 2.6 + sin(p.x * 3.1)));
                half a = saturate(1.0 - r) * (0.45 + 0.9 * nube);
                return half4(s.color.rgb * (0.9 + 0.2 * nube), saturate(a * 1.4) * s.color.a);
            }
            ENDHLSL
        }
    }
}
