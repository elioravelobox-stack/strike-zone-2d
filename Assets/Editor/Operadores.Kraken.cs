using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Kraken: buzo con escafandra de latón, ojos de pulpo tras el cristal y tentáculos a la espalda.</summary>
    public static partial class Operadores
    {
        static Operador Kraken()
        {
            var laton = new Color(0.8f, 0.5f, 0.2f);
            var verdin = new Color(0.16f, 0.4f, 0.34f);
            var abismo = new Color(0.02f, 0.085f, 0.11f);
            var piel = new Color(0.05f, 0.3f, 0.34f);
            var ventosa = new Color(0.95f, 0.74f, 0.66f);
            var luz = new Color(0.12f, 1f, 0.8f);

            // Latón con verdín en los rincones y a manchas
            Pintura Viejo(Vector3 p, float brillo = 0.72f)
            {
                var mancha = Mathf.SmoothStep(0f, 1f, (Ruido(p * 34f) * 0.7f + Ruido(p * 90f) * 0.3f - 0.56f) * 7f);
                return new Pintura(Color.Lerp(laton, verdin, mancha * 0.85f), Mathf.Lerp(brillo, 0.3f, mancha), 1f - 0.75f * mancha, Grano.Metal);
            }

            // Las ventanas: una grande delante y una a cada lado.
            var ventanas = new[]
            {
                (centro: new Vector3(0f, 0.018f, 0f), giro: 0f, radio: 0.069f, marco: 0.0135f),
                (centro: new Vector3(0f, 0.022f, 0f), giro: 78f, radio: 0.04f, marco: 0.0105f)
            };
            const float bola = 0.132f;
            Vector3 EnVentana(Vector3 p, int i) => Girar((i == 0 ? p : Doblar(p)) - ventanas[i].centro, 0f, ventanas[i].giro, 0f);
            float Escafandra(Vector3 p, out bool marco)
            {
                var d = Doblar(p);
                var forma = Bola(p - new Vector3(0f, 0.022f, -0.004f), new Vector3(bola, bola * 1.03f, bola));
                // Nervios que cruzan el casco
                forma -= 0.0045f * Mathf.Clamp01(1f - Mathf.Abs(p.x) / 0.007f) * (p.y > 0.1f || p.z < 0f ? 1f : 0f);
                var aro = float.MaxValue;
                for (var i = 0; i < ventanas.Length; i++)
                {
                    var (_, _, radio, grosor) = ventanas[i];
                    var q = EnVentana(p, i);
                    var plano = new Vector2(q.x, q.y).magnitude;
                    forma = Quitar(forma, Mathf.Max(plano - radio, 0.055f - q.z), 0.004f);
                    var borde = bola * Mathf.Sqrt(Mathf.Clamp01(1f - radio * radio / (bola * bola)));
                    var cerco = Mathf.Max(Mathf.Abs(plano - radio - 0.002f) - grosor, Mathf.Abs(q.z - borde - 0.004f) - 0.0135f) - 0.0015f;
                    // Tuercas
                    var g = Mathf.Round(Mathf.Atan2(q.y, q.x) / (Mathf.PI / 4f)) * Mathf.PI / 4f;
                    var tuerca = Bola(q - new Vector3(Mathf.Cos(g) * (radio + 0.002f), Mathf.Sin(g) * (radio + 0.002f), borde + 0.0185f), new Vector3(0.0075f, 0.0075f, 0.006f));
                    aro = Mathf.Min(aro, Mathf.Min(cerco, tuerca));
                }
                // Collar con pernos y válvula
                var r = new Vector2(p.x, p.z + 0.004f).magnitude;
                var collar = Mathf.Max(Mathf.Abs(r - 0.112f) - 0.03f, Mathf.Abs(p.y + 0.106f) - 0.0095f) - 0.003f;
                collar = Mathf.Min(collar, Mathf.Max(Mathf.Abs(r - 0.103f) - 0.012f, Mathf.Abs(p.y + 0.088f) - 0.02f) - 0.002f);
                var h = Mathf.Round(Mathf.Atan2(p.x, p.z) / (Mathf.PI / 6f)) * Mathf.PI / 6f;
                collar = Mathf.Min(collar, Bola(p - new Vector3(Mathf.Sin(h) * 0.127f, -0.092f, Mathf.Cos(h) * 0.127f - 0.004f), new Vector3(0.0085f, 0.0075f, 0.0085f)));
                var valvula = Mathf.Min(Tubo(p, new Vector3(0f, 0.14f, 0.02f), new Vector3(0f, 0.176f, 0.03f), 0.017f, 0.014f),
                    Aro(p - new Vector3(0f, 0.166f, 0.027f), 0.021f, 0.0055f));
                aro = Mathf.Min(aro, Mathf.Min(collar, valvula));
                // Entrada de las mangueras
                aro = Mathf.Min(aro, Tubo(d, new Vector3(0.075f, -0.025f, -0.09f), new Vector3(0.1f, -0.045f, -0.115f), 0.024f, 0.024f));
                marco = aro < forma;
                return Mathf.Min(forma, aro) * 0.85f;
            }

            // Barba de tentáculos cortos que salen por debajo del casco.
            var barba = new List<Vector3[]>();
            foreach (var (x, angulo, largo, rizo) in new[] { (-0.082f, -158f, 0.19f, -150f), (-0.05f, -170f, 0.25f, 120f), (-0.016f, -176f, 0.2f, -170f), (0.02f, 174f, 0.265f, 150f), (0.055f, 168f, 0.21f, -130f), (0.086f, 156f, 0.18f, 160f) })
                barba.Add(Rizo(new Vector3(x, -0.105f, 0.088f - Mathf.Abs(x) * 0.35f), angulo, largo, rizo, 0.12f, 16));

            return new Operador
            {
                clave = "kraken",
                tela = new Color(0.08f, 0.17f, 0.21f), manchaClara = new Color(0.13f, 0.32f, 0.34f), manchaOscura = new Color(0.025f, 0.06f, 0.09f),
                chaleco = new Color(0.05f, 0.1f, 0.12f), correaje = new Color(0.13f, 0.09f, 0.06f), guantes = new Color(0.035f, 0.05f, 0.055f),
                borde = new Color(0.15f, 1f, 0.8f), giro = 20f, inclinacion = 5f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Escafandra", paso = 0.0018f, desde = new Vector3(-0.165f, -0.13f, -0.16f), hasta = new Vector3(0.165f, 0.2f, 0.17f),
                            forma = p => Escafandra(p, out _),
                            pintura = p =>
                            {
                                Escafandra(p, out var marco);
                                return Viejo(p, marco ? 0.8f : 0.7f);
                            }
                        },
                        new Pieza
                        {
                            nombre = "Cristal", paso = 0.0014f, desde = new Vector3(-0.13f, -0.07f, -0.05f), hasta = new Vector3(0.13f, 0.11f, 0.13f),
                            forma = p => Bola(p - new Vector3(0f, 0.022f, -0.004f), new Vector3(bola, bola * 1.03f, bola) * 0.93f),
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                // Ojos de pulpo: grandes, inclinados y con la pupila como una rendija.
                                var ojo = Girar(d - new Vector3(0.031f, 0.02f, 0.115f), 0f, 0f, 24f);
                                var dentro = new Vector2(ojo.x / 0.0225f, ojo.y / 0.0125f).magnitude;
                                if (p.z > 0f && dentro < 1f)
                                {
                                    if (Mathf.Abs(ojo.y) < 0.0034f && Mathf.Abs(ojo.x) < 0.0155f)
                                        return new Pintura(new Color(0.01f, 0.03f, 0.03f), 0.9f);
                                    return new Pintura(Color.Lerp(new Color(0.75f, 1f, 0.55f), luz, dentro), 0.9f, 0f, Grano.Liso, 1f);
                                }
                                // Resplandor del agua alrededor de los ojos y burbujas
                                var cerca = Mathf.Clamp01(1.9f - dentro) * (p.z > 0f ? 0.16f : 0f);
                                return new Pintura(new Color(0.01f, 0.05f, 0.06f) + luz * cerca * 0.5f, 0.96f, 0f, Grano.Liso, cerca);
                            }
                        },
                        Tentaculos("Barba", barba, 0.0185f, 0.0035f, 0.0016f, piel, ventosa, luz)
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, abismo),
                        Tentaculos("Tentaculos", new List<Vector3[]>
                        {
                            Rizo(c.pecho + new Vector3(-0.1f, 0.12f, -0.19f), -34f, 0.98f, 330f, 0.05f, 34),
                            Rizo(c.pecho + new Vector3(0.1f, 0.12f, -0.21f), 27f, 1.06f, -300f, 0.03f, 34),
                            Rizo(c.pecho + new Vector3(-0.13f, 0f, -0.21f), -78f, 0.73f, -300f, 0.09f, 34),
                            Rizo(c.pecho + new Vector3(0.13f, 0f, -0.19f), 82f, 0.72f, 320f, 0.09f, 34),
                            Rizo(c.cadera + new Vector3(-0.1f, 0.1f, -0.17f), -122f, 0.82f, 330f, 0.05f, 34),
                            Rizo(c.cadera + new Vector3(0.1f, 0.1f, -0.17f), 118f, 0.88f, -330f, 0.05f, 34)
                        }, 0.055f, 0.0065f, 0.0026f, piel, ventosa, luz),
                        Bombonas(c, p => Viejo(p, 0.75f), new Pintura(new Color(0.75f, 0.32f, 0.04f), 0.55f, 0.3f, Grano.Metal)),
                        Mangueras(c),
                        Radio(c, luz),
                        // Red de pesca con escamas
                        Faldon(c, 0.092f, 0.082f, 0.4f, 0.05f, (x, y) =>
                        {
                            if (Mathf.Abs(x) > 0.88f || y > 0.96f && y < 1.01f)
                                return new Pintura(new Color(0.62f, 0.47f, 0.26f), 0.25f, 0f, Grano.Tela);
                            var fila = Mathf.Floor(y * 11f);
                            var u = new Vector2(Mathf.Repeat(x * 2.6f + (fila % 2) * 0.5f, 1f) - 0.5f, Mathf.Repeat(y * 11f, 1f));
                            var escama = Mathf.Sqrt(u.x * u.x * 3.2f + u.y * u.y);
                            var color = Color.Lerp(new Color(0.05f, 0.42f, 0.42f), new Color(0.12f, 0.14f, 0.42f), y);
                            return escama > 0.9f ? new Pintura(luz, 0.4f, 0f, Grano.Liso, 0.35f * (1f - y)) : new Pintura(color * (1.25f - escama * 0.7f), 0.75f, 0.45f);
                        })
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 1.12f, 3, Metal(new Color(0.55f, 0.36f, 0.17f), 0.68f), Metal(verdin * 1.2f, 0.45f), Percebes) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 1.12f, 3, Metal(new Color(0.55f, 0.36f, 0.17f), 0.68f), Metal(verdin * 1.2f, 0.45f), Percebes) })
                }.Concat(Corazas(c, Metal(new Color(0.55f, 0.36f, 0.17f), 0.66f), Metal(verdin * 1.2f, 0.45f), p => Mathf.Abs(p.x) < 0.0045f || Mathf.Repeat(p.y * 15f, 1f) < 0.1f, new Pintura(luz, 0.4f, 0f, Grano.Liso, 0.8f)))
                    .Append(Cinturon(c, new Color(0.17f, 0.12f, 0.08f), Metal(laton, 0.8f), p =>
                    {
                        // Ancla
                        var d = Doblar(p);
                        var caña = Tubo(p, new Vector3(0f, 0.034f, 0.006f), new Vector3(0f, -0.046f, 0.006f), 0.0065f, 0.0075f);
                        var brazos = Curva(d, new[] { new Vector3(0f, -0.046f, 0.006f), new Vector3(0.027f, -0.036f, 0.006f), new Vector3(0.041f, -0.008f, 0.006f) }, 0.0078f, 0.0045f, out _);
                        var cepo = Tubo(p, new Vector3(-0.024f, 0.022f, 0.006f), new Vector3(0.024f, 0.022f, 0.006f), 0.005f, 0.005f);
                        var argolla = Aro(new Vector3(p.x, p.z - 0.006f, p.y - 0.044f), 0.0105f, 0.004f);
                        return Mathf.Min(Mathf.Min(caña, brazos), Mathf.Min(cepo, argolla));
                    }))
            };
        }

        static float Percebes(Vector3 p)
        {
            var d = float.MaxValue;
            foreach (var (x, y, z, r) in new[] { (0.05f, 0.055f, 0.03f, 0.017f), (0.075f, 0.036f, 0.05f, 0.012f), (0.03f, 0.062f, 0.055f, 0.011f), (0.083f, 0.03f, 0.012f, 0.014f), (0.055f, 0.05f, -0.02f, 0.013f) })
            {
                var q = p - new Vector3(x, y, z);
                d = Mathf.Min(d, Quitar(Bola(q, new Vector3(r, r * 1.15f, r)), Bola(q - new Vector3(0.3f, 0.8f, 0.45f) * r, Vector3.one * r * 0.5f), 0.002f));
            }
            return d;
        }

        /// <summary>
        /// Recorrido que sale en una dirección (en grados desde arriba, hacia la derecha del personaje) y se enrosca hacia la punta.
        /// </summary>
        static Vector3[] Rizo(Vector3 inicio, float angulo, float largo, float rizo, float fondo, int tramos)
        {
            var puntos = new Vector3[tramos + 1];
            puntos[0] = inicio;
            for (var i = 0; i < tramos; i++)
            {
                var u = (i + 0.5f) / tramos;
                // Primero se curva un poco al revés, como una ola.
                var a = (angulo - rizo * 0.16f * Mathf.Sin(u * Mathf.PI) + rizo * Mathf.Pow(u, 2.6f)) * Mathf.Deg2Rad;
                puntos[i + 1] = puntos[i] + new Vector3(Mathf.Sin(a), Mathf.Cos(a), fondo * Mathf.Cos(u * 5f)) * (largo / tramos * Mathf.Lerp(1.25f, 0.6f, u));
            }
            return puntos;
        }

        /// <summary>Tentáculos con dos filas de ventosas por delante y puntos de luz.</summary>
        static Pieza Tentaculos(string nombre, List<Vector3[]> guias, float grueso, float punta, float paso, Color piel, Color ventosa, Color luz)
        {
            float Grosor(float u) => Mathf.Lerp(grueso, punta, Mathf.Pow(u, 0.8f));
            float Forma(Vector3 p, out bool enVentosa, out float altura, out float lado)
            {
                var (mejor, guia, u) = (float.MaxValue, guias[0], 0f);
                foreach (var g in guias)
                {
                    var d = Curva(p, g, 0f, 0f, out var a) - Grosor(a);
                    if (d < mejor)
                        (mejor, guia, u) = (d, g, a);
                }
                var tramos = guia.Length - 1;
                Vector3 En(float v, out Vector3 hacia)
                {
                    var t = Mathf.Clamp(v * tramos, 0f, tramos - 0.001f);
                    hacia = (guia[(int)t + 1] - guia[(int)t]).normalized;
                    return Vector3.Lerp(guia[(int)t], guia[(int)t + 1], t - (int)t);
                }
                var centro = En(u, out var tangente);
                var costado = Vector3.Cross(tangente, Vector3.forward).normalized;
                lado = Vector3.Dot(p - centro, costado) / Mathf.Max(Grosor(u), 1e-4f);
                altura = u;
                var copas = float.MaxValue;
                // Las ventosas se apiñan hacia la punta, donde son más pequeñas.
                const float cuantas = 26f;
                var n = Mathf.Round(Mathf.Pow(u, 0.8f) * cuantas);
                for (var k = Mathf.Max(n - 1f, 1f); k <= Mathf.Min(n + 1f, cuantas - 1f); k++)
                {
                    var v = Mathf.Pow(k / cuantas, 1.25f);
                    var sitio = En(v, out var eje);
                    var r = Grosor(v);
                    var alLado = Vector3.Cross(eje, Vector3.forward).normalized * ((int)k % 2 == 0 ? 0.42f : -0.42f);
                    var normal = (Vector3.forward + alLado).normalized;
                    var q = p - sitio - normal * r * 0.93f;
                    var alto = Vector3.Dot(q, normal);
                    var plano = (q - normal * alto).magnitude;
                    copas = Mathf.Min(copas, new Vector2(plano - r * 0.27f, alto).magnitude - r * 0.115f);
                }
                enVentosa = copas < mejor + grueso * 0.05f;
                // Piel con arrugas a lo ancho
                mejor += Mathf.Sin(u * 160f) * grueso * 0.012f;
                return Unir(mejor, copas, grueso * 0.08f) * 0.8f;
            }
            var (minimo, maximo) = (guias.SelectMany(g => g).Aggregate(Vector3.Min), guias.SelectMany(g => g).Aggregate(Vector3.Max));
            var aire = Vector3.one * (grueso + 0.012f);
            return new Pieza
            {
                nombre = nombre, paso = paso, desde = minimo - aire, hasta = maximo + aire,
                forma = p => Forma(p, out _, out _, out _),
                pintura = p =>
                {
                    Forma(p, out var enVentosa, out var u, out var lado);
                    if (enVentosa)
                        return new Pintura(Color.Lerp(ventosa, ventosa * new Color(1f, 0.7f, 0.75f), u), 0.6f);
                    // Lunares que brillan por los lados
                    var lunar = Mathf.Repeat(u * 15f, 1f) - 0.5f;
                    if (Mathf.Abs(Mathf.Abs(lado) - 0.78f) < 0.13f && Mathf.Abs(lunar) < 0.15f)
                        return new Pintura(luz, 0.5f, 0f, Grano.Liso, 0.9f);
                    var jaspe = Ruido(p * 40f) * 0.7f + Ruido(p * 105f) * 0.3f;
                    return new Pintura(Color.Lerp(piel * (0.5f + jaspe), new Color(0.32f, 0.07f, 0.3f) * (0.7f + jaspe), Mathf.SmoothStep(0f, 1f, u * 1.5f - 0.45f)), 0.72f);
                }
            };
        }

        /// <summary>Dos botellas de aire a la espalda, que asoman por encima de los hombros.</summary>
        static Pieza Bombonas(Cuerpo c, System.Func<Vector3, Pintura> metal, Pintura franja)
        {
            var base_ = c.pecho + new Vector3(0f, -0.3f, -0.235f);
            const float lado = 0.125f;
            const float alto = 0.52f;
            return new Pieza
            {
                nombre = "Bombonas", paso = 0.0028f, desde = base_ + new Vector3(-0.23f, -0.1f, -0.1f), hasta = base_ + new Vector3(0.23f, alto + 0.12f, 0.1f),
                forma = p =>
                {
                    var q = Doblar(p - base_) - new Vector3(lado, 0f, 0f);
                    var botella = Tubo(q, Vector3.zero, new Vector3(0f, alto - 0.06f, 0f), 0.07f, 0.07f);
                    var grifo = Mathf.Min(Tubo(q, new Vector3(0f, alto, 0f), new Vector3(0f, alto + 0.055f, 0f), 0.02f, 0.016f),
                        Tubo(q, new Vector3(-0.028f, alto + 0.045f, 0f), new Vector3(0.028f, alto + 0.045f, 0f), 0.0105f, 0.0105f));
                    return Mathf.Min(botella, grifo) * 0.9f;
                },
                pintura = p => Mathf.Abs(p.y - base_.y - alto + 0.09f) < 0.028f ? franja : metal(p)
            };
        }

        /// <summary>Mangueras acanaladas del casco a la espalda.</summary>
        static Pieza Mangueras(Cuerpo c)
        {
            var camino = Suave(18, c.cabeza + new Vector3(0.09f, -0.045f, -0.1f), c.cabeza + new Vector3(0.25f, -0.03f, -0.1f),
                c.cuello + new Vector3(0.25f, -0.1f, -0.05f), c.pecho + new Vector3(0.13f, 0.17f, -0.2f));
            return new Pieza
            {
                nombre = "Mangueras", paso = 0.0021f, desde = c.cuello + new Vector3(-0.27f, -0.22f, -0.3f), hasta = c.cuello + new Vector3(0.27f, 0.16f, 0.03f),
                forma = p =>
                {
                    var tubo = Curva(Doblar(p), camino, 0.0195f, 0.0195f, out var u);
                    return (tubo - 0.0028f * Mathf.Sin(u * 190f)) * 0.75f;
                },
                pintura = _ => new Pintura(new Color(0.05f, 0.05f, 0.05f), 0.5f)
            };
        }
    }
}
