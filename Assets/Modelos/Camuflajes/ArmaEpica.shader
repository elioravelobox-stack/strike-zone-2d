// Armas con camuflaje épico (PrepararCamuflajes.cs): el metal del arma se ennegrece y se agrieta, y por dentro corre la luz.
// Responde a los disparos. Una sola pasada, más la sombra.
Shader "LightWars/ArmaEpica"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Color del arma", 2D) = "grey" {}
        [NoScaleOffset] _MetallicGlossMap("Metal y brillo del arma", 2D) = "white" {}
        [NoScaleOffset] _BumpMap("Relieve del arma", 2D) = "bump" {}
        [NoScaleOffset] _Placas("Placas", 2D) = "grey" {}
        [NoScaleOffset] _Humo("Humo", 2D) = "black" {}
        [NoScaleOffset] _Patron("Muestra para los menús", 2D) = "black" {}
        _Metros("Lo que miden las placas", Float) = 0.2
        _MetrosHumo("Lo que mide el humo", Float) = 0.24
        _Hundido("Metros que se hunde el humo", Float) = 0.012
        _Corre("A cuánto corre el humo", Float) = 0.03
        _Grieta("Ancho de las grietas", Range(0, 1)) = 0.12
        _Hueco("Lo que se abre donde se cayó el metal", Range(0, 1)) = 0.8
        _Relieve("Relieve de las placas", Float) = 0.8
        _Brasa("Luz en calma", Range(0, 1)) = 0.2
        _Metal("Metálico", Range(0, 1)) = 0.85
        _Chispa("Chispazos que lo recorren", Range(0, 1)) = 0
        _Latido("Cuánto late", Range(0, 1)) = 0
        _Oscuro("Metal", Color) = (0.03, 0.03, 0.04, 1)
        [HDR] _Honda("Luz del fondo", Color) = (0, 0.1, 0.2, 1)
        [HDR] _Viva("Luz viva", Color) = (0.2, 1, 0.9, 1)
        [HDR] _Ojos("Ojos", Color) = (1, 1, 1, 1)
        _Filo("Filo de luz", Color) = (0, 0, 0, 1)
        // Solo para FotoCamuflada.shader, que pinta la muestra.
        [HideInInspector] _Fuerza("", Float) = 1
        [HideInInspector] _Late("", Float) = 0.4
        [HideInInspector] _Luz("", Vector) = (0, 1, 0, 0)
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
            #include "Epico.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MetallicGlossMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            // De cada pieza a los ejes del arma. La pone ModeloArma.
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

            half4 Punto(Salida s, bool deFrente : SV_IsFrontFace) : SV_Target
            {
                half3 v = (half3)normalize(s.mirada);
                half3 n = normalize(s.normal);
                half3 t = normalize(s.tangente.xyz + half3(0, 1e-4, 0));
                half3 relieve = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, s.uv));
                n = normalize(t * relieve.x + cross(n, t) * (s.tangente.w * relieve.y) + n * relieve.z);

                half3 normalArma = normalize(s.normalArma);
                Epica e = Abrir(s.enArma, normalArma, normalize(s.miradaArma), 1.0, 0.0);
                n = normalize(n + (half3)TransformObjectToWorldDir(mul((float3)e.empuja, (float3x3)_AlArma), false));
                n = deFrente ? n : -n;

                // Lo claro y lo oscuro del arma se mantiene, para que no pierda sus detalles.
                half3 original = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, s.uv).rgb;
                half talla = 0.45 + 1.1 * saturate(sqrt(dot(original, half3(0.3, 0.59, 0.11))) * 1.35);
                half gastado = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, s.uv).a;
                half3 color = _Oscuro.rgb * (talla * (0.55 + 0.9 * e.tono) + e.canto * 1.6);
                half brillo = saturate(0.5 + (gastado - 0.5) * 0.45 + e.tono * 0.18 + e.canto * 0.2);
                half3 total = Alumbrar(color, _Metal, brillo, n, v) * (1.0 - e.abierta * 0.93);
                return half4(total + e.luz, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
