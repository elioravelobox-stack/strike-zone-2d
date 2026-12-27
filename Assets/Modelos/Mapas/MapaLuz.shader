// Lo que brilla de noche en los mapas: focos, ventanas encendidas y el resplandor que los rodea.
Shader "LightWars/MapaLuz"
{
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Mapa.hlsl"

            struct Entrada
            {
                float4 posicion : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 tamano : TEXCOORD1;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half3 color : COLOR;
                half2 lugar : TEXCOORD0;
            };

            // Con tamaño es un resplandor: sus cuatro esquinas llegan juntas y se separan mirando a la cámara.
            // Sin tamaño es una superficie encendida, como una ventana.
            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                float3 vista = TransformWorldToView(mundo);
                // Se adelanta para que la propia lámpara no lo corte.
                float adelanta = e.tamano.x > 0.0 ? min(0.35, max(0.0, -vista.z - 0.5)) : 0.0;
                vista += float3(e.uv * e.tamano.x, adelanta);
                s.posicion = TransformWViewToHClip(vista);
                s.lugar = e.tamano.x > 0.0 ? e.uv : 0.0;
                s.color = e.color.rgb * (e.color.a * 2.0) * (1.0 - 0.8 * Bruma(mundo).a);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half queda = saturate(1.0 - length(s.lugar));
                return half4(s.color * (queda * queda * queda), 1);
            }
            ENDHLSL
        }
    }
}
