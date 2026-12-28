using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Fénix: yelmo de ave de oro y esmalte rojo, cresta de llamas y un abanico de plumas de fuego a la espalda.</summary>
    public static partial class Operadores
    {
        static readonly Color Brasa = new(0.5f, 0.02f, 0.03f), Llama = new(1f, 0.3f, 0.03f), Fuego = new(1f, 0.8f, 0.2f);

        static Operador Fenix()
        {
            var esmalte = new Color(0.68f, 0.05f, 0.05f);
            var ojos = new Color(1f, 0.95f, 0.55f);
            var pico = Suave(14, new Vector3(0f, 0.028f, 0.075f), new Vector3(0f, 0.034f, 0.16f), new Vector3(0f, -0.01f, 0.205f), new Vector3(0f, -0.085f, 0.168f));
            var bajo = Suave(8, new Vector3(0f, -0.052f, 0.06f), new Vector3(0f, -0.052f, 0.115f), new Vector3(0f, -0.07f, 0.142f));
            var ceja = Suave(8, new Vector3(0.01f, 0.036f, 0.112f), new Vector3(0.045f, 0.046f, 0.105f), new Vector3(0.13f, 0.12f, 0f));
            float Pico(Vector3 p) => Mathf.Min(Curva(new Vector3(p.x * 1.3f, p.y, p.z), pico, 0.037f, 0.0035f, out _), Curva(new Vector3(p.x * 1.2f, p.y, p.z), bajo, 0.025f, 0.004f, out _)) * 0.75f;
            Vector3 EnOjo(Vector3 d) => Girar(d - new Vector3(0.047f, 0.014f, 0.09f), 0f, 32f, 25f);
            float Yelmo(Vector3 p)
            {
                var d = Doblar(p);
                var forma = Unir(Bola(p - new Vector3(0f, 0.03f, -0.006f), new Vector3(0.096f, 0.102f, 0.11f)), Bola(p - new Vector3(0f, -0.045f, 0.018f), new Vector3(0.076f, 0.085f, 0.08f)), 0.035f);
                forma = Unir(forma, Bola(d - new Vector3(0.058f, -0.02f, 0.052f), new Vector3(0.03f, 0.03f, 0.036f)), 0.025f);
                forma = Unir(forma, Pico(p), 0.012f);
                // Cejas que se alargan como alas
                forma = Unir(forma, Curva(d, ceja, 0.0135f, 0.0022f, out _), 0.008f);
                forma = Quitar(forma, Bola(EnOjo(d), new Vector3(0.027f, 0.0115f, 0.028f)), 0.004f);
                // Plumas cortas en capas por el cráneo y las mejillas
                forma -= 0.0032f * Plumilla(p, out _) * Mathf.Clamp01(d.x * 26f + 0.25f - Mathf.Max(p.z - 0.05f, 0f) * 14f);
                return forma * 0.85f;
            }

            // Llamas planas: salen de un punto en abanico y ondean hacia la punta.
            var cresta = new List<Vector3[]>();
            foreach (var (angulo, largo, fase, fondo) in new[]
            {
                (0f, 0.31f, 0f, 0f), (-15f, 0.27f, 2.2f, 0.007f), (16f, 0.28f, 4f, -0.007f), (-31f, 0.24f, 0.8f, -0.012f), (33f, 0.235f, 5.2f, 0.01f), (-48f, 0.2f, 3.3f, 0.002f), (51f, 0.195f, 1.5f, -0.004f), (-66f, 0.165f, 4.8f, -0.012f), (69f, 0.16f, 2.9f, 0.006f)
            })
                cresta.Add(Lengua(new Vector3(Mathf.Sin(angulo * Mathf.Deg2Rad) * 0.05f, 0.075f, -0.03f + fondo), angulo, largo, 0.16f, fase, 16));

            return new Operador
            {
                clave = "fenix",
                tela = new Color(0.32f, 0.07f, 0.05f), manchaClara = new Color(0.72f, 0.3f, 0.08f), manchaOscura = new Color(0.12f, 0.025f, 0.03f),
                chaleco = new Color(0.22f, 0.06f, 0.05f), correaje = new Color(0.2f, 0.11f, 0.05f), guantes = new Color(0.16f, 0.05f, 0.035f),
                borde = new Color(1f, 0.82f, 0.3f), giro = 15f, inclinacion = 1f,
                vestir = c =>
                {
                    var base_ = c.pecho + new Vector3(0f, 0.08f, -0.2f);
                    // Dos filas: la de atrás, larga y roja; la de delante, corta y encendida.
                    List<Vector3[]> Abanico(int plumas, float abertura, float corto, float largo, float fondo, float fase) => Enumerable.Range(0, plumas).Select(i =>
                    {
                        var t = i / (plumas - 1f) * 2f - 1f;
                        return Lengua(base_ + new Vector3(t * 0.1f, 0f, fondo + i % 2 * 0.012f), t * abertura, Mathf.Lerp(largo, corto, Mathf.Pow(Mathf.Abs(t), 1.6f)) * (i % 2 == 0 ? 1f : 0.88f), 0.1f, fase + i * 2.3f, 18);
                    }).ToList();
                    return new[]
                    {
                        (new Marco(c.cabeza, c.mirada), new[]
                        {
                            new Pieza
                            {
                                nombre = "Yelmo", paso = 0.0017f, desde = new Vector3(-0.145f, -0.14f, -0.13f), hasta = new Vector3(0.145f, 0.15f, 0.215f), forma = Yelmo,
                                pintura = p =>
                                {
                                    var d = Doblar(p);
                                    if (p.z > 0.04f && Bola(EnOjo(d), new Vector3(0.0315f, 0.0155f, 0.035f)) < 0f)
                                        return new Pintura(new Color(0.05f, 0.015f, 0.01f), 0.5f);
                                    if (Pico(p) < 0.0025f)
                                        // Fosas nasales y la línea de la boca
                                        return d.x > 0.009f && (new Vector2(p.y - 0.026f, p.z - 0.122f)).magnitude < 0.0055f ? new Pintura(new Color(0.1f, 0.03f, 0.01f), 0.4f) : new Pintura(new Color(1f, 0.7f, 0.2f) * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((p.z - 0.13f) * 11f)), 0.85f, 0.3f);
                                    if (Curva(d, ceja, 0.0135f, 0.0022f, out _) < 0.0022f)
                                        return Metal(Oro, 0.84f);
                                    // Antifaz oscuro que se alarga hacia las sienes
                                    if (p.z > -0.02f && Bola(EnOjo(d) - new Vector3(0.016f, 0f, -0.02f), new Vector3(0.062f, 0.025f, 0.07f)) < 0f)
                                        return new Pintura(new Color(0.1f, 0.012f, 0.018f), 0.75f);
                                    Plumilla(p, out var orilla);
                                    return orilla < 0.12f ? Metal(Oro * 0.95f, 0.8f) : new Pintura(Color.Lerp(esmalte, Llama, Mathf.Clamp01(0.5f - p.y * 5f) * 0.55f) * (0.75f + 0.4f * orilla), 0.82f, 0.25f);
                                }
                            },
                            Ojos(new Vector3(0.0455f, 0.014f, 0.079f), new Vector3(0.0225f, 0.0085f, 0.0125f), 25f, ojos),
                            Llamas("Cresta", cresta, 0.0225f, 0.0015f, 0.1f)
                        }),
                        (new Marco(Vector3.zero, Quaternion.identity), new[]
                        {
                            Cuello(c, new Color(0.12f, 0.03f, 0.03f)),
                            CuelloDePelo(c.cuello + new Vector3(0f, -0.028f, -0.022f), 0.146f, 0.058f, new Color(1f, 0.55f, 0.12f), Brasa, 0.45f),
                            Llamas("Abanico", Abanico(15, 112f, 0.4f, 0.69f, -0.045f, 0f), 0.043f, 0.0026f, 0f),
                            Llamas("Plumas", Abanico(12, 100f, 0.25f, 0.44f, 0.005f, 1.3f), 0.034f, 0.0024f, 0.32f),
                            // La cola cae hasta los pies, con un ojo encendido al final de cada pluma.
                            Capa(c.cuello, 0.2f, 0.32f, 1.06f, p =>
                            {
                                var t = Mathf.Clamp01((c.cuello.y - 0.035f - p.y) / 1.06f);
                                var carril = p.x / Mathf.Lerp(0.055f, 0.078f, t);
                                var x = Mathf.Repeat(carril + 0.5f, 1f) - 0.5f;
                                var y = t * 1.06f - 0.88f + 0.07f * Mathf.Abs(Mathf.Floor(carril + 0.5f)) % 0.14f;
                                var ojo = new Vector2(x * 0.075f, y * 0.62f).magnitude;
                                if (ojo < 0.011f)
                                    return new Pintura(ojos, 0.5f, 0f, Grano.Liso, 1f);
                                if (ojo < 0.021f)
                                    return new Pintura(Brasa * 0.5f, 0.6f);
                                if (ojo < 0.03f)
                                    return new Pintura(Fuego, 0.5f, 0f, Grano.Liso, 0.75f);
                                if (Mathf.Abs(x) < 0.03f)
                                    return Metal(Oro * 0.9f, 0.7f);
                                var barba = 0.75f + 0.4f * Ruido(new Vector3(p.y * 190f - Mathf.Abs(x) * 34f, carril, 1f));
                                var color = Color.Lerp(Brasa * 0.8f, Llama, Mathf.Clamp01(t * 1.35f - 0.3f)) * barba * (Mathf.Abs(x) > 0.45f ? 0.45f : 1f);
                                return new Pintura(color, 0.4f, 0f, Grano.Pelo, 0.28f * t);
                            }),
                            Radio(c, Fuego),
                            Faldon(c, 0.096f, 0.088f, 0.42f, 0.07f, (x, y) =>
                            {
                                if (Mathf.Abs(x) > 0.9f)
                                    return Metal(Oro, 0.78f);
                                var fila = Mathf.Floor(y * 7f);
                                var u = new Vector2(Mathf.Repeat(x * 1.75f + fila % 2 * 0.5f, 1f) - 0.5f, Mathf.Repeat(y * 7f, 1f));
                                var pluma = Mathf.Sqrt(u.x * u.x * 3.6f + u.y * u.y);
                                if (pluma > 0.93f || Mathf.Abs(u.x) < 0.035f)
                                    return Metal(Oro * 0.9f, 0.78f);
                                return new Pintura(Color.Lerp(Brasa, Fuego, y * 0.75f) * (1.2f - pluma * 0.5f), 0.6f, 0.2f, Grano.Liso, 0.35f * y);
                            })
                        }),
                        (EnHombro(c, true), new[] { Hombrera(true, 1.08f, 3, new Pintura(esmalte, 0.84f, 0.3f), Metal(Oro, 0.82f), Alas) }),
                        (EnHombro(c, false), new[] { Hombrera(false, 1.08f, 3, new Pintura(esmalte, 0.84f, 0.3f), Metal(Oro, 0.82f), Alas) })
                    }.Concat(Corazas(c, new Pintura(esmalte, 0.84f, 0.3f), Metal(Oro, 0.84f), p =>
                        {
                            // Llamas grabadas que suben por el centro
                            var y = Mathf.Repeat(-p.y * 13f, 1f);
                            return p.z > 0f && Mathf.Abs(Mathf.Abs(p.x) - 0.03f * y * (1f - 0.35f * y)) < 0.0032f;
                        }, new Pintura(Fuego, 0.5f, 0f, Grano.Liso, 0.95f)))
                        .Append(Cinturon(c, new Color(0.22f, 0.11f, 0.05f), Metal(Oro, 0.84f), p =>
                        {
                            // Sol con rayos
                            var g = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / (Mathf.PI * 2f) * 12f, 1f) - 0.5f;
                            var r = new Vector2(p.x, p.y).magnitude;
                            var rayos = Mathf.Max(Mathf.Max(r - 0.058f, Mathf.Abs(g) * r * 0.5236f * 1.6f - (0.06f - r) * 0.34f), Mathf.Abs(p.z) - 0.006f);
                            return Mathf.Min(rayos, Disco(p, 0.034f));
                        }, new Pintura(Fuego, 0.5f, 0f, Grano.Liso, 1f)));
                }
            };
        }

        // Tres plumas de metal que suben por fuera del hombro.
        static float Alas(Vector3 p)
        {
            var d = float.MaxValue;
            foreach (var (z, alto) in new[] { (-0.04f, 0.085f), (0f, 0.11f), (0.04f, 0.085f) })
            {
                var q = p - new Vector3(0.05f, 0.05f, z);
                var h = Curva(new Vector3(q.x * 2.4f, q.y, q.z), new[] { Vector3.zero, new Vector3(0.085f, alto * 0.45f, z * 0.2f), new Vector3(0.14f, alto, z * 0.45f) }, 0.02f, 0.001f, out _) * 0.4f;
                d = Mathf.Min(d, h);
            }
            return d;
        }

        // Plumas pequeñas montadas como tejas. Devuelve lo que sobresalen; aparte, lo lejos que quedan de su borde.
        static float Plumilla(Vector3 p, out float orilla)
        {
            var fila = Mathf.Floor(p.y * 38f - p.z * 9f);
            var v = Mathf.Repeat(p.y * 38f - p.z * 9f, 1f);
            var u = Mathf.Repeat(Mathf.Atan2(p.x, p.z + 0.02f) * 4.6f + fila % 2 * 0.5f, 1f) - 0.5f;
            var lejos = Mathf.Sqrt(u * u * 3.4f + (1f - v) * (1f - v));
            orilla = Mathf.Clamp01(0.97f - lejos);
            return lejos < 0.97f ? 1f - v * 0.6f : 0f;
        }

        /// <summary>Recorrido de una llama: sale en una dirección (en grados desde arriba) y ondea cada vez más.</summary>
        static Vector3[] Lengua(Vector3 inicio, float angulo, float largo, float onda, float fase, int tramos)
        {
            var g = angulo * Mathf.Deg2Rad;
            var (fuera, lado) = (new Vector3(Mathf.Sin(g), Mathf.Cos(g), 0f), new Vector3(Mathf.Cos(g), -Mathf.Sin(g), 0f));
            return Enumerable.Range(0, tramos + 1).Select(i =>
            {
                var u = i / (float)tramos;
                // La punta se levanta, como si el aire caliente tirara de ella.
                return inicio + fuera * (largo * u) + lado * (largo * onda * Mathf.Sin(u * 6.5f + fase) * u) + new Vector3(0f, largo * 0.16f * u * u * Mathf.Abs(Mathf.Sin(g)), -largo * 0.22f * u * u);
            }).ToArray();
        }

        /// <summary>Plumas de fuego: planas, anchas por el medio, con el borde rizado y más encendidas hacia la punta.</summary>
        /// <param name="calor">De 0 a 1: cuánto se adelanta el color del fuego desde la raíz.</param>
        static Pieza Llamas(string nombre, List<Vector3[]> guias, float ancho, float paso, float calor)
        {
            const float plana = 5f;
            var estiradas = guias.Select(g => g.Select(p => new Vector3(p.x, p.y, p.z * plana)).ToArray()).ToArray();
            float Forma(Vector3 p, out float altura, out float alCentro)
            {
                p.z *= plana;
                (altura, alCentro) = (0f, 0f);
                var mejor = float.MaxValue;
                for (var i = 0; i < estiradas.Length; i++)
                {
                    var lejos = Curva(p, estiradas[i], 0f, 0f, out var u);
                    var medio = ancho * (0.38f + 0.62f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.75f))) * Mathf.Pow(1f - u, 0.42f) * (1f + 0.14f * Mathf.Sin(u * 44f + i * 1.7f));
                    if (lejos - medio >= mejor)
                        continue;
                    (mejor, altura, alCentro) = (lejos - medio, u, lejos / Mathf.Max(medio, 0.001f));
                }
                return mejor * 0.42f;
            }
            var (minimo, maximo) = (guias.SelectMany(g => g).Aggregate(Vector3.Min), guias.SelectMany(g => g).Aggregate(Vector3.Max));
            var aire = new Vector3(ancho * 1.2f + 0.006f, ancho * 1.2f + 0.006f, ancho / plana + 0.008f);
            return new Pieza
            {
                nombre = nombre, paso = paso, desde = minimo - aire, hasta = maximo + aire, forma = p => Forma(p, out _, out _),
                pintura = p =>
                {
                    Forma(p, out var u, out var x);
                    if (x < 0.09f && u < 0.86f)
                        return new Pintura(Color.Lerp(Oro, Fuego * 1.1f, u), 0.8f, 0.6f, Grano.Metal, 0.15f + 0.3f * u);
                    // Barbas finas, y más claro hacia la punta y el borde
                    var barba = 0.78f + 0.4f * Ruido(new Vector3(u * 150f - x * 11f, x * 4f, 3f));
                    var t = Mathf.Clamp01(u * 1.15f + calor + x * 0.12f - 0.05f);
                    var color = t < 0.5f ? Color.Lerp(Brasa, Llama, t * 2f) : Color.Lerp(Llama, Fuego, t * 2f - 1f);
                    return new Pintura(color * barba, 0.45f, 0f, Grano.Pelo, 0.08f + 0.36f * t * t);
                }
            };
        }
    }
}
