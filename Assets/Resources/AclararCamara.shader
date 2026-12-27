// Dibuja la imagen de la cámara aclarándola. La cuenta es la de Claridad.Aclarar: sube mucho lo oscuro,
// casi nada lo claro, y no cambia los colores.
Shader "LightWars/AclararCamara"
{
    Properties
    {
        _MainTex ("Imagen", 2D) = "black" {}
        _Ganancia ("Ganancia", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Opaque" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertice
            #pragma fragment Fragmento
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Ganancia;

            struct Entrada
            {
                float4 posicion : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Salida Vertice(Entrada entrada)
            {
                Salida salida;
                UNITY_SETUP_INSTANCE_ID(entrada);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(salida);
                salida.posicion = UnityObjectToClipPos(entrada.posicion);
                salida.uv = entrada.uv;
                return salida;
            }

            float4 Fragmento(Salida entrada) : SV_Target
            {
                float3 color = tex2D(_MainTex, entrada.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                // Las versiones exactas: las rápidas de Unity cambian el color de lo más oscuro.
                color = float3(LinearToGammaSpaceExact(color.r), LinearToGammaSpaceExact(color.g), LinearToGammaSpaceExact(color.b));
                #endif
                float brillo = max(color.r, max(color.g, color.b));
                color *= _Ganancia / (1.0 + brillo * (_Ganancia - 1.0));
                #ifndef UNITY_COLORSPACE_GAMMA
                color = float3(GammaToLinearSpaceExact(color.r), GammaToLinearSpaceExact(color.g), GammaToLinearSpaceExact(color.b));
                #endif
                return float4(color, 1.0);
            }
            ENDCG
        }
    }
}
