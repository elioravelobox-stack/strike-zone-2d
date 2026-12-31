// Paredes, suelo y objetos de los mapas. La luz viene calculada de antemano (Obra.Luz.cs): aquí solo se mezclan texturas.
Shader "LightWars/Mapa"
{
    Properties
    {
        _BaseMap("Textura", 2D) = "white" {}
        _Encima("Musgo o losas", 2D) = "white" {}
        [NoScaleOffset] _Luces("Luz", 2D) = "white" {}
        // Hacia dónde mira cada punto y, en el azul, cuánto brilla. Lo prepara TexturasMapa.cs.
        [NoScaleOffset] _Relieve("Relieve", 2D) = "bump" {}
        _Hondo("Cuánto se marca el relieve", Range(0, 2)) = 1
        _Brillo("Cuánto brilla", Range(0, 2)) = 0.3
        _Mojado("Charcos", Range(0, 1)) = 0
        _Destello("Destellos de nieve", Range(0, 1)) = 0
        _Gris("Cuánto pierde de su color", Range(0, 1)) = 0
        _EscalaEncima("Escala de la segunda", Float) = 1
        _TinteEncima("Cuánto tiñe el color a la segunda", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            // Se apaga con los gráficos bajos.
            #pragma multi_compile_fragment _ MAPA_RELIEVE
            // La sombra en vivo de los personajes, con los gráficos altos.
            #pragma multi_compile_fragment _ MAPA_SOMBRAS
            #include "Mapa.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Encima); SAMPLER(sampler_Encima);
            TEXTURE2D(_Luces); SAMPLER(sampler_Luces);
            TEXTURE2D(_Relieve); SAMPLER(sampler_Relieve);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float _EscalaEncima;
            half _TinteEncima;
            half _Hondo;
            half _Brillo;
            half _Mojado;
            half _Destello;
            half _Gris;
            CBUFFER_END

            struct Entrada
            {
                float4 posicion : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uvLuz : TEXCOORD1;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float2 uvLuz : TEXCOORD1;
                half4 bruma : TEXCOORD2;
                float3 mundo : TEXCOORD3;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(mundo);
                s.color = half4(e.color.rgb * 2.0, e.color.a);
                s.uv = float4(e.uv, e.uv * _EscalaEncima);
                // Viene agrandado: ver EscalaLuz en Obra.Luz.cs.
                s.uvLuz = e.uvLuz / 16.0;
                s.bruma = Bruma(mundo);
                s.mundo = mundo;
                return s;
            }

            #ifdef MAPA_RELIEVE
            // Lo que cambia la luz ya calculada al inclinarse cada punto, y lo que brilla.
            half3 Relieve(Salida s, half cubre, inout half3 base, inout half3 luz)
            {
                float3 hacia = _WorldSpaceCameraPos - s.mundo;
                float lejos = length(hacia);
                half3 mira = hacia / lejos;
                // La cara se saca de los puntos vecinos: así las mallas no tienen que guardarla.
                float3 cara = cross(ddy(s.mundo), ddx(s.mundo));
                cara /= max(length(cara), 1e-20);
                cara = dot(cara, mira) < 0 ? -cara : cara;
                // Los mismos ejes con que Obra.cs proyecta las texturas.
                half echada = step(0.72, abs(cara.y));
                // En lo que está de pie, |cara.xz| nunca baja de 0,69.
                float3 ladoU = lerp(float3(-cara.z, 0, cara.x) / max(length(cara.xz), 0.1), float3(1, 0, 0), echada);
                float3 ladoV = lerp(cross(ladoU, cara), float3(0, 0, 1), echada);
                half3 guardado = SAMPLE_TEXTURE2D(_Relieve, sampler_Relieve, s.uv.xy).rgb;
                half2 inclina = (guardado.xy * 2.0 - 1.0) * (_Hondo * saturate(1.5 - lejos * 0.05) * (1.0 - 0.65 * cubre));
                half brillo = guardado.b * _Brillo;

                half charco = 0;
                if (_Mojado > 0)
                {
                    // Charcos en los bajos, con gotas que los rizan.
                    float2 p = s.mundo.xz;
                    half agua = sin(p.x * 0.62 + sin(p.y * 0.47) * 1.6) * sin(p.y * 0.71 + sin(p.x * 0.39) * 1.4);
                    charco = smoothstep(0.18, 0.42, agua - guardado.b * 0.3 + 0.15) * _Mojado * echada;
                    float2 rizo = sin(p * 21.0 + _Time.y * float2(5.1, 4.3)) * sin(p.yx * 17.0 - _Time.y * 3.7);
                    inclina = lerp(inclina * 0.8, rizo * 0.02, charco);
                    base *= lerp(0.8, 0.5, charco);
                    brillo = lerp(brillo + 0.25 * _Mojado, 1.0, charco);
                }

                float3 punto = normalize(cara + ladoU * inclina.x + ladoV * inclina.y);
                // Donde da el sol manda su dirección; en la sombra, la luz baja del cielo.
                half alSol = saturate(dot(luz, half3(0.3, 0.59, 0.11)) / max(dot(_MapaColorSol.rgb, half3(0.3, 0.59, 0.11)), 0.01) * 1.6 - 0.6);
                float3 viene = normalize(lerp(float3(0, 1, 0) + cara * 0.7, _MapaSol.xyz, alSol));
                luz *= max(0.25, 1.0 + 1.1 * (dot(punto, viene) - dot(cara, viene)));

                float3 medio = normalize(float3(viene) + mira);
                half3 suma = _MapaColorSol.rgb * (pow(saturate(dot(punto, medio)), lerp(48.0, 160.0, charco)) * brillo * alSol * lerp(0.35, 1.0, charco));
                if (_Brillo > 0.5 || _Mojado > 0)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float3 a = _MapaLamparas[i].xyz - s.mundo;
                        float d = length(a);
                        float3 h = normalize(a / d + mira);
                        suma += _MapaLuces[i].rgb * (pow(saturate(dot(punto, h)), lerp(90.0, 240.0, charco)) * brillo * lerp(0.2, 1.0, charco) * saturate(1.0 - d * _MapaLamparas[i].w) * saturate(dot(cara, a / d) * 4.0));
                    }
                }
                if (_Destello > 0 && lejos < 16.0)
                {
                    // Cristales sueltos: cada uno solo brilla desde un sitio, así que centellean al caminar.
                    float2 celda = floor(s.mundo.xz * 70.0);
                    float suerte = frac(sin(dot(celda, float2(12.9898, 78.233))) * 43758.5453);
                    half chispa = saturate(1.0 - abs(frac(suerte * 57.0 + dot(mira, float3(9.0, 5.0, 7.0))) - 0.5) * 9.0);
                    suma += _MapaColorSol.rgb * (step(0.972, suerte) * chispa * alSol * _Destello * saturate(1.6 - lejos * 0.1) * 1.6);
                }
                // De refilón, el agua, el hielo y el metal devuelven el cielo.
                half roce = 0.05 + 0.95 * pow(1.0 - saturate(dot(punto, mira)), 4.0);
                half3 cielo = _Brillo > 0.5 || _Mojado > 0 ? CieloReflejado(reflect(-mira, punto), saturate(1.0 - brillo)) : _MapaNiebla.rgb;
                // Donde apenas llega luz tampoco se ve el cielo.
                half abierto = saturate(dot(luz, half3(0.3, 0.59, 0.11)) * 2.2);
                return suma + cielo * (roce * brillo * (0.25 + 0.75 * charco) * lerp(0.3, 1.0, abierto));
            }
            #endif

            half4 Punto(Salida s) : SV_Target
            {
                half4 guardada = SAMPLE_TEXTURE2D(_Luces, sampler_Luces, s.uvLuz);
                half3 luz = guardada.rgb * guardada.rgb * 3.0;
                #ifdef MAPA_SOMBRAS
                half pasa = SombraViva(s.mundo);
                if (pasa < 1)
                {
                    // Solo se quita lo que venía del sol: queda la luz del cielo.
                    half daElSol = saturate(dot(luz, half3(0.3, 0.59, 0.11)) / max(dot(_MapaColorSol.rgb, half3(0.3, 0.59, 0.11)), 0.01) * 2.4 - 0.7);
                    luz = lerp(luz, min(luz, _MapaCielo.rgb * 0.72), (1.0 - pasa) * daElSol);
                }
                #endif
                half3 base = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, s.uv.xy, GRANO).rgb;
                base = lerp(base, dot(base, half3(0.3, 0.59, 0.11)), _Gris);
                half3 encima = SAMPLE_TEXTURE2D_BIAS(_Encima, sampler_Encima, s.uv.zw, GRANO).rgb;
                // El musgo se agarra primero a las grietas, que son lo oscuro de la piedra.
                half hueco = 0.42 - dot(base, half3(0.35, 0.5, 0.15));
                half cubre = saturate((guardada.a + s.color.a - 0.5 + hueco * 0.55) * 4.5);
                encima *= lerp(half3(1, 1, 1), s.color.rgb, _TinteEncima);
                half3 tono = lerp(base * s.color.rgb, encima, cubre);
                half3 brilla = 0;
                #ifdef MAPA_RELIEVE
                brilla = Relieve(s, cubre, tono, luz);
                #endif
                half3 color = Revelar(tono * luz + brilla);
                return half4(lerp(color, s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }
    }
}
