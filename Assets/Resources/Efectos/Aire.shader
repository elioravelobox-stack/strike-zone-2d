// Lo que flota en el aire de cada mapa: polen, llovizna o arena. Las motas dan vueltas dentro de una caja que acompaña a quien mira.
Shader "LightWars/Aire"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1, 1, 1, 1)
        _Caja("Caja, en metros", Vector) = (16, 8, 16, 0)
        _Viento("Hacia dónde va, en metros por segundo", Vector) = (0, 0, 0, 0)
        // Ancho, largo, cuánto se mece y cuánto parpadea.
        _Forma("Forma", Vector) = (0.02, 0.02, 0.3, 0)
        _Cuanto("Cuántas se ven", Range(0, 1)) = 1
        [Enum(Suma luz, 1, Tapa, 10)] _Detras("Lo de detrás", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha [_Detras]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _Caja;
            float4 _Viento;
            float4 _Forma;
            float _Cuanto;
            CBUFFER_END
            float _AuraMenos;

            struct Entrada
            {
                float3 semilla : POSITION;
                float4 esquina : TEXCOORD0;
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half3 forma : TEXCOORD0;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 ojo = _WorldSpaceCameraPos;
                float azar = e.esquina.z;
                float3 p = e.semilla * _Caja.xyz + _Viento.xyz * (_Time.y * (0.75 + 0.5 * azar));
                p += _Forma.z * sin(_Time.y * (0.5 + azar) + float3(azar * 40.0, azar * 71.0, azar * 93.0));
                float3 d = (frac((p - ojo) / _Caja.xyz + 0.5) - 0.5) * _Caja.xyz;
                p = ojo + d;

                float3 borde = abs(d) / _Caja.xyz;
                half ve = saturate((0.5 - max(borde.x, max(borde.y, borde.z))) * 8.0) * saturate(length(d) * 1.5 - 0.7);
                ve *= step(e.esquina.w, _Cuanto * (1.0 - _AuraMenos));
                ve *= lerp(1.0, saturate(sin(_Time.y * (1.2 + azar * 1.6) + azar * 50.0) * 1.6 - 0.4), _Forma.w);

                // Las largas van tendidas en el sentido del viento.
                float3 mira = normalize(d);
                float3 arriba = _Forma.y > _Forma.x * 1.5 ? normalize(_Viento.xyz) : float3(0, 1, 0);
                float3 lado = normalize(cross(arriba, mira) + float3(1e-4, 0, 0));
                if (_Forma.y <= _Forma.x * 1.5)
                    arriba = cross(mira, lado);
                float tamano = 0.7 + 0.6 * azar;
                p += lado * (e.esquina.x * _Forma.x * tamano) + arriba * (e.esquina.y * _Forma.y * tamano);
                s.posicion = ve > 0.003 ? TransformWorldToHClip(p) : float4(0, 0, 0, 0);
                s.forma = half3(e.esquina.xy, ve);
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half r = saturate(1.0 - dot(s.forma.xy, s.forma.xy));
                return half4(_Color.rgb, _Color.a * r * r * s.forma.z);
            }
            ENDHLSL
        }
    }
}
