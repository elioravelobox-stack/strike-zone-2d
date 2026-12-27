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

// Color de la bruma en cada dirección y, en la cuarta cifra, cuánto tapa. Se calcula por esquina, que es más barato.
half4 Bruma(float3 mundo)
{
    float3 hacia = mundo - _WorldSpaceCameraPos;
    float lejos = length(hacia);
    half alSol = saturate(dot(hacia / max(lejos, 0.001), _MapaSol.xyz));
    half tapa = 1.0 - exp(-max(lejos - 4.0, 0.0) * _MapaNiebla.w);
    return half4(lerp(_MapaNiebla.rgb, _MapaNieblaSol.rgb, alSol * alSol * alSol), tapa);
}

// Aviva los tonos medios y guarda detalle en lo muy claro, como una película.
half3 Revelar(half3 c)
{
    return saturate((c * (2.2 * c + 0.12)) / (c * (2.0 * c + 0.62) + 0.13));
}
#endif
