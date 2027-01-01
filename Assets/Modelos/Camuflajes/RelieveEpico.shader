// Las piezas que le salen al arma con un camuflaje épico (PrepararRelieves.Epicos.cs): huesos, astillas y ojos, en una malla y una
// pasada. Cada punto trae su color, su acabado, cuánto se le ven las grietas y si se enciende al disparar.
Shader "LightWars/RelieveEpico"
{
    Properties
    {
        [NoScaleOffset] _Placas("Placas", 2D) = "grey" {}
        [NoScaleOffset] _Humo("Humo", 2D) = "black" {}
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
            #include "Epico.hlsl"

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                half3 normal : TEXCOORD0;
                float3 mirada : TEXCOORD1;
                half4 acabado : TEXCOORD2;
                float3 enArma : TEXCOORD3;
                half3 normalArma : TEXCOORD4;
                float3 miradaArma : TEXCOORD5;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(Girado(e.posicion.xyz, e.giro, e.eje.xyz, true));
                s.posicion = TransformWorldToHClip(mundo);
                s.color = e.color;
                s.normal = (half3)TransformObjectToWorldNormal(Girado(e.normal, e.giro, e.eje.xyz, false));
                s.mirada = GetWorldSpaceViewDir(mundo);
                s.acabado = (half4)e.acabado;
                s.enArma = e.posicion.xyz;
                s.normalArma = (half3)e.normal;
                s.miradaArma = TransformWorldToObjectDir(normalize(s.mirada), false);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half3 v = (half3)normalize(s.mirada);
                half3 n = normalize(s.normal);
                half3 color = s.color.rgb;
                half luce = saturate(s.color.a * 2.0);
                half3 dentro = 0.0;
                half tapa = 1.0;
                half brillo = s.acabado.y;
                UNITY_BRANCH
                if (s.acabado.z > 0.01)
                {
                    Epica e = Abrir(s.enArma, normalize(s.normalArma), normalize(s.miradaArma), s.acabado.z, 0.6);
                    n = normalize(n + (half3)TransformObjectToWorldDir(e.empuja, false));
                    color *= lerp(1.0, 0.55 + 0.9 * e.tono + e.canto * 0.8, s.acabado.z);
                    brillo = saturate(brillo + e.canto * 0.2);
                    tapa = 1.0 - e.abierta * 0.93;
                    dentro = e.luz;
                }
                half3 total = Alumbrar(color, s.acabado.x, brillo, n, v) * tapa + dentro;
                // Lo que despierta con los disparos es una brasa en calma.
                half energia = saturate((half)_Pulso.x + Onda(s.enArma.z));
                half vive = lerp(1.0 + 0.8 * energia, 0.3 + 0.08 * sin(_Time.y * 2.1) + 1.9 * energia, s.acabado.w);
                half3 encendido = s.color.rgb * vive * (0.65 + 0.6 * saturate(dot(n, v)));
                return half4(lerp(total, encendido, luce), 1);
            }
            ENDHLSL
        }
    }
}
