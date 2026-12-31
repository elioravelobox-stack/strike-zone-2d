// Las cosas pequeñas que se esculpen en el editor (PrepararEquipo.cs): la granada y, para sus fotos, los chalecos. El color, el metal y el
// brillo van en cada punto de la malla.
Shader "LightWars/Objeto"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-9" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertice
            #pragma fragment Punto
            #include "../Mapas/Mapa.hlsl"

            struct Entrada
            {
                float4 posicion : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;     // la cuarta cifra, cuánta luz llega a ese rincón
                half4 datos : TEXCOORD0; // metal, brillo, luz propia y grano
            };

            struct Salida
            {
                float4 posicion : SV_POSITION;
                half4 color : TEXCOORD0;
                half4 datos : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 mirada : TEXCOORD3;
                half4 bruma : TEXCOORD4;
                float3 suya : TEXCOORD5;
            };

            Salida Vertice(Entrada e)
            {
                Salida s;
                float3 mundo = TransformObjectToWorld(e.posicion.xyz);
                s.posicion = TransformWorldToHClip(mundo);
                s.color = e.color;
                s.datos = e.datos;
                s.normal = (half3)TransformObjectToWorldNormal(e.normal);
                s.mirada = (half3)normalize(_WorldSpaceCameraPos - mundo);
                s.bruma = Bruma(mundo);
                s.suya = e.posicion.xyz;
                return s;
            }

            half4 Punto(Salida s) : SV_Target
            {
                half3 n = normalize(s.normal);
                half3 v = normalize(s.mirada);
                half3 color = s.color.rgb;
                half libre = s.color.a, metal = s.datos.x, brillo = s.datos.y;
                // Tela: la trama de los hilos.
                if (s.datos.w > 0.5 && s.datos.w < 1.5)
                    color *= 0.88 + 0.16 * (half)(sin(s.suya.x * 1500.0 + s.suya.z * 900.0) * sin(s.suya.y * 1500.0));
                half3 l = (half3)_MapaSol.xyz;
                half3 cielo = lerp(_MapaSuelo.rgb, _MapaCielo.rgb, n.y * 0.5 + 0.5) * (0.3 + 0.7 * libre);
                half3 luz = _MapaColorSol.rgb * (saturate(dot(n, l)) * lerp(0.4, 1.0, libre)) + cielo;
                half3 r = reflect(-v, n);
                half3 espejo = lerp(_MapaSuelo.rgb * 0.6, _MapaCielo.rgb * 1.8, smoothstep(-0.25, 0.6, r.y));
                espejo = lerp(espejo, CieloReflejado(r, 1.0 - brillo) * 1.8, 0.55 * smoothstep(-0.05, 0.3, r.y));
                half destello = pow(saturate(dot(r, l)), exp2(3.0 + brillo * 6.0)) * (0.2 + brillo * brillo * 3.0);
                half roce = pow(1.0 - saturate(dot(n, v)), 4.0);
                half3 total = color * luz * (1.0 - 0.72 * metal);
                total += color * espejo * (metal * brillo * 1.3 * libre);
                total += lerp(half3(0.05, 0.05, 0.05), color, metal) * _MapaColorSol.rgb * destello;
                total += _MapaCielo.rgb * (0.22 * roce * libre);
                total = Revelar(total) + color * s.datos.z;
                return half4(lerp(total, s.bruma.rgb, s.bruma.a), 1);
            }
            ENDHLSL
        }
    }
}
