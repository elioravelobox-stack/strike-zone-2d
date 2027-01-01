#ifndef EPICO_INCLUIDO
#define EPICO_INCLUIDO
// El material de los camuflajes épicos: placas de metal negro que se abren, y humo con luz por dentro. Lo usan el arma
// (ArmaEpica.shader) y las piezas que le salen (RelieveEpico.shader), para que parezcan del mismo bloque.

// Placas: su relieve en las dos primeras, lo lejos que queda la grieta en la tercera y lo clara que es cada una en la cuarta.
TEXTURE2D(_Placas); SAMPLER(sampler_Placas);
// Humo: cuánto hay, lo que se enciende al disparar (ojos, filamentos, chispas) y dónde se ha caído el metal.
TEXTURE2D(_Humo); SAMPLER(sampler_Humo);
CBUFFER_START(UnityPerMaterial)
float _Metros, _MetrosHumo, _Hundido, _Corre;
half _Grieta, _Hueco, _Relieve, _Brasa, _Metal, _Chispa, _Latido;
half4 _Oscuro, _Honda, _Viva, _Ojos, _Filo;
CBUFFER_END
// La energía de los últimos disparos, de 0 a 1, y los segundos que hace del último. La pone ModeloArma.
float4 _Pulso;

// Lo que empuja la luz de un disparo, que va de la empuñadura a la boca.
half Onda(float z)
{
    float lejos = (z + 0.25 - _Pulso.y * 3.2) * 9.0;
    return (half)(exp(-lejos * lejos) * saturate(1.0 - _Pulso.y * 2.0) * step(1e-3, _Pulso.x));
}

half3 Alumbrar(half3 color, half metal, half brillo, half3 n, half3 v)
{
    Light sol = GetMainLight();
    half3 luz = sol.color * saturate(dot(n, sol.direction)) + SampleSH(n);
    half3 r = reflect(-v, n);
    half franja = smoothstep(0.15, 0.3, r.y) * (1.0 - smoothstep(0.55, 0.8, r.y));
    half3 espejo = SampleSH(r) * (lerp(0.25, 1.5, smoothstep(-0.3, 0.7, r.y)) + franja * 1.1);
    half destello = pow(saturate(dot(r, sol.direction)), exp2(2.5 + brillo * 6.0)) * (0.2 + brillo * brillo * 2.6);
    half roce = pow(1.0 - saturate(dot(n, v)), 4.0);
    half3 total = color * luz * (1.0 - 0.7 * metal);
    total += color * (espejo + sol.color * 0.25) * (metal * brillo * 1.5);
    total += espejo * (brillo * (0.018 + 0.3 * roce));
    total += lerp(half3(0.05, 0.05, 0.05), color + 0.02, metal) * sol.color * destello;
    return total + _Filo.rgb * roce;
}

struct Epica
{
    half3 empuja; // cuánto tuerce el relieve la superficie, en los ejes del arma
    half abierta; // de 0, metal entero, a 1, se ve lo de dentro
    half canto;   // el borde vivo de cada placa
    half tono;
    half3 luz;
};

// p, n y v, en los ejes del arma: Z a lo largo del cañón e Y hacia arriba. Con otra placa, a la misma altura se ve otro dibujo.
Epica Abrir(float3 p, half3 n, float3 v, half cuanto, float placa)
{
    Epica e;
    half3 peso = abs(n);
    peso = peso * peso * peso * peso;
    peso /= peso.x + peso.y + peso.z;
    float3 q = p * (1.0 + placa) / _Metros + placa * 1.7;
    half4 a = SAMPLE_TEXTURE2D(_Placas, sampler_Placas, q.zy);
    half4 b = SAMPLE_TEXTURE2D(_Placas, sampler_Placas, q.zx + 0.37);
    half4 c = SAMPLE_TEXTURE2D(_Placas, sampler_Placas, q.xy + 0.71);
    half4 junta = a * peso.x + b * peso.y + c * peso.z;
    half2 ra = a.rg * 2.0 - 1.0, rb = b.rg * 2.0 - 1.0, rc = c.rg * 2.0 - 1.0;
    e.empuja = (half3(0, ra.y, ra.x) * peso.x + half3(rb.y, 0, rb.x) * peso.y + half3(rc.x, rc.y, 0) * peso.z) * (_Relieve * cuanto);
    e.tono = junta.a;

    half onda = Onda(p.z);
    half energia = (half)_Pulso.x;
    // El humo es difuso: con una sola proyección inclinada basta.
    float2 u = float2(p.z, p.y + p.x * 0.55) / _MetrosHumo;
    half cae = SAMPLE_TEXTURE2D(_Humo, sampler_Humo, u * 0.83 + 0.19).b;
    // Respira en calma; al disparar las grietas se ensanchan y se abren otras más finas.
    half respira = 0.5 + 0.5 * sin(_Time.y * 1.3 + p.z * 9.0);
    // Unas grietas son un hilo y otras un tajo.
    half vario = 0.5 + 0.5 * sin(p.z * 31.0 + p.y * 47.0 + p.x * 53.0);
    vario *= vario;
    half ancho = _Grieta * vario * (0.85 + 0.25 * respira + 1.4 * energia + 1.2 * onda) + cae * _Hueco * (1.0 + 0.35 * energia);
    e.abierta = smoothstep(ancho, ancho - 0.07, junta.b) * cuanto;
    e.canto = smoothstep(ancho + 0.1, ancho + 0.01, junta.b) * (1.0 - e.abierta) * cuanto;
    half fondo = smoothstep(0.075, 0.0, junta.b) * (1.0 - cae) * cuanto;

    float2 hunde = float2(v.z, v.y + v.x * 0.55) * (_Hundido / _MetrosHumo) / max(0.35, abs(dot(v, n)));
    float corre = _Time.y * _Corre;
    half2 cerca = SAMPLE_TEXTURE2D(_Humo, sampler_Humo, u - hunde + float2(corre, 0.0)).rg;
    half lejos = SAMPLE_TEXTURE2D(_Humo, sampler_Humo, (u - hunde * 2.6) * 1.37 + float2(corre * 2.3, corre * 0.6 + 0.4)).r;
    half denso = saturate(cerca.x * 0.85 + lejos * lejos * 0.35);
    half fuerza = 0.75 + 0.25 * respira + 1.3 * energia + 2.2 * onda;
    // Dos golpes seguidos y una pausa, como un corazón. Con los disparos se acelera.
    half pulso = (half)frac(_Time.y * 0.9 + _Pulso.x * 1.7 - p.z * 0.35);
    half golpe = exp2(-pulso * 14.0) + 0.7 * exp2(-abs(pulso - 0.24) * 26.0);
    fuerza *= 1.0 + _Latido * (1.5 * golpe - 0.45);
    // Un chispazo salta de un trozo del arma a otro.
    half salto = (half)frac(sin(floor(_Time.y * 13.0) * 12.9898 + floor(p.z * 11.0 + 0.5 * sin(_Time.y)) * 78.233) * 437.585);
    half chispa = _Chispa * (step(0.74, salto) * 0.9 + step(0.5, salto) * 0.9 * energia);
    half3 dentro = lerp(_Honda.rgb, _Viva.rgb, denso * denso) * (denso * denso * 1.6 + 0.06) * fuerza;
    dentro += _Ojos.rgb * (cerca.y * (0.06 + chispa + 2.4 * saturate(energia + onda)));
    // Con cada disparo lo de dentro se trasparenta bajo el metal entero.
    half bajo = (_Brasa * 0.25 + 0.5 * energia * energia + 0.9 * onda) * (1.0 - e.abierta) * cuanto;
    e.luz = dentro * e.abierta + (_Viva.rgb * (denso * denso * 0.5) + _Ojos.rgb * cerca.y) * bajo + _Ojos.rgb * (cerca.y * chispa * 0.8 * (1.0 - e.abierta) * cuanto);
    // El fondo de cada grieta, al rojo; el canto solo coge un reflejo.
    e.luz += _Viva.rgb * (fondo * fondo * (0.15 + 0.85 * vario) * (_Brasa * 3.2 * (1.0 + _Latido * (1.8 * golpe - 0.5)) + 0.9 * energia + 1.6 * onda) + e.canto * e.canto * (_Brasa * 0.22 + 0.16 * energia + 0.5 * onda));
    return e;
}
#endif
