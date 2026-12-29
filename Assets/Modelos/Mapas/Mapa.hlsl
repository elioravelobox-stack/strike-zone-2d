// Lo que comparten los sombreados de los mapas. Los valores los pone Mapa.cs.
#ifndef LIGHTWARS_MAPA
#define LIGHTWARS_MAPA
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

half4 _MapaNiebla;
half4 _MapaNieblaSol;
float4 _MapaSol;
half4 _MapaColorSol;
half4 _MapaCielo;
half4 _MapaSuelo;

// Las lámparas más cercanas a quien mira: dónde están y su color. Hacen brillar el suelo mojado y la chapa.
float4 _MapaLamparas[4];
half4 _MapaLuces[4];

// Color de la bruma en cada dirección y, en la cuarta cifra, cuánto tapa. Se calcula por esquina, que es más barato.
half4 Bruma(float3 mundo)
{
    float3 hacia = mundo - _WorldSpaceCameraPos;
    float lejos = length(hacia);
    half alSol = saturate(dot(hacia / max(lejos, 0.001), _MapaSol.xyz));
    half tapa = 1.0 - exp(-max(lejos - 4.0, 0.0) * _MapaNiebla.w);
    return half4(lerp(_MapaNiebla.rgb, _MapaNieblaSol.rgb, alSol * alSol * alSol), tapa);
}

// Colores más vivos, sobre todo los apagados: los que ya son fuertes casi no cambian, para que no se quemen.
half3 Avivar(half3 c)
{
    half alto = max(c.r, max(c.g, c.b));
    half bajo = min(c.r, min(c.g, c.b));
    half gris = dot(c, half3(0.3, 0.59, 0.11));
    return max(0.0, gris + (c - gris) * (1.42 - 0.3 * (alto - bajo) / max(alto, 0.02)));
}

// Aviva los tonos medios y guarda detalle en lo muy claro, como una película.
half3 Revelar(half3 c)
{
    c = Avivar(c);
    return saturate((c * (2.45 * c + 0.1)) / (c * (2.2 * c + 0.62) + 0.13));
}

// Las texturas de cerca, con su grano: el teléfono elige por su cuenta una copia más borrosa de lo necesario.
#define GRANO -0.6
#endif
