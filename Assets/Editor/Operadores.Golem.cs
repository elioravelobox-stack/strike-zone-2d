using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Gólem: gigante de piedra con musgo, signos encendidos y cristales de ámbar que le crecen a la espalda.</summary>
    public static partial class Operadores
    {
        // Trazos de cada signo, de -1 a 1: desde x, y hasta x, y. Son inventados: montaña, laberinto, reloj de arena, cueva y ojo.
        static readonly Vector4[][] Signos =
        {
            new Vector4[] { new(-0.8f, -0.25f, 0f, 0.85f), new(0f, 0.85f, 0.8f, -0.25f), new(-0.8f, -0.95f, 0f, 0.15f), new(0f, 0.15f, 0.8f, -0.95f) },
            new Vector4[] { new(0.75f, -0.85f, -0.75f, -0.85f), new(-0.75f, -0.85f, -0.75f, 0.85f), new(-0.75f, 0.85f, 0.75f, 0.85f), new(0.75f, 0.85f, 0.75f, -0.2f), new(0.75f, -0.2f, -0.05f, -0.2f), new(-0.05f, -0.2f, -0.05f, 0.25f) },
            new Vector4[] { new(-0.65f, 0.95f, 0.65f, 0.95f), new(0.65f, 0.95f, -0.65f, -0.95f), new(-0.65f, -0.95f, 0.65f, -0.95f), new(0.65f, -0.95f, -0.65f, 0.95f) },
            new Vector4[] { new(0f, 0.95f, 0.85f, -0.75f), new(0.85f, -0.75f, -0.85f, -0.75f), new(-0.85f, -0.75f, 0f, 0.95f), new(0f, 0.05f, 0f, -0.3f) },
            new Vector4[] { new(0f, 1f, 0.6f, 0f), new(0.6f, 0f, 0f, -1f), new(0f, -1f, -0.6f, 0f), new(-0.6f, 0f, 0f, 1f) }
        };

        static bool Signo(float x, float y, int cual, float grueso)
        {
            var p = new Vector2(x, y);
            foreach (var t in Signos[(cual % Signos.Length + Signos.Length) % Signos.Length])
            {
                var (a, eje) = (new Vector2(t.x, t.y), new Vector2(t.z - t.x, t.w - t.y));
                if ((p - a - eje * Mathf.Clamp01(Vector2.Dot(p - a, eje) / eje.sqrMagnitude)).magnitude < grueso)
                    return true;
            }
            return false;
        }

        /// <summary>Roca partida: una bola con caras planas cortadas al azar.</summary>
        static Func<Vector3, float> Pedrusco(Vector3 centro, Vector3 radios, int semilla)
        {
            var dado = new System.Random(semilla);
            float Azar() => (float)dado.NextDouble() * 2f - 1f;
            var cortes = Enumerable.Range(0, 10).Select(_ =>
            {
                var n = new Vector3(Azar(), Azar(), Azar()).normalized;
                return (n, lejos: Vector3.Scale(radios, n).magnitude * (0.76f + 0.07f * Azar()));
            }).ToArray();
            return p =>
            {
                p -= centro;
                var d = Bola(p, radios);
                foreach (var (n, lejos) in cortes)
                    d = Mathf.Max(d, Vector3.Dot(p, n) - lejos);
                return d;
            };
        }

        static Operador Golem()
        {
            var clara = new Color(0.62f, 0.58f, 0.5f);
            var oscura = new Color(0.27f, 0.26f, 0.25f);
            var musgo = new Color(0.27f, 0.42f, 0.09f);
            var ambar = new Color(1f, 0.62f, 0.1f);

            float Desgaste(Vector3 p) => (Ruido(p * 24f) - 0.5f) * 0.0075f + (Ruido(p * 70f) - 0.5f) * 0.003f;
            // Piedra con vetas y grietas; el musgo se agarra a lo que mira hacia arriba.
            Pintura Piedra(Vector3 p, Func<Vector3, float> forma, float verde = 1f)
            {
                var hacia = (forma(p + Vector3.up * 0.005f) - forma(p)) / 0.005f;
                if (verde > 0f && hacia * 0.6f + (Ruido(p * 21f) - 0.5f) * 1.5f + (Ruido(p * 60f) - 0.5f) * 0.5f > 1.02f - 0.34f * verde)
                    return Pelo(Color.Lerp(musgo * 0.6f, musgo * 1.5f, Ruido(p * 95f)));
                var grieta = Mathf.Abs(Ruido(p * 15f + Vector3.one * 7f) - 0.5f) + 0.4f * Mathf.Abs(Ruido(p * 44f) - 0.5f);
                var tono = Color.Lerp(oscura, clara, Mathf.Clamp01(0.55f + (Ruido(p * 10f) - 0.5f) * 1.1f + (Ruido(p * 85f) - 0.5f) * 0.55f));
                return new Pintura(tono * (grieta < 0.026f ? 0.3f : 1f), 0.24f, 0f, Grano.Hueso);
            }
            var luz = new Pintura(ambar, 0.5f, 0f, Grano.Liso, 1f);

            float Cabeza(Vector3 p)
            {
                var d = Doblar(p);
                var forma = Caja(p - new Vector3(0f, 0.026f, -0.004f), new Vector3(0.1f, 0.11f, 0.098f), 0.02f);
                // Aristas cortadas a golpes
                forma = Cruzar(forma, Vector3.Dot(d, new Vector3(0.66f, 0.75f, 0f)) - 0.128f, 0.006f);
                forma = Cruzar(forma, Vector3.Dot(p, new Vector3(0f, 0.68f, 0.73f)) - 0.128f, 0.006f);
                forma = Cruzar(forma, Vector3.Dot(d, new Vector3(0.78f, 0f, 0.62f)) - 0.113f, 0.006f);
                forma = Cruzar(forma, Vector3.Dot(d, new Vector3(0.86f, -0.5f, 0f)) - 0.106f, 0.006f);
                // Mandíbula enorme, algo salida
                forma = Unir(forma, Cruzar(Caja(p - new Vector3(0f, -0.09f, 0.032f), new Vector3(0.082f, 0.04f, 0.084f), 0.014f), Vector3.Dot(d, new Vector3(0.75f, -0.3f, 0.59f)) - 0.106f, 0.006f), 0.006f);
                forma = Unir(forma, Caja(Girar(d - new Vector3(0.045f, 0.047f, 0.088f), 0f, 20f, -13f), new Vector3(0.056f, 0.0185f, 0.027f), 0.007f), 0.008f);
                forma = Unir(forma, Caja(Girar(p - new Vector3(0f, 0.005f, 0.102f), 14f, 0f, 0f), new Vector3(0.0165f, 0.036f, 0.018f), 0.006f), 0.008f);
                forma = Unir(forma, Caja(Girar(d - new Vector3(0.061f, -0.021f, 0.074f), 0f, 34f, 14f), new Vector3(0.028f, 0.02f, 0.022f), 0.007f), 0.01f);
                forma = Quitar(forma, Bola(Girar(d - new Vector3(0.0415f, 0.014f, 0.1f), 0f, 22f, -8f), new Vector3(0.025f, 0.0125f, 0.027f)), 0.004f);
                // Boca recta, con dos dientes de abajo que asoman
                forma = Quitar(forma, Caja(p - new Vector3(0f, -0.054f, 0.12f), new Vector3(0.056f, 0.0052f, 0.04f), 0.002f), 0.004f);
                forma = Unir(forma, Caja(d - new Vector3(0.034f, -0.045f, 0.108f), new Vector3(0.0085f, 0.016f, 0.009f), 0.003f), 0.004f);
                return (forma + Desgaste(p)) * 0.85f;
            }

            // Cristales de seis caras acabados en punta.
            Pieza Cristales(string nombre, float paso, params (Vector3 pie, Vector3 hacia, float largo, float radio)[] todos)
            {
                float Forma(Vector3 p, out float altura)
                {
                    var (mejor, u) = (float.MaxValue, 0f);
                    foreach (var (pie, hacia, largo, radio) in todos)
                    {
                        var eje = hacia.normalized;
                        var q = p - pie;
                        var y = Vector3.Dot(q, eje);
                        var lado = Vector3.Cross(eje, Vector3.forward).normalized;
                        var (x, z) = (Mathf.Abs(Vector3.Dot(q, lado)), Mathf.Abs(Vector3.Dot(q, Vector3.Cross(eje, lado))));
                        var ancho = radio * Mathf.Min(1f, (largo - y) / (largo * 0.32f));
                        var d = Mathf.Max(Mathf.Max(x * 0.866f + z * 0.5f, z) - ancho, -0.02f - y) * 0.85f;
                        if (d < mejor)
                            (mejor, u) = (d, Mathf.Clamp01(y / largo));
                    }
                    altura = u;
                    return mejor;
                }
                var puntas = todos.SelectMany(t => new[] { t.pie, t.pie + t.hacia.normalized * t.largo }).ToArray();
                var aire = Vector3.one * (todos.Max(t => t.radio) + 0.012f);
                return new Pieza
                {
                    nombre = nombre, paso = paso, desde = puntas.Aggregate(Vector3.Min) - aire, hasta = puntas.Aggregate(Vector3.Max) + aire, forma = p => Forma(p, out _),
                    pintura = p =>
                    {
                        Forma(p, out var u);
                        var dentro = Mathf.Abs(Ruido(p * 32f) - 0.5f) < 0.045f ? 0.35f : 0f;
                        return new Pintura(Color.Lerp(new Color(0.55f, 0.16f, 0.02f), new Color(1f, 0.78f, 0.3f), u * 0.9f + dentro), 0.94f, 0f, Grano.Liso, 0.22f + 0.6f * u + dentro);
                    }
                };
            }

            Pieza Rocas(string nombre, float paso, int signo, Vector3 dibujo, float tamano, bool derecha, params (Vector3 centro, Vector3 radios, int semilla)[] todas)
            {
                Vector3 Lado(Vector3 p) => new(derecha ? p.x : -p.x, p.y, p.z);
                var piedras = todas.Select(t => Pedrusco(t.centro, t.radios, t.semilla)).ToArray();
                float Forma(Vector3 q) => piedras.Min(f => f(q)) + Desgaste(q);
                var (minimo, maximo) = (todas.Select(t => t.centro - t.radios).Aggregate(Vector3.Min), todas.Select(t => t.centro + t.radios).Aggregate(Vector3.Max));
                var ancho = Mathf.Max(Mathf.Abs(minimo.x), Mathf.Abs(maximo.x));
                return new Pieza
                {
                    nombre = nombre, paso = paso, desde = new Vector3(-ancho, minimo.y, minimo.z) - Vector3.one * 0.01f, hasta = new Vector3(ancho, maximo.y, maximo.z) + Vector3.one * 0.01f,
                    forma = p => Forma(Lado(p)) * 0.85f,
                    pintura = p =>
                    {
                        var q = Lado(p);
                        return signo >= 0 && q.z > 0.02f && Signo((p.x - (derecha ? dibujo.x : -dibujo.x)) / tamano, (q.y - dibujo.y) / tamano, signo, 0.17f) ? luz : Piedra(q, Forma);
                    }
                };
            }

            return new Operador
            {
                clave = "golem",
                tela = new Color(0.34f, 0.33f, 0.28f), manchaClara = new Color(0.52f, 0.49f, 0.41f), manchaOscura = new Color(0.16f, 0.18f, 0.12f),
                chaleco = new Color(0.24f, 0.22f, 0.18f), correaje = new Color(0.2f, 0.14f, 0.08f), guantes = new Color(0.3f, 0.28f, 0.25f),
                borde = new Color(1f, 0.75f, 0.3f), giro = -12f, inclinacion = 6f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Piedra", paso = 0.0017f, desde = new Vector3(-0.13f, -0.15f, -0.125f), hasta = new Vector3(0.13f, 0.155f, 0.15f), forma = Cabeza,
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                if (p.z > 0.06f && Bola(Girar(d - new Vector3(0.0415f, 0.014f, 0.1f), 0f, 22f, -8f), new Vector3(0.028f, 0.0155f, 0.035f)) < 0f)
                                    return new Pintura(new Color(0.06f, 0.035f, 0.01f), 0.4f);
                                // Un signo en la frente y surcos de luz que bajan por las mejillas
                                if (p.z > 0.03f && Signo(p.x / 0.021f, (p.y - 0.093f) / 0.021f, 4, 0.17f))
                                    return luz;
                                if (p.z > 0.03f && d.x > 0.05f && Mathf.Abs(d.x - 0.071f - 0.006f * Mathf.Sign(Mathf.Sin(p.y * 190f))) < 0.0027f && p.y < -0.035f && p.y > -0.115f)
                                    return luz;
                                return Piedra(p, Cabeza, 0.75f);
                            }
                        },
                        Ojos(new Vector3(0.0405f, 0.014f, 0.0855f), new Vector3(0.0205f, 0.0088f, 0.012f), -8f, ambar),
                        Cristales("Corona", 0.0017f, (new Vector3(-0.05f, 0.11f, -0.03f), new Vector3(-0.34f, 1f, -0.1f), 0.115f, 0.017f), (new Vector3(-0.012f, 0.12f, -0.035f), new Vector3(0.03f, 1f, -0.12f), 0.165f, 0.0215f),
                            (new Vector3(0.036f, 0.115f, -0.02f), new Vector3(0.36f, 1f, -0.05f), 0.12f, 0.0165f), (new Vector3(0.074f, 0.09f, -0.045f), new Vector3(0.85f, 1f, -0.2f), 0.085f, 0.0135f), (new Vector3(-0.08f, 0.085f, -0.05f), new Vector3(-0.95f, 1f, -0.2f), 0.075f, 0.013f))
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, new Color(0.12f, 0.11f, 0.1f)),
                        Gola(c, Piedra),
                        Rocas("Espalda", 0.0032f, -1, default, 1f, true,
                            (c.pecho + new Vector3(-0.17f, 0.13f, -0.2f), new Vector3(0.15f, 0.16f, 0.11f), 11), (c.pecho + new Vector3(0.18f, 0.15f, -0.2f), new Vector3(0.16f, 0.17f, 0.11f), 23),
                            (c.pecho + new Vector3(0f, 0.02f, -0.22f), new Vector3(0.19f, 0.2f, 0.12f), 37), (c.pecho + new Vector3(0.02f, 0.21f, -0.21f), new Vector3(0.13f, 0.1f, 0.1f), 41)),
                        Cristales("Cristales", 0.0027f, (c.pecho + new Vector3(-0.06f, 0.22f, -0.23f), new Vector3(-0.3f, 1f, -0.12f), 0.44f, 0.043f), (c.pecho + new Vector3(0.11f, 0.22f, -0.23f), new Vector3(0.38f, 1f, -0.1f), 0.38f, 0.039f),
                            (c.pecho + new Vector3(-0.17f, 0.2f, -0.21f), new Vector3(-0.72f, 1f, -0.1f), 0.33f, 0.035f), (c.pecho + new Vector3(0.21f, 0.2f, -0.21f), new Vector3(0.88f, 1f, -0.1f), 0.29f, 0.033f),
                            (c.pecho + new Vector3(-0.24f, 0.12f, -0.21f), new Vector3(-1f, 0.55f, -0.1f), 0.24f, 0.028f), (c.pecho + new Vector3(0.27f, 0.12f, -0.2f), new Vector3(1f, 0.45f, -0.1f), 0.22f, 0.027f)),
                        // Musgo que cuelga de la espalda
                        Capa(c.cuello, 0.2f, 0.27f, 0.66f, p => Pelo(Color.Lerp(musgo * 0.45f, musgo * 1.45f, Mathf.Clamp01(Mechones(p, 1.4f) + 0.4f))), 0.016f),
                        Radio(c, ambar),
                        // Losas con un signo cada una, colgadas de cuerdas
                        Faldon(c, 0.094f, 0.088f, 0.41f, 0.02f, (x, y) =>
                        {
                            var fila = Mathf.Floor(y * 3f);
                            var v = Mathf.Repeat(y * 3f, 1f);
                            if (v < 0.07f || Mathf.Abs(x) > 0.95f)
                                return new Pintura(new Color(0.09f, 0.06f, 0.035f), 0.2f, 0f, Grano.Tela);
                            if (Signo(x / 0.42f, (0.53f - v) / 0.32f, (int)fila + 1, 0.16f))
                                return luz;
                            var orilla = v < 0.12f || v > 0.95f || Mathf.Abs(x) > 0.89f;
                            return new Pintura(Color.Lerp(oscura, clara, 0.35f + 0.6f * Ruido(new Vector3(x * 9f, y * 26f, 2f))) * (orilla ? 0.6f : 1f), 0.24f, 0f, Grano.Hueso);
                        })
                    }),
                    // Un hombro más grande que el otro
                    (EnHombro(c, true), new[] { Rocas("Hombro", 0.0024f, 2, new Vector3(0.045f, 0.012f, 0f), 0.034f, true, (new Vector3(0.035f, 0.02f, 0f), new Vector3(0.135f, 0.115f, 0.13f), 3),
                        (new Vector3(0.09f, -0.075f, 0.015f), new Vector3(0.082f, 0.07f, 0.092f), 8), (new Vector3(0.012f, 0.1f, -0.02f), new Vector3(0.085f, 0.06f, 0.08f), 15), (new Vector3(0.085f, -0.145f, 0.01f), new Vector3(0.058f, 0.05f, 0.07f), 19)) }),
                    (EnHombro(c, false), new[] { Rocas("Hombro", 0.0024f, 0, new Vector3(0.04f, 0.004f, 0f), 0.029f, false, (new Vector3(0.03f, 0.008f, 0f), new Vector3(0.115f, 0.1f, 0.115f), 5),
                        (new Vector3(0.08f, -0.075f, 0.012f), new Vector3(0.072f, 0.062f, 0.082f), 29), (new Vector3(0.078f, -0.14f, 0.005f), new Vector3(0.052f, 0.045f, 0.064f), 31)) })
                }.Concat(Corazas(c, new Pintura(clara * 0.85f, 0.26f, 0f, Grano.Hueso), new Pintura(oscura, 0.24f, 0f, Grano.Hueso), p => p.z > 0f && Signo(p.x / 0.02f, (Mathf.Repeat(p.y + 0.02f, 0.085f) - 0.0425f) / 0.026f, Mathf.FloorToInt((p.y + 0.02f) / 0.085f) + 9, 0.17f), luz))
                    .Append(Cinturon(c, new Color(0.21f, 0.14f, 0.08f), new Pintura(clara, 0.26f, 0f, Grano.Hueso), p =>
                    {
                        // Losa de seis lados
                        var (x, y) = (Mathf.Abs(p.x), Mathf.Abs(p.y));
                        var losa = Mathf.Max(Mathf.Max(x * 0.866f + y * 0.5f, y) - 0.043f, Mathf.Abs(p.z) - 0.011f);
                        return Unir(losa, Mathf.Max(Mathf.Abs(Mathf.Max(x * 0.866f + y * 0.5f, y) - 0.036f) - 0.004f, Mathf.Abs(p.z - 0.006f) - 0.011f), 0.003f);
                    }, luz))
            };
        }

        /// <summary>Collar de bloques de piedra alrededor del cuello.</summary>
        static Pieza Gola(Cuerpo c, Func<Vector3, Func<Vector3, float>, float, Pintura> piedra)
        {
            var centro = c.cuello + new Vector3(0f, -0.045f, 0.004f);
            float Forma(Vector3 p)
            {
                var q = p - centro;
                q.y += 0.24f * Mathf.Max(q.z, 0f);
                q.x *= 0.82f;
                const float salto = 36f;
                var k = Mathf.Round(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg / salto);
                var r = Girar(q, 0f, k * salto, 0f) - new Vector3(0f, 0.006f * (k % 2), 0.132f);
                return Caja(Girar(r, -16f, 0f, 5f * (k % 3 - 1f)), new Vector3(0.0385f, 0.036f + 0.006f * (k % 2), 0.027f), 0.008f) + (Ruido(p * 30f) - 0.5f) * 0.007f;
            }
            return new Pieza
            {
                nombre = "Gola", paso = 0.002f, desde = centro + new Vector3(-0.21f, -0.1f, -0.18f), hasta = centro + new Vector3(0.21f, 0.07f, 0.18f), forma = p => Forma(p) * 0.8f, pintura = p => piedra(p, Forma, 0.8f)
            };
        }
    }
}
