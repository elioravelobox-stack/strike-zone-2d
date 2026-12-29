#ifndef RELIEVE_INCLUIDO
#define RELIEVE_INCLUIDO

struct Entrada
{
    float4 posicion : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    float4 acabado : TEXCOORD0;
    // Alrededor de qué punto gira, y a cuántas vueltas por minuto.
    float4 giro : TEXCOORD1;
    float4 eje : TEXCOORD2;
};

float3 Girado(float3 p, float4 giro, float3 eje, bool punto)
{
    float seno, coseno;
    // Por encima de mil no da vueltas: va y viene. Los miles son las veces por segundo, de a veinteavos, y el resto los grados.
    float angulo = fmod(_Time.y * giro.w / 60.0, 1.0) * 6.2831853;
    if (giro.w >= 1000.0)
        angulo = sin(_Time.y * floor(giro.w / 1000.0) * 0.31415927) * radians(fmod(giro.w, 1000.0));
    sincos(angulo, seno, coseno);
    eje /= max(length(eje), 1e-3);
    float3 d = punto ? p - giro.xyz : p;
    d = d * coseno + cross(eje, d) * seno + eje * (dot(eje, d) * (1.0 - coseno));
    return punto ? d + giro.xyz : d;
}
#endif
