using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Gorgona: máscara de jade con colmillos, melena de serpientes vivas y armadura de escamas de bronce.</summary>
    public static partial class Operadores
    {
        static Operador Gorgona()
        {
            var jade = new Color(0.16f, 0.5f, 0.27f);
            var bronce = new Color(0.72f, 0.43f, 0.17f);
            var vientre = new Color(0.86f, 0.8f, 0.45f);
            var noche = new Color(0.02f, 0.05f, 0.035f);
            var veneno = new Color(0.78f, 1f, 0.12f);

            Vector3 EnOjo(Vector3 d) => Girar(d - new Vector3(0.036f, 0.012f, 0.085f), 0f, 24f, 19f);
            var ceja = new[] { new Vector3(0.008f, 0.026f, 0.1f), new Vector3(0.036f, 0.041f, 0.094f), new Vector3(0.076f, 0.057f, 0.055f) };
            float Labios(Vector3 p) => Bola(p - new Vector3(0f, -0.064f - 1.6f * p.x * p.x, 0.092f), new Vector3(0.031f, 0.0125f, 0.016f));
            float Cara(Vector3 p)
            {
                var d = Doblar(p);
                var forma = Bola(p - new Vector3(0f, 0.012f, 0.004f), new Vector3(0.083f, 0.108f, 0.09f));
                // Barbilla fina y pómulos altos
                forma = Unir(forma, Bola(p - new Vector3(0f, -0.078f, 0.042f), new Vector3(0.043f, 0.042f, 0.048f)), 0.045f);
                forma = Unir(forma, Bola(d - new Vector3(0.053f, -0.014f, 0.055f), new Vector3(0.024f, 0.017f, 0.028f)), 0.026f);
                forma = Unir(forma, Tubo(p, new Vector3(0f, 0.03f, 0.09f), new Vector3(0f, -0.025f, 0.112f), 0.0085f, 0.0125f), 0.014f);
                forma = Unir(forma, Bola(d - new Vector3(0.0105f, -0.028f, 0.102f), new Vector3(0.0085f, 0.007f, 0.011f)), 0.007f);
                forma = Unir(forma, Curva(d, ceja, 0.0105f, 0.004f, out _), 0.009f);
                forma = Unir(forma, Labios(p), 0.006f);
                forma = Quitar(forma, Bola(EnOjo(d), new Vector3(0.0255f, 0.0098f, 0.026f)), 0.0035f);
                forma = Quitar(forma, Bola(p - new Vector3(0f, -0.064f - 2.2f * p.x * p.x, 0.108f), new Vector3(0.034f, 0.0032f, 0.02f)), 0.002f);
                return forma * 0.85f;
            }
            var colmillo = new[] { new Vector3(0.017f, -0.062f, 0.103f), new Vector3(0.018f, -0.078f, 0.108f), new Vector3(0.016f, -0.092f, 0.103f) };

            // Escamas en rombo: cuánto falta para el borde de la que toca.
            float Escama(float a, float b) => 0.5f - Mathf.Max(Mathf.Abs(Mathf.Repeat(a + b, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat(a - b, 1f) - 0.5f));

            // La melena: unas suben, otras caen por los lados, y todas acaban mirando al frente.
            var melena = new List<Vector3[]>();
            foreach (var (angulo, largo, onda, fase, alto, fondo) in new[]
            {
                (-8f, 0.215f, 0.03f, 0.4f, 0.1f, 0.03f), (17f, 0.245f, 0.034f, 3.4f, 0.1f, 0f), (-33f, 0.235f, 0.036f, 2.1f, 0.095f, 0.02f), (41f, 0.215f, 0.032f, 0.2f, 0.092f, 0.03f),
                (-57f, 0.25f, 0.038f, 4.6f, 0.078f, 0f), (64f, 0.24f, 0.036f, 1.7f, 0.075f, -0.005f), (-82f, 0.225f, 0.034f, 0.9f, 0.05f, 0.015f), (88f, 0.235f, 0.036f, 5.2f, 0.048f, 0.01f),
                (-108f, 0.24f, 0.034f, 3f, 0.012f, 0f), (113f, 0.225f, 0.034f, 0.6f, 0.01f, 0.005f), (-133f, 0.25f, 0.03f, 1.4f, -0.03f, 0.01f), (137f, 0.255f, 0.03f, 4.1f, -0.03f, 0.01f),
                (3f, 0.3f, 0.038f, 5.4f, 0.09f, -0.06f), (-46f, 0.31f, 0.042f, 0f, 0.07f, -0.07f), (52f, 0.305f, 0.042f, 2.8f, 0.07f, -0.07f)
            })
            {
                var g = angulo * Mathf.Deg2Rad;
                melena.Add(Culebra(new Vector3(Mathf.Sin(g) * 0.07f, alto * 0.75f + Mathf.Cos(g) * 0.025f, fondo - 0.015f), angulo, largo, onda, fase, 20));
            }

            return new Operador
            {
                clave = "gorgona",
                tela = new Color(0.13f, 0.26f, 0.17f), manchaClara = new Color(0.3f, 0.45f, 0.2f), manchaOscura = new Color(0.04f, 0.1f, 0.07f),
                chaleco = new Color(0.2f, 0.15f, 0.08f), correaje = new Color(0.16f, 0.1f, 0.05f), guantes = new Color(0.07f, 0.12f, 0.08f),
                borde = new Color(0.65f, 1f, 0.2f), giro = 12f, inclinacion = 3f,
                vestir = c =>
                {
                    // Otra, mucho más grande, le rodea los hombros y asoma por delante.
                    var piton = Suave(34, c.pecho + new Vector3(-0.17f, -0.05f, -0.22f), c.cuello + new Vector3(-0.3f, 0.08f, -0.16f), c.cuello + new Vector3(-0.24f, 0.05f, 0.1f),
                        c.cuello + new Vector3(-0.02f, -0.17f, 0.24f), c.cuello + new Vector3(0.24f, -0.04f, 0.18f), c.cuello + new Vector3(0.33f, 0.09f, -0.02f), c.cuello + new Vector3(0.31f, 0.05f, 0.17f));
                    return new[]
                    {
                        (new Marco(c.cabeza, c.mirada), new[]
                        {
                            new Pieza
                            {
                                nombre = "Mascara", paso = 0.0015f, desde = new Vector3(-0.11f, -0.14f, -0.1f), hasta = new Vector3(0.11f, 0.135f, 0.14f), forma = Cara,
                                pintura = p =>
                                {
                                    var d = Doblar(p);
                                    if (Bola(EnOjo(d), new Vector3(0.0305f, 0.0135f, 0.035f)) < 0f)
                                        return new Pintura(noche, 0.5f);
                                    if (p.z > 0.05f && Labios(p) < 0.0012f)
                                        return new Pintura(new Color(0.03f, 0.11f, 0.07f), 0.88f);
                                    // Líneas de oro que bajan de los ojos y siguen las cejas
                                    var lagrima = Mathf.Abs(d.x - 0.037f - 0.12f * Mathf.Max(-0.004f - p.y, 0f)) < 0.0022f && p.y < 0f && p.y > -0.062f && p.z > 0.04f;
                                    if (lagrima || Curva(d, ceja, 0.0105f, 0.004f, out _) < 0.0009f)
                                        return Metal(Oro, 0.82f);
                                    // Escamas en la frente, las sienes y el cuello; el centro de la cara queda liso.
                                    var lejos = Mathf.Clamp01((new Vector2(p.x * 1.15f, (p.y + 0.012f) * 0.9f).magnitude - 0.054f) * 34f);
                                    var borde = Escama(Mathf.Atan2(p.x, p.z) * 5.2f, p.y * 62f);
                                    var piel = jade * (0.85f + 0.35f * Ruido(p * 26f));
                                    return new Pintura(Color.Lerp(piel, borde < 0.09f ? noche : Color.Lerp(piel, bronce, 0.25f + 0.4f * borde), lejos), 0.82f - 0.2f * lejos, 0.1f * lejos);
                                }
                            },
                            new Pieza
                            {
                                nombre = "Colmillos", paso = 0.001f, desde = new Vector3(-0.03f, -0.1f, 0.085f), hasta = new Vector3(0.03f, -0.05f, 0.125f),
                                forma = p => Curva(Doblar(p), colmillo, 0.0052f, 0.0008f, out _) * 0.9f, pintura = _ => new Pintura(new Color(0.97f, 0.94f, 0.82f), 0.75f, 0f, Grano.Hueso)
                            },
                            new Pieza
                            {
                                nombre = "Ojos", paso = 0.001f, desde = new Vector3(-0.08f, -0.02f, 0.05f), hasta = new Vector3(0.08f, 0.045f, 0.11f),
                                forma = p => Bola(EnOjo(Doblar(p)) + new Vector3(0f, 0f, 0.009f), new Vector3(0.022f, 0.0085f, 0.0125f)),
                                pintura = p =>
                                {
                                    // Pupila de serpiente
                                    var q = EnOjo(Doblar(p));
                                    return Mathf.Abs(q.x) < 0.0026f * Mathf.Sqrt(Mathf.Clamp01(1f - q.y * q.y / 0.00007f)) ? new Pintura(noche, 0.9f) : new Pintura(veneno, 0.5f, 0f, Grano.Liso, 1f);
                                }
                            },
                            Diadema(bronce, veneno),
                            Serpientes("Melena", melena, 0.0165f, 0.0165f, 0.0014f, jade, new Color(0.05f, 0.2f, 0.12f), vientre, veneno)
                        }),
                        (new Marco(Vector3.zero, Quaternion.identity), new[]
                        {
                            Cuello(c, noche),
                            Serpientes("Piton", new List<Vector3[]> { piton }, 0.043f, 0.036f, 0.0022f, new Color(0.2f, 0.42f, 0.2f), new Color(0.06f, 0.1f, 0.05f), vientre, veneno),
                            Capa(c.cuello, 0.19f, 0.27f, 0.92f, p =>
                            {
                                var borde = Escama(p.x * 15f, p.y * 11f);
                                return borde < 0.07f ? Metal(bronce, 0.6f) : new Pintura(Color.Lerp(noche * 2f, jade * 0.8f, Mathf.Clamp01(borde * 2f)), 0.55f);
                            }),
                            Radio(c, veneno),
                            Faldon(c, 0.094f, 0.084f, 0.42f, 0.06f, (x, y) =>
                            {
                                if (Mathf.Abs(x) > 0.89f)
                                    return Metal(bronce, 0.76f);
                                var fila = Mathf.Floor(y * 12f);
                                var u = new Vector2(Mathf.Repeat(x * 2.4f + fila % 2 * 0.5f, 1f) - 0.5f, Mathf.Repeat(y * 12f, 1f));
                                var escama = Mathf.Sqrt(u.x * u.x * 3.4f + u.y * u.y);
                                return escama > 0.92f ? Metal(Oro * 0.8f, 0.75f) : new Pintura(Color.Lerp(jade, bronce, y * 0.9f) * (1.3f - escama * 0.75f), 0.78f, 0.5f);
                            })
                        }),
                        (EnHombro(c, true), new[] { Hombrera(true, 1.08f, 3, Metal(bronce, 0.72f), Metal(Oro, 0.8f), Colmillar) }),
                        (EnHombro(c, false), new[] { Hombrera(false, 1.08f, 3, Metal(bronce, 0.72f), Metal(Oro, 0.8f), Colmillar) })
                    }.Concat(Corazas(c, Metal(bronce, 0.72f), Metal(Oro, 0.8f), p => Escama(Mathf.Atan2(p.x, p.z) * 1.9f, p.y * 17f) < 0.1f, new Pintura(new Color(0.03f, 0.12f, 0.07f), 0.6f)))
                        .Append(Cinturon(c, new Color(0.18f, 0.11f, 0.06f), Metal(Oro, 0.8f), p =>
                        {
                            // Serpiente que se muerde la cola
                            var aro = Aro(new Vector3(p.x, p.z - 0.006f, p.y), 0.037f, 0.0068f + 0.0016f * Mathf.Sin(Mathf.Atan2(p.y, p.x) * 22f));
                            var cabeza = Unir(Bola(p - new Vector3(0f, 0.041f, 0.011f), new Vector3(0.017f, 0.0125f, 0.0105f)), Bola(p - new Vector3(0.015f, 0.036f, 0.011f), new Vector3(0.012f, 0.0085f, 0.008f)), 0.006f);
                            return Mathf.Min(Mathf.Min(aro, cabeza), Bola(p - new Vector3(0f, 0f, 0.002f), new Vector3(0.031f, 0.031f, 0.011f)));
                        }, new Pintura(veneno, 0.6f, 0f, Grano.Liso, 0.9f)));
                }
            };
        }

        static float Colmillar(Vector3 p)
        {
            var d = float.MaxValue;
            foreach (var (x, y, z) in new[] { (0.058f, 0.052f, 0.045f), (0.066f, 0.056f, 0f), (0.058f, 0.052f, -0.045f) })
                d = Mathf.Min(d, Curva(p, new[] { new Vector3(x, y, z), new Vector3(x + 0.032f, y + 0.022f, z * 1.15f), new Vector3(x + 0.044f, y + 0.06f, z * 1.2f) }, 0.0135f, 0.0012f, out _));
            return d;
        }

        /// <summary>Corona baja con una gema en la frente y placas que bajan por las sienes.</summary>
        static Pieza Diadema(Color bronce, Color luz)
        {
            float Forma(Vector3 p, out float gema)
            {
                var d = Doblar(p);
                var casco = Bola(p - new Vector3(0f, 0.012f, 0.002f), new Vector3(0.09f, 0.115f, 0.097f));
                // La banda sube en punta por el centro.
                var alto = p.y - 0.077f - 0.035f * Mathf.Exp(-d.x * d.x * 900f);
                var banda = Mathf.Max(Mathf.Abs(casco) - 0.0045f, Mathf.Max(alto - 0.012f, 0.052f - p.y - 0.25f * d.x));
                var sien = Mathf.Max(Mathf.Abs(casco - 0.001f) - 0.0045f, Mathf.Max(Mathf.Abs(d.x * 0.6f - 0.049f - p.y * 0.12f) - 0.0095f, Mathf.Max(p.y - 0.075f, -0.05f - p.y + 0.6f * Mathf.Max(0.02f - p.z, 0f))));
                sien = p.z > -0.02f ? sien : 1f;
                gema = Bola(p - new Vector3(0f, 0.082f, 0.078f), new Vector3(0.0125f, 0.019f, 0.011f));
                return Mathf.Min(gema, Unir(banda, sien, 0.004f)) * 0.85f;
            }
            return new Pieza
            {
                nombre = "Diadema", paso = 0.0014f, desde = new Vector3(-0.11f, -0.075f, -0.11f), hasta = new Vector3(0.11f, 0.14f, 0.115f), forma = p => Forma(p, out _),
                pintura = p =>
                {
                    Forma(p, out var gema);
                    return gema < 0.0012f ? new Pintura(luz, 0.9f, 0f, Grano.Liso, 0.85f) : Metal(Mathf.Repeat(Mathf.Atan2(p.x, p.z) * 11f, 1f) < 0.16f ? bronce * 0.35f : Oro, 0.8f);
                }
            };
        }

        /// <summary>Recorrido que sale en una dirección (en grados desde arriba), ondula y al final mira al frente.</summary>
        static Vector3[] Culebra(Vector3 inicio, float angulo, float largo, float onda, float fase, int tramos)
        {
            var g = angulo * Mathf.Deg2Rad;
            var (fuera, lado) = (new Vector3(Mathf.Sin(g), Mathf.Cos(g), 0f), new Vector3(Mathf.Cos(g), -Mathf.Sin(g), 0f));
            return Enumerable.Range(0, tramos + 1).Select(i =>
            {
                var u = i / (float)tramos;
                return inicio + fuera * (largo * (u - 0.2f * u * u * u * u)) + lado * (onda * (Mathf.Sin(u * 7f + fase) - Mathf.Sin(fase)) * Mathf.Min(u * 2f, 1f))
                    + Vector3.forward * (0.105f * Mathf.Pow(u, 4f) - 0.03f * Mathf.Sin(u * Mathf.PI));
            }).ToArray();
        }

        /// <summary>Serpientes con la cabeza en punta de flecha, la boca entreabierta y rombos en el lomo.</summary>
        static Pieza Serpientes(string nombre, List<Vector3[]> guias, float grueso, float cuello, float paso, Color lomo, Color rombo, Color vientre, Color luz)
        {
            var cabezas = guias.Select(g =>
            {
                var hacia = (g[^1] - g[^3]).normalized;
                return (lugar: g[^1], giro: Quaternion.Inverse(Quaternion.LookRotation(hacia, Mathf.Abs(hacia.y) > 0.9f ? Vector3.back : Vector3.up)));
            }).ToArray();
            // Medidas de la cabeza respecto al grueso del cuerpo.
            float Cabeza(Vector3 q, out float ojo)
            {
                q /= grueso;
                var d = Doblar(q);
                var forma = Unir(Bola(d - new Vector3(0.42f, 0f, -0.15f), new Vector3(0.92f, 0.72f, 1.15f)), Bola(q - new Vector3(0f, -0.06f, 1.15f), new Vector3(0.72f, 0.5f, 1.05f)), 0.5f);
                // Ceño sobre los ojos y la raja de la boca
                forma = Unir(forma, Tubo(d, new Vector3(0.45f, 0.52f, 1.05f), new Vector3(0.95f, 0.5f, 0.05f), 0.2f, 0.14f), 0.16f);
                forma = Quitar(forma, Caja(q - new Vector3(0f, -0.24f, 1.5f), new Vector3(1.5f, 0.05f, 1.1f), 0.02f), 0.05f);
                ojo = Bola(d - new Vector3(0.68f, 0.33f, 0.72f), new Vector3(0.23f, 0.23f, 0.27f)) * grueso;
                return Mathf.Min(forma * grueso, ojo);
            }
            float Forma(Vector3 p, out int cual, out float u, out bool enCabeza, out float ojo)
            {
                var mejor = float.MaxValue;
                (cual, u, enCabeza, ojo) = (0, 0f, false, 1f);
                for (var i = 0; i < guias.Count; i++)
                {
                    var d = Curva(p, guias[i], 0f, 0f, out var a) - grueso * Mathf.Lerp(1f, cuello / grueso * 0.72f, Mathf.SmoothStep(0f, 1f, (a - 0.62f) * 2.7f));
                    var h = 1f;
                    var o = 1f;
                    if ((p - cabezas[i].lugar).sqrMagnitude < grueso * grueso * 16f)
                        h = Cabeza(cabezas[i].giro * (p - cabezas[i].lugar), out o);
                    var suya = Unir(d, h, grueso * 0.35f);
                    if (suya < mejor)
                        (mejor, cual, u, enCabeza, ojo) = (suya, i, a, h < d, o);
                }
                return mejor * 0.8f;
            }
            var (minimo, maximo) = (guias.SelectMany(g => g).Aggregate(Vector3.Min), guias.SelectMany(g => g).Aggregate(Vector3.Max));
            var aire = Vector3.one * (grueso * 2.6f + 0.004f);
            return new Pieza
            {
                nombre = nombre, paso = paso, desde = minimo - aire, hasta = maximo + aire, forma = p => Forma(p, out _, out _, out _, out _),
                pintura = p =>
                {
                    Forma(p, out var cual, out var u, out var enCabeza, out var ojo);
                    if (ojo < grueso * 0.04f)
                        return new Pintura(luz, 0.8f, 0f, Grano.Liso, 1f);
                    var guia = guias[cual];
                    var q = cabezas[cual].giro * (p - cabezas[cual].lugar) / grueso;
                    if (enCabeza)
                    {
                        if (Mathf.Abs(q.y + 0.24f) < 0.1f && q.z > 0.4f)
                            return new Pintura(new Color(0.35f, 0.02f, 0.03f), 0.6f);
                        return new Pintura(q.y < -0.3f ? vientre : Color.Lerp(lomo, rombo, Mathf.Clamp01(Ruido(q * 2.6f) * 2f - 0.7f)), 0.72f);
                    }
                    var t = Mathf.Clamp(u * (guia.Length - 1), 0f, guia.Length - 1.001f);
                    var (a, b) = (guia[(int)t], guia[(int)t + 1]);
                    var centro = Vector3.Lerp(a, b, t - (int)t);
                    var eje = (b - a).normalized;
                    var lado = Vector3.Cross(eje, Vector3.forward).normalized;
                    var arriba = Vector3.Cross(lado, eje);
                    var fuera = (p - centro) / grueso;
                    var vuelta = Mathf.Atan2(Vector3.Dot(fuera, lado), Vector3.Dot(fuera, arriba));
                    var largo = (guia[^1] - guia[0]).magnitude / grueso;
                    // Rombos a lo largo del lomo y escamas finas por todo el cuerpo
                    var v = u * largo * 1.15f;
                    var grande = Mathf.Abs(Mathf.Repeat(v * 0.32f, 1f) - 0.5f) * 2f + Mathf.Abs(vuelta) * 0.62f;
                    var fina = Mathf.Max(Mathf.Abs(Mathf.Repeat(vuelta * 2.1f + v * 1.5f, 1f) - 0.5f), Mathf.Abs(Mathf.Repeat(vuelta * 2.1f - v * 1.5f, 1f) - 0.5f));
                    var color = Mathf.Abs(vuelta) > 2.3f ? vientre * 0.9f : grande < 0.72f ? rombo : grande < 0.9f ? vientre : lomo;
                    return new Pintura(color * (fina > 0.42f ? 0.5f : 1.05f), 0.74f, 0.08f);
                }
            };
        }
    }
}
