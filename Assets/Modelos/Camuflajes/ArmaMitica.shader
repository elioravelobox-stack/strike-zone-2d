// Armas con camuflaje mítico (PrepararCamuflajes.cs). El dibujo envuelve el arma en metros, sin depender de cómo estén repartidas
// sus texturas, y conserva su relieve y sus sombras. Una sola pasada.
Shader "LightWars/ArmaMitica"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Color del arma", 2D) = "grey" {}
        [NoScaleOffset] _MetallicGlossMap("Metal y brillo del arma", 2D) = "white" {}
        [NoScaleOffset] _BumpMap("Relieve del arma", 2D) = "bump" {}
        [NoScaleOffset] _Patron("Dibujo; la cuarta cifra, su parte especial", 2D) = "black" {}
        _Metros("Lo que mide el dibujo", Float) = 0.2
        _Fuerza("Cuánto resalta", Float) = 1
        // En cada pareja, primero el dibujo y después su parte especial.
        _Metal("Metal", Vector) = (0, 1, 0, 0)
        _Brillo("Brillo", Vector) = (0.6, 0.8, 0, 0)
        _Luz("Luz propia: dibujo y parte especial", Vector) = (0, 0, 0, 0)
        _Late("Cuánto late", Range(0, 1)) = 0
        _Fondo("Metros que parece hundirse", Float) = 0
        _Filo("Filo de luz", Color) = (0, 0, 0, 1)
        _Hondo("Cuánto se oscurece lo oscuro", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MetallicGlossMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Patron); SAMPLER(sampler_Patron);
            CBUFFER_START(UnityPerMaterial)
            float _Metros, _Fuerza, _Late, _Fondo, _Hondo;
            half4 _Metal, _Brillo, _Luz, _Filo;
            CBUFFER_END
            // De cada pieza a los ejes del arma: Z a lo largo del cañón e Y hacia arriba. La pone CamuflajeDeArma.
            float4x4 _AlArma;

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                float4 tangente : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 tangente : TEXCOORD2;
                float3 mirada : TEXCOORD3;
                float3 enArma : TEXCOORD4;
                half3 normalArma : TEXCOORD5;
                float3 miradaArma : TEXCOORD6;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(mundo);
                s.uv = e.uv;
                s.normal = (half3)TransformObjectToWorldNormal(e.normal);
                s.tangente = half4(TransformObjectToWorldDir(e.tangente.xyz), e.tangente.w);
                s.mirada = GetWorldSpaceViewDir(mundo);
                s.enArma = mul(_AlArma, float4(e.posicion.xyz, 1)).xyz;
                s.normalArma = (half3)normalize(mul((float3x3)_AlArma, e.normal));
                s.miradaArma = mul((float3x3)_AlArma, TransformWorldToObjectDir(normalize(s.mirada), false));
                return s;
            }

            half4 Dibujo(float3 p, half3 peso)
            {
                p /= _Metros;
                return SAMPLE_TEXTURE2D(_Patron, sampler_Patron, p.zy) * peso.x + SAMPLE_TEXTURE2D(_Patron, sampler_Patron, p.zx) * peso.y
                    + SAMPLE_TEXTURE2D(_Patron, sampler_Patron, p.xy) * peso.z;
            }

            half4 Punto(Salida s, bool deFrente : SV_IsFrontFace) : SV_Target
            {
                half3 v = (half3)normalize(s.mirada);
                half3 n = normalize(s.normal);
                half3 t = normalize(s.tangente.xyz + half3(0, 1e-4, 0));
                half3 relieve = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, s.uv));
                n = normalize(t * relieve.x + cross(n, t) * (s.tangente.w * relieve.y) + n * relieve.z);
                n = deFrente ? n : -n;

                half3 peso = abs(normalize(s.normalArma));
                peso = peso * peso * peso * peso;
                peso /= peso.x + peso.y + peso.z;
                float3 miradaArma = normalize(s.miradaArma);
                float3 sitio = s.enArma - miradaArma * _Fondo;
                half4 dibujo = Dibujo(sitio, peso);
                // Las estrellas del fondo quedan más lejos que el gas.
                if (_Fondo > 0.0)
                    dibujo.a = max(dibujo.a, Dibujo(sitio * 1.7 - miradaArma * _Fondo * 3.0, peso).a);

                if (_Hondo > 1.0)
                {
                    half alto = max(dibujo.r, max(dibujo.g, dibujo.b));
                    dibujo.rgb = lerp(alto.xxx * 0.6, dibujo.rgb, 0.84) * pow(max(alto, 1e-3), _Hondo - 1.0);
                }

                // Lo claro y lo oscuro del arma se mantiene debajo del dibujo.
                half3 original = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv).rgb;
                half talla = 0.5 + 0.85 * saturate(sqrt(dot(original, half3(0.3, 0.59, 0.11))) * 1.35);
                half gastado = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, s.uv).a;
                half especial = dibujo.a;
                half3 color = dibujo.rgb * talla * _Fuerza;
                half metal = lerp(_Metal.x, _Metal.y, especial);
                half brillo = saturate(lerp(_Brillo.x, _Brillo.y, especial) + (gastado - 0.5) * 0.2);

                Light sol = GetMainLight();
                half3 luz = sol.color * saturate(dot(n, sol.direction)) + SampleSH(n);
                // Reflejos de un cielo claro por arriba y un suelo oscuro.
                half3 r = reflect(-v, n);
                half3 espejo = SampleSH(r) * lerp(0.45, 2.1, smoothstep(-0.3, 0.65, r.y));
                half destello = pow(saturate(dot(r, sol.direction)), exp2(2.5 + brillo * 6.0)) * (0.2 + brillo * brillo * 2.6);
                half roce = pow(1.0 - saturate(dot(n, v)), 4.0);

                half3 total = color * luz * (1.0 - 0.75 * metal);
                total += color * (espejo + sol.color * 0.25) * (metal * brillo * 1.35);
                total += espejo * (brillo * (0.05 + 0.5 * roce) * (1.0 - metal));
                total += lerp(half3(0.06, 0.06, 0.06), color, metal) * sol.color * destello;
                total += _Filo.rgb * roce;

                // La luz recorre el arma desde la culata hacia la boca.
                half pulso = 1.0 + _Late * (sin(_Time.y * 2.4 - s.enArma.z * 11.0) * 0.6 + sin(_Time.y * 5.3 + s.enArma.y * 23.0) * 0.18);
                total += dibujo.rgb * (_Luz.x + _Luz.y * especial * pulso);
                return half4(total, 1);
            }
            ENDHLSL
        }

        // Lo que tapa el sol, para la sombra en vivo de los gráficos altos.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
