// Pinta en el menú la imagen de un personaje 3D (Maniqui.cs). Las luces de sus efectos no tapan el fondo: se suman a él.
Shader "LightWars/Figura"
{
    Properties
    {
        [PerRendererData] _MainTex("Imagen", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Datos
            {
                float4 posicion : POSITION;
                half4 color : COLOR;
                float2 dibujo : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : COLOR;
                float2 dibujo : TEXCOORD0;
            };

            Salida Vertice(Datos d)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(d.posicion.xyz);
                s.color = d.color;
                s.dibujo = d.dibujo;
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, s.dibujo);
                return half4(c.rgb * s.color.rgb, c.a) * s.color.a;
            }
            ENDHLSL
        }
    }
}
