using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Oni: demonio rojo con armadura de samurái, melena blanca y dos katanas a la espalda.</summary>
    public static partial class Operadores
    {
        static Operador Oni()
        {
            var laca = new Color(0.66f, 0.035f, 0.03f);
            var noche = new Color(0.03f, 0.028f, 0.032f);
            var fuego = new Color(1f, 0.72f, 0.1f);
            var marfil = new Color(0.95f, 0.88f, 0.72f);
            var canas = new Color(0.97f, 0.95f, 0.92f);
            var cuerno = Suave(16, new Vector3(0.05f, 0.07f, 0.055f), new Vector3(0.105f, 0.095f, 0.17f), new Vector3(0.2f, 0.19f, 0.13f), new Vector3(0.125f, 0.355f, 0.045f));
            var ceja = new[] { new Vector3(0.007f, 0.02f, 0.112f), new Vector3(0.034f, 0.037f, 0.108f), new Vector3(0.079f, 0.066f, 0.066f) };

            Vector3 EnOjo(Vector3 d) => Girar(d - new Vector3(0.039f, 0.008f, 0.098f), 0f, 26f, 21f);
            // La boca sube por las comisuras: se ríe.
            float Boca(Vector3 p, float extra) =>
                Bola(p - new Vector3(0f, -0.073f + 4.5f * p.x * p.x, 0.095f), new Vector3(0.056f, 0.021f, 0.06f) + Vector3.one * extra);

            float Mascara(Vector3 p)
            {
                var d = Doblar(p);
                var forma = Bola(p - new Vector3(0f, -0.005f, 0.01f), new Vector3(0.088f, 0.108f, 0.088f));
                forma = Unir(forma, Bola(p - new Vector3(0f, 0.05f, 0.042f), new Vector3(0.078f, 0.04f, 0.055f)), 0.03f);
                forma = Unir(forma, Bola(d - new Vector3(0.056f, -0.026f, 0.06f), new Vector3(0.032f, 0.026f, 0.034f)), 0.02f);
                forma = Unir(forma, Bola(p - new Vector3(0f, -0.108f, 0.058f), new Vector3(0.042f, 0.026f, 0.04f)), 0.03f);
                var nariz = Unir(Tubo(p, new Vector3(0f, 0.028f, 0.096f), new Vector3(0f, -0.022f, 0.124f), 0.012f, 0.0195f),
                    Bola(d - new Vector3(0.02f, -0.024f, 0.109f), new Vector3(0.015f, 0.012f, 0.017f)), 0.01f);
                forma = Unir(forma, nariz, 0.012f);
                forma = Unir(forma, Curva(d, ceja, 0.0155f, 0.0085f, out _), 0.009f);
                // Arrugas de rabia entre las cejas y a los lados de la boca
                forma = Unir(forma, Curva(d, new[] { new Vector3(0.024f, -0.02f, 0.112f), new Vector3(0.056f, -0.042f, 0.094f), new Vector3(0.072f, -0.078f, 0.066f) }, 0.0075f, 0.0055f, out _), 0.007f);
                forma += 0.0026f * Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat((p.y - 0.045f + d.x * 0.5f) * 62f, 1f) - 0.5f) * 5f) * Mathf.Clamp01((0.045f - d.x) * 60f) * (p.y > 0.045f ? 1f : 0f);
                forma = Quitar(forma, Bola(EnOjo(d), new Vector3(0.0255f, 0.0105f, 0.03f)), 0.004f);
                forma = Quitar(forma, Bola(d - new Vector3(0.0135f, -0.032f, 0.128f), new Vector3(0.0058f, 0.0045f, 0.012f)), 0.003f);
                forma = Quitar(forma, Boca(p, 0f), 0.005f);
                // Oreja en punta
                var oreja = Tubo(d, new Vector3(0.082f, 0.004f, 0.005f), new Vector3(0.128f, 0.05f, -0.012f), 0.019f, 0.002f);
                return Unir(forma, oreja, 0.012f) * 0.85f;
            }

            float Kabuto(Vector3 p, out float gajo, out float ala)
            {
                var q = p - new Vector3(0f, 0.045f, -0.018f);
                gajo = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(q.x, q.z) / (Mathf.PI * 2f) * 20f, 1f) - 0.5f) * 2f;
                var casco = Bola(q, new Vector3(0.112f, 0.103f, 0.122f)) - 0.0028f * Mathf.Clamp01(gajo * 6f - 4.6f) * Mathf.Clamp01((0.1f - q.y) * 40f);
                casco = Mathf.Max(casco, 0.012f - q.y - 0.12f * Mathf.Max(-q.z, 0f));
                // Visera corta sobre la frente
                ala = Mathf.Max(Mathf.Abs(q.y - 0.018f + 1.1f * Mathf.Max(q.z - 0.1f, 0f) + 0.9f * Mathf.Abs(q.x) * Mathf.Abs(q.x)) - 0.0042f,
                    Mathf.Max(new Vector2(q.x * 0.98f, q.z * 0.86f).magnitude - 0.126f, 0.03f - q.z));
                var boton = Mathf.Min(Bola(q - new Vector3(0f, 0.103f, 0f), new Vector3(0.02f, 0.013f, 0.02f)), Aro(q - new Vector3(0f, 0.1f, 0f), 0.021f, 0.0055f));
                return Mathf.Min(Mathf.Min(casco, ala), boton);
            }

            // Cubrenuca de láminas que se abren hacia abajo.
            float Cubrenuca(Vector3 p, out float enLamina)
            {
                var (mejor, sitio) = (float.MaxValue, 0f);
                var r = new Vector2(p.x, (p.z + 0.018f) * 0.94f).magnitude;
                for (var i = 0; i < 4; i++)
                {
                    var y = p.y - 0.036f + 0.036f * i;
                    var radio = 0.119f + 0.017f * i - y * 0.42f;
                    var d = Mathf.Max(Mathf.Abs(r - radio) - 0.0038f, Mathf.Max(Mathf.Abs(y) - 0.0225f, p.z - 0.03f + i * 0.007f));
                    if (d < mejor)
                        (mejor, sitio) = (d, y / 0.0225f);
                }
                enLamina = sitio;
                return mejor * 0.8f;
            }

            Pintura Lamina(float ancho, float alto, float cordones)
            {
                // Cordones cosidos sobre la laca, y el filo de oro.
                if (alto < -0.62f)
                    return Metal(Oro, 0.75f);
                var cordon = Mathf.Abs(Mathf.Repeat(ancho * cordones, 1f) - 0.5f);
                return cordon < 0.17f && alto > -0.3f ? Pano(noche) : new Pintura(laca, 0.78f);
            }

            return new Operador
            {
                clave = "oni",
                tela = new Color(0.1f, 0.09f, 0.095f), manchaClara = new Color(0.34f, 0.06f, 0.05f), manchaOscura = new Color(0.035f, 0.03f, 0.035f),
                chaleco = new Color(0.1f, 0.07f, 0.07f), correaje = new Color(0.07f, 0.05f, 0.05f), guantes = new Color(0.05f, 0.04f, 0.04f),
                borde = new Color(1f, 0.32f, 0.12f), giro = -24f, inclinacion = 7f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Demonio", paso = 0.0016f, desde = new Vector3(-0.14f, -0.145f, -0.09f), hasta = new Vector3(0.14f, 0.11f, 0.16f), forma = Mascara,
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                if (Boca(p, 0.0012f) < 0f)
                                    return new Pintura(new Color(0.16f, 0.012f, 0.015f), 0.7f);
                                if (Bola(EnOjo(d), new Vector3(0.031f, 0.0155f, 0.04f)) < 0f)
                                    return new Pintura(noche, 0.5f);
                                if (Curva(d, ceja, 0.0155f, 0.0085f, out _) < 0.0012f)
                                    return Metal(Oro * (0.75f + 0.5f * Mechones(p, 1f)), 0.7f);
                                // Más oscuro en los pliegues, como la laca vieja.
                                return new Pintura(laca * (0.8f + 0.5f * Ruido(p * 32f)), 0.8f, 0f, Grano.Hueso);
                            }
                        },
                        new Pieza
                        {
                            nombre = "Dientes", paso = 0.0013f, desde = new Vector3(-0.08f, -0.12f, 0.03f), hasta = new Vector3(0.08f, -0.01f, 0.15f),
                            forma = p =>
                            {
                                var d = Doblar(p);
                                var y = p.y + 0.073f - 4.5f * p.x * p.x;
                                var n = Mathf.Clamp(Mathf.Round((d.x - 0.0055f) / 0.0108f), 0f, 3f);
                                var x = d.x - 0.0055f - n * 0.0108f;
                                var z = p.z - 0.1f + d.x * d.x * 7f;
                                var fila = Mathf.Min(Caja(new Vector3(x, y - 0.0125f, z), new Vector3(0.0049f, 0.0088f, 0.006f), 0.0025f),
                                    Caja(new Vector3(x, y + 0.0125f, z + 0.002f), new Vector3(0.0049f, 0.0078f, 0.006f), 0.0025f));
                                var arriba = Curva(d, new[] { new Vector3(0.027f, -0.05f, 0.11f), new Vector3(0.029f, -0.074f, 0.119f), new Vector3(0.027f, -0.098f, 0.112f) }, 0.0085f, 0.0014f, out _);
                                var abajo = Curva(d, new[] { new Vector3(0.043f, -0.082f, 0.092f), new Vector3(0.051f, -0.05f, 0.108f), new Vector3(0.05f, -0.012f, 0.102f) }, 0.0105f, 0.0014f, out _);
                                return Mathf.Min(fila, Mathf.Min(arriba, abajo)) * 0.9f;
                            },
                            pintura = _ => new Pintura(marfil, 0.65f, 0f, Grano.Hueso)
                        },
                        Ojos(new Vector3(0.037f, 0.008f, 0.09f), new Vector3(0.0205f, 0.0075f, 0.0125f), 21f, fuego),
                        new Pieza
                        {
                            nombre = "Cuernos", paso = 0.0019f, desde = new Vector3(-0.21f, 0.03f, 0f), hasta = new Vector3(0.21f, 0.37f, 0.18f),
                            forma = p =>
                            {
                                var h = Curva(Doblar(p), cuerno, 0.03f, 0.002f, out var u);
                                return (h + Mathf.Sin(u * 95f) * 0.0013f * Mathf.Clamp01(1f - u * 1.4f) - (u < 0.13f ? 0.0045f : 0f)) * 0.8f;
                            },
                            pintura = p =>
                            {
                                Curva(Doblar(p), cuerno, 0.03f, 0.002f, out var u);
                                if (u < 0.13f)
                                    return Metal(Oro, 0.8f);
                                // Grietas de lava que suben hacia la punta
                                var grieta = Mathf.Abs(Ruido(new Vector3(p.x * 46f, p.y * 34f, p.z * 46f)) - 0.5f) + 0.05f * Mathf.Abs(Ruido(p * 130f) - 0.5f);
                                if (u > 0.3f && grieta < 0.012f + 0.05f * u * u)
                                    return new Pintura(Color.Lerp(new Color(1f, 0.25f, 0.03f), fuego, u), 0.4f, 0f, Grano.Liso, 0.95f);
                                return new Pintura(Color.Lerp(new Color(0.12f, 0.085f, 0.08f), new Color(0.03f, 0.025f, 0.03f), u), 0.62f, 0f, Grano.Hueso);
                            }
                        },
                        new Pieza
                        {
                            nombre = "Kabuto", paso = 0.0018f, desde = new Vector3(-0.15f, 0.02f, -0.16f), hasta = new Vector3(0.15f, 0.18f, 0.15f),
                            forma = p => Kabuto(p, out _, out _) * 0.85f,
                            pintura = p =>
                            {
                                var d = Kabuto(p, out var gajo, out var ala);
                                var q = p - new Vector3(0f, 0.045f, -0.018f);
                                var filo = ala < d + 0.001f ? new Vector2(q.x * 0.98f, q.z * 0.86f).magnitude > 0.119f : gajo > 0.8f || q.y > 0.092f || q.y < 0.02f && q.z < 0.03f;
                                return filo ? Metal(Oro, 0.78f) : new Pintura(noche, 0.8f, 0.2f, Grano.Metal);
                            }
                        },
                        new Pieza
                        {
                            nombre = "Cubrenuca", paso = 0.0019f, desde = new Vector3(-0.2f, -0.12f, -0.21f), hasta = new Vector3(0.2f, 0.065f, 0.045f),
                            forma = p => Cubrenuca(p, out _),
                            pintura = p =>
                            {
                                Cubrenuca(p, out var alto);
                                return Lamina(Mathf.Atan2(p.x, p.z + 0.018f), alto, 9.5f);
                            }
                        }
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, noche),
                        CuelloDePelo(c.cuello + new Vector3(0f, -0.022f, -0.025f), 0.145f, 0.058f, canas, new Color(0.5f, 0.47f, 0.46f), 0.15f),
                        // La melena cae por la espalda y se quema por las puntas.
                        Capa(c.cuello, 0.2f, 0.3f, 0.74f, p => Pelo(Color.Lerp(canas, laca, Mathf.SmoothStep(0f, 1f, (c.cuello.y - 0.45f - p.y) * 4f + Mechones(p, 1.2f)))), 0.011f),
                        Katana(c, 1f, laca, noche),
                        Katana(c, -1f, laca, noche),
                        Radio(c, fuego),
                        Faldon(c, 0.1f, 0.112f, 0.36f, 0f, (x, y) =>
                        {
                            var fila = Mathf.Repeat(y * 5f, 1f);
                            return Mathf.Abs(x) > 0.93f ? Metal(Oro, 0.75f) : Lamina(x, 1f - fila * 2f, 4.5f);
                        })
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 0.98f, 2, new Pintura(laca, 0.78f), Metal(Oro, 0.78f)), Sode(true, Lamina) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 0.98f, 2, new Pintura(laca, 0.78f), Metal(Oro, 0.78f)), Sode(false, Lamina) })
                }.Concat(Corazas(c, new Pintura(laca, 0.78f), Metal(Oro, 0.8f), p => Mathf.Repeat(p.y * 24f, 1f) < 0.2f, new Pintura(noche, 0.7f)))
                    .Append(Cinturon(c, new Color(0.12f, 0.07f, 0.06f), Metal(Oro, 0.8f), p => Mathf.Min(Disco(p, 0.046f),
                        Curva(Doblar(p), new[] { new Vector3(0.012f, 0.03f, 0.008f), new Vector3(0.036f, 0.05f, 0.012f), new Vector3(0.028f, 0.08f, 0.012f) }, 0.0085f, 0.0015f, out _)), new Pintura(fuego, 0.5f, 0f, Grano.Liso, 1f)))
            };
        }

        /// <summary>Escudo de láminas que cuelga por fuera de cada brazo.</summary>
        static Pieza Sode(bool derecha, System.Func<float, float, float, Pintura> lamina)
        {
            const float medio = 0.092f;
            const float paso = 0.041f;
            float Escudo(Vector3 p, out float ancho, out float alto, out bool tapa)
            {
                var q = Girar(new Vector3(derecha ? p.x : -p.x, p.y, p.z) - new Vector3(0.022f, 0.028f, 0.02f), 0f, 48f, 0f);
                var fondo = 0.102f - q.x * q.x * 3.2f;
                var mejor = float.MaxValue;
                (ancho, alto, tapa) = (q.x / medio, 0f, false);
                for (var i = 0; i < 6; i++)
                {
                    var y = q.y + paso * i;
                    // Cada una asoma por debajo de la anterior.
                    var d = Mathf.Max(Mathf.Abs(q.z - fondo - 0.0085f * i + y * 0.16f) - 0.0036f, Mathf.Max(Mathf.Abs(y) - paso * 0.56f, Mathf.Abs(q.x) - medio - 0.002f * i));
                    if (d < mejor)
                        (mejor, alto) = (d, y / (paso * 0.56f));
                }
                var barra = Caja(q - new Vector3(0f, 0.028f, fondo - 0.004f), new Vector3(medio + 0.004f, 0.0085f, 0.0085f), 0.004f);
                tapa = barra < mejor;
                return Mathf.Min(mejor, barra) * 0.8f;
            }
            return new Pieza
            {
                nombre = "Sode", paso = 0.0021f, desde = new Vector3(-0.23f, -0.24f, -0.14f), hasta = new Vector3(0.23f, 0.08f, 0.2f),
                forma = p => Escudo(p, out _, out _, out _),
                pintura = p =>
                {
                    Escudo(p, out var ancho, out var alto, out var tapa);
                    return tapa || Mathf.Abs(ancho) > 0.95f ? Metal(Oro, 0.75f) : lamina(ancho, alto, 5.5f);
                }
            };
        }

        /// <summary>Katana envainada en diagonal a la espalda. El lado dice por qué hombro asoma la empuñadura.</summary>
        static Pieza Katana(Cuerpo c, float lado, Color cinta, Color vaina)
        {
            var guarda = c.pecho + new Vector3(lado * 0.2f, 0.23f, -0.2f - 0.02f * lado);
            var giro = Quaternion.Euler(8f, 0f, -lado * 38f);
            // Baja por -y hacia la vaina y sube por +y hacia la empuñadura, con la curva propia de la hoja.
            Vector3 Dentro(Vector3 p)
            {
                var q = Quaternion.Inverse(giro) * (p - guarda);
                q.x += lado * 0.16f * q.y * q.y;
                return q;
            }
            float Funda(Vector3 q) => Mathf.Max(new Vector2(q.x * 0.72f, q.z).magnitude - 0.0145f, Mathf.Max(q.y, -0.74f - q.y));
            float Puno(Vector3 q) => Mathf.Max(new Vector2(q.x * 0.8f, q.z).magnitude - 0.0135f - 0.0015f * Mathf.Abs(Mathf.Sin(q.y * 150f)), Mathf.Max(-q.y, q.y - 0.245f));
            float Hierro(Vector3 q)
            {
                var disco = Mathf.Max(new Vector2(q.x, q.z).magnitude - 0.037f, Mathf.Abs(q.y) - 0.0042f);
                var pomo = Caja(q - new Vector3(0f, 0.249f, 0f), new Vector3(0.0195f, 0.01f, 0.0155f), 0.005f);
                var boca = Caja(q + new Vector3(0f, 0.022f, 0f), new Vector3(0.0225f, 0.012f, 0.0165f), 0.005f);
                return Mathf.Min(disco, Mathf.Min(pomo, boca));
            }
            return new Pieza
            {
                nombre = "Katana", paso = 0.002f, desde = guarda + new Vector3(-0.62f, -0.68f, -0.12f), hasta = guarda + new Vector3(0.62f, 0.26f, 0.14f),
                forma = p =>
                {
                    var q = Dentro(p);
                    return Mathf.Min(Mathf.Min(Funda(q), Puno(q)), Hierro(q)) * 0.75f;
                },
                pintura = p =>
                {
                    var q = Dentro(p);
                    var (funda, puno, hierro) = (Funda(q), Puno(q), Hierro(q));
                    if (hierro < funda && hierro < puno)
                        return Metal(Oro, 0.8f);
                    if (funda < puno)
                        return new Pintura(Mathf.Abs(q.y + 0.1f) < 0.02f ? cinta : vaina, 0.85f);
                    // Rombos de la cinta cruzada
                    var u = Mathf.Repeat(q.y * 24f, 1f) - 0.5f;
                    return Mathf.Abs(u) + Mathf.Abs(q.x) * 30f < 0.42f ? new Pintura(new Color(0.9f, 0.86f, 0.78f), 0.4f) : Pano(cinta);
                }
            };
        }
    }
}
