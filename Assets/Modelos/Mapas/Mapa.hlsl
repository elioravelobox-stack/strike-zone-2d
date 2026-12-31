// Lo que comparten los sombreados de los mapas. Los valores los pone Mapa.cs.
#ifndef LIGHTWARS_MAPA
#define LIGHTWARS_MAPA
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

half4 _MapaNiebla;
half4 _MapaNieblaSol;
float4 _MapaSol;
half4 _MapaColorSol;
half4 _MapaCielo;
half4 _MapaSuelo;

// Las lámparas más cercanas a quien mira: dónde están y su color. Hacen brillar el suelo mojado y la chapa.
float4 _MapaLamparas[4];
half4 _MapaLuces[4];

// El cielo en pequeño, visto desde arriba. Lo prepara Obra.Fotos.cs.
TEXTURE2D(_MapaReflejo); SAMPLER(sampler_MapaReflejo);
// Cuánto deslumbra lo que pasa de blanco. Vale 0 si el teléfono no dibuja el resplandor.
half _MapaResplandor;
// 0, colores naturales; 1, más vivos.
half _MapaViveza;

// Lo que se ve reflejado del cielo en esa dirección. Lo borroso va de 0, un espejo, a 1.
half3 CieloReflejado(float3 d, half borroso)
{
    return SAMPLE_TEXTURE2D_LOD(_MapaReflejo, sampler_MapaReflejo, d.xz / (1.0 + abs(d.y)) * 0.5 + 0.5, borroso * 5.0).rgb;
}

// 1 al sol y 0 en la sombra que echan los personajes. Fuera de lo que abarca la sombra en vivo, siempre 1.
half SombraViva(float3 mundo)
{
    #ifdef MAPA_SOMBRAS
    float4 c = TransformWorldToShadowCoord(mundo);
    float2 borde = 0.5 - abs(c.xy - 0.5);
    if (min(borde.x, borde.y) <= 0.002 || c.z <= 0.0 || c.z >= 1.0)
        return 1;
    // Cuatro muestras cruzadas: el borde sale suave, no a escalones.
    float2 p = _MainLightShadowmapSize.xy * 0.9;
    half s = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + float2(p.x, p.y * 0.4), c.z))
        + SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + float2(-p.x * 0.4, p.y), c.z))
        + SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + float2(-p.x, -p.y * 0.4), c.z))
        + SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, float3(c.xy + float2(p.x * 0.4, -p.y), c.z));
    return lerp(1.0, s * 0.25, saturate(min(borde.x, borde.y) * 14.0));
    #else
    return 1;
    #endif
}

// Color de la bruma en cada dirección y, en la cuarta cifra, cuánto tapa. Se calcula por esquina, que es más barato.
half4 Bruma(float3 mundo)
{
    float3 hacia = mundo - _WorldSpaceCameraPos;
    float lejos = length(hacia);
    half alSol = saturate(dot(hacia / max(lejos, 0.001), _MapaSol.xyz));
    half tapa = 1.0 - exp(-max(lejos - 4.0, 0.0) * _MapaNiebla.w);
    return half4(lerp(_MapaNiebla.rgb, _MapaNieblaSol.rgb, alSol * alSol * alSol), tapa);
}

// La sombra que cae sobre un personaje. En los brazos de quien juega, no: su propio cuerpo, que no se ve, los taparía.
half SombraEnCuerpo(float3 mundo)
{
    #ifdef MAPA_SOMBRAS
    float3 d = mundo - _WorldSpaceCameraPos;
    return dot(d, d) < 1.7 ? 1.0 : SombraViva(mundo);
    #else
    return 1;
    #endif
}

float3 _LightDirection;

// Lo que un personaje tapa del sol. Se aparta un poco de su piel para no mancharse a sí mismo.
float4 LoQueTapa(float3 mundo, float3 normal)
{
    float4 c = TransformWorldToHClip(ApplyShadowBias(mundo, normal, _LightDirection));
    #if UNITY_REVERSED_Z
    c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
    #else
    c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
    #endif
    return c;
}

// Colores un poco más vivos, sobre todo los apagados. Con más parecería un dibujo.
half3 Avivar(half3 c)
{
    half alto = max(c.r, max(c.g, c.b));
    half bajo = min(c.r, min(c.g, c.b));
    half gris = dot(c, half3(0.3, 0.59, 0.11));
    return max(0.0, gris + (c - gris) * (1.05 + 0.27 * _MapaViveza - (0.12 + 0.14 * _MapaViveza) * (alto - bajo) / max(alto, 0.02)));
}

// Como una película: sombras con cuerpo y detalle en lo muy claro. Lo que pasa de blanco se guarda para el resplandor.
half3 Revelar(half3 c)
{
    c = Avivar(c);
    return saturate((c * (2.5 * c + 0.07)) / (c * (2.36 * c + 0.6) + 0.125)) + max(0.0, c - 1.7) * (0.3 * _MapaResplandor);
}

// Las texturas de cerca, con su grano: el teléfono elige por su cuenta una copia más borrosa de lo necesario.
#define GRANO -0.6
#endif
