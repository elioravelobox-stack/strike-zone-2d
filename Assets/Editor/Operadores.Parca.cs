using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Parca: calavera bajo una capucha rota, costillas por armadura y una guadaña a la espalda.</summary>
    public static partial class Operadores
    {
        static Operador Parca()
        {
            var hueso = new Color(0.86f, 0.8f, 0.68f);
            var sombra = new Color(0.028f, 0.026f, 0.035f);
            var acero = new Color(0.16f, 0.16f, 0.19f);
            var alma = new Color(0.62f, 0.22f, 1f);
            Pintura Hueso(Vector3 p) => new(hueso * (0.78f + 0.4f * Ruido(p * 28f)), 0.5f, 0f, Grano.Hueso);
            Pintura Brillo(float luz) => new(alma, 0.4f, 0f, Grano.Liso, luz);

            float Cuenca(Vector3 d) => Bola(Girar(d - new Vector3(0.0345f, 0.006f, 0.09f), 0f, 18f, -10f), new Vector3(0.0245f, 0.0205f, 0.036f));
            float Craneo(Vector3 p)
            {
                var d = Doblar(p);
                var forma = Bola(p - new Vector3(0f, 0.038f, -0.008f), new Vector3(0.084f, 0.088f, 0.1f));
                forma = Unir(forma, Bola(p - new Vector3(0f, -0.012f, 0.042f), new Vector3(0.056f, 0.056f, 0.05f)), 0.03f);
                forma = Unir(forma, Tubo(d, new Vector3(0.04f, -0.024f, 0.082f), new Vector3(0.08f, -0.012f, 0.025f), 0.014f, 0.0095f), 0.014f);
                forma = Unir(forma, Curva(d, new[] { new Vector3(0.004f, 0.026f, 0.094f), new Vector3(0.034f, 0.036f, 0.091f), new Vector3(0.07f, 0.026f, 0.06f) }, 0.0125f, 0.0095f, out _), 0.012f);
                // Maxilar y mandíbula
                var boca = Bola(p - new Vector3(0f, -0.056f, 0.056f), new Vector3(0.038f, 0.034f, 0.04f));
                forma = Unir(forma, boca, 0.014f);
                var quijada = Curva(d, new[] { new Vector3(0.072f, -0.03f, 0.018f), new Vector3(0.066f, -0.082f, 0.034f), new Vector3(0.034f, -0.109f, 0.074f), new Vector3(0f, -0.112f, 0.086f) }, 0.0125f, 0.0165f, out _);
                forma = Unir(forma, quijada, 0.012f);
                forma = Quitar(forma, Cuenca(d), 0.006f);
                forma = Quitar(forma, Tubo(d, new Vector3(0.002f, -0.008f, 0.108f), new Vector3(0.0085f, -0.028f, 0.104f), 0.0045f, 0.0085f), 0.004f);
                forma = Quitar(forma, Bola(d - new Vector3(0.066f, -0.05f, 0.052f), new Vector3(0.014f, 0.026f, 0.03f)), 0.01f);
                // Dientes
                if (p.z > 0.05f)
                {
                    var fila = Mathf.Abs(p.y + 0.0645f + d.x * d.x * 3f);
                    var hueco = Mathf.Abs(Mathf.Repeat(d.x / 0.0095f, 1f) - 0.5f) * 0.0095f;
                    var entre = Mathf.Clamp01(1f - (0.00475f - hueco) / 0.0013f) * Mathf.Clamp01((0.017f - fila) * 300f);
                    forma += (entre * 0.0036f + Mathf.Clamp01(1f - fila / 0.0019f) * 0.0055f) * Mathf.Clamp01((0.046f - d.x) * 200f);
                }
                // Una grieta que baja por la frente hasta el ojo
                var grieta = Mathf.Abs(p.x - 0.03f - 0.012f * Mathf.Sin(p.y * 95f) - 0.004f * Mathf.Sin(p.y * 260f));
                if (p.y > 0.03f && p.y < 0.115f && p.z > 0f)
                    forma += 0.004f * Mathf.Clamp01(1f - grieta / 0.0018f);
                return forma * 0.85f;
            }

            float Capucha(Vector3 p)
            {
                var arruga = Mathf.Sin(p.y * 48f + p.z * 26f + Mathf.Sin(p.x * 26f) * 1.4f) * 0.003f;
                var forma = Bola(p - new Vector3(0f, 0.028f, -0.02f), new Vector3(0.126f, 0.148f, 0.14f));
                // El pico cae un poco hacia atrás.
                forma = Unir(forma, Tubo(p, new Vector3(0f, 0.13f, -0.03f), new Vector3(0f, 0.205f, -0.085f), 0.062f, 0.012f), 0.05f);
                forma = Unir(forma, Tubo(p, new Vector3(0f, -0.07f, -0.035f), new Vector3(0f, -0.215f, -0.03f), 0.105f, 0.185f), 0.06f);
                forma = Mathf.Abs(forma + arruga) - 0.0065f;
                // Abertura para la cara, más ancha abajo
                var hueco = Bola(p - new Vector3(0f, -0.035f, 0.13f), new Vector3(0.083f + 0.1f * Mathf.Max(-p.y - 0.06f, 0f), 0.137f, 0.115f));
                var roto = (Ruido(new Vector3(p.x * 55f, p.y * 55f, 2f)) - 0.5f) * 0.012f;
                return Quitar(forma, hueco + roto, 0.004f) * 0.8f;
            }

            return new Operador
            {
                clave = "parca",
                tela = new Color(0.085f, 0.08f, 0.1f), manchaClara = new Color(0.2f, 0.18f, 0.25f), manchaOscura = new Color(0.025f, 0.023f, 0.032f),
                chaleco = new Color(0.07f, 0.065f, 0.08f), correaje = new Color(0.06f, 0.05f, 0.06f), guantes = new Color(0.04f, 0.038f, 0.045f),
                borde = new Color(0.55f, 0.25f, 1f), giro = -10f, inclinacion = 9f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Calavera", paso = 0.0015f, desde = new Vector3(-0.1f, -0.14f, -0.12f), hasta = new Vector3(0.1f, 0.14f, 0.125f), forma = Craneo,
                            pintura = p => Cuenca(Doblar(p)) < 0.0015f ? new Pintura(new Color(0.035f, 0.02f, 0.05f), 0.3f)
                                : p.z > 0.05f && Mathf.Abs(p.y + 0.0645f) < 0.016f && Mathf.Abs(p.x) < 0.04f ? new Pintura(hueso * 1.06f, 0.65f, 0f, Grano.Hueso) : Hueso(p)
                        },
                        Ojos(new Vector3(0.0335f, 0.005f, 0.071f), new Vector3(0.0125f, 0.0105f, 0.012f), 0f, alma),
                        new Pieza
                        {
                            nombre = "Capucha", paso = 0.0021f, desde = new Vector3(-0.24f, -0.225f, -0.24f), hasta = new Vector3(0.24f, 0.235f, 0.2f), forma = Capucha,
                            pintura = p => Pano(sombra * (0.8f + 0.7f * Ruido(p * 20f)))
                        }
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, sombra),
                        Capa(c.cuello, 0.25f, 0.43f, 1.32f, p =>
                        {
                            // El borde se deshace en brasas violetas.
                            var abajo = Mathf.Clamp01((c.cuello.y - 1.02f - p.y) * 3.2f);
                            var brasa = Ruido(new Vector3(p.x * 42f, p.y * 16f, 5f)) * 0.7f + Ruido(p * 95f) * 0.3f;
                            return brasa < abajo * 0.5f ? new Pintura(alma * (0.4f + 0.6f * abajo), 0.3f, 0f, Grano.Liso, 0.5f * abajo) : Pano(sombra * (0.8f + 0.6f * brasa));
                        }),
                        Costillas(c, Hueso),
                        Guadana(c, Metal(acero, 0.7f), Brillo(1f), new Pintura(new Color(0.13f, 0.085f, 0.07f), 0.4f, 0f, Grano.Hueso), Hueso),
                        Radio(c, alma),
                        Faldon(c, 0.09f, 0.07f, 0.44f, 0.07f, (x, y) =>
                        {
                            // Reloj de arena
                            var (lado, alto) = (Mathf.Abs(x) * 0.085f, (y - 0.42f) * 0.44f);
                            var medio = Mathf.Abs(alto);
                            if (Mathf.Abs(medio - 0.058f) < 0.0055f && lado < 0.045f)
                                return Metal(new Color(0.7f, 0.66f, 0.72f), 0.7f);
                            if (medio < 0.054f && Mathf.Abs(lado - 0.0035f - medio * 0.62f) < 0.0032f)
                                return Metal(new Color(0.7f, 0.66f, 0.72f), 0.7f);
                            var arena = alto > 0f ? medio > 0.024f : medio < 0.03f;
                            if (medio < 0.052f && lado < medio * 0.62f && arena || lado < 0.0016f && medio < 0.03f)
                                return Brillo(1f);
                            return Mathf.Abs(x) > 0.9f ? Metal(acero, 0.6f) : Pano(sombra * (0.8f + 0.9f * Ruido(new Vector3(x * 6f, y * 24f, 3f))));
                        })
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 1.08f, 3, Metal(acero, 0.66f), Hueso(Vector3.one), Garras) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 1.08f, 3, Metal(acero, 0.66f), Hueso(Vector3.one), Garras) })
                }.Concat(Corazas(c, Metal(acero, 0.66f), Hueso(Vector3.one), p =>
                    {
                        // Un hueso dibujado a lo largo de cada placa
                        var punta = Mathf.Min(Mathf.Abs(p.y + 0.12f), Mathf.Abs(p.y + 0.235f));
                        return p.z > 0f && p.y < -0.115f && p.y > -0.245f && Mathf.Abs(p.x) < 0.0062f + 0.0085f * Mathf.Clamp01(1f - punta / 0.024f);
                    }, new Pintura(hueso, 0.45f, 0f, Grano.Hueso)))
                    .Append(Cinturon(c, new Color(0.09f, 0.08f, 0.09f), new Pintura(hueso, 0.5f, 0f, Grano.Hueso), p =>
                    {
                        // Calavera pequeña
                        var d = Doblar(p);
                        var forma = Unir(Bola(p - new Vector3(0f, 0.01f, 0f), new Vector3(0.036f, 0.034f, 0.02f)), Caja(p - new Vector3(0f, -0.024f, 0.003f), new Vector3(0.019f, 0.017f, 0.0135f), 0.006f), 0.012f);
                        forma = Quitar(forma, Bola(d - new Vector3(0.0145f, 0.006f, 0.019f), new Vector3(0.0095f, 0.0088f, 0.012f)), 0.002f);
                        forma = Quitar(forma, Bola(p - new Vector3(0f, -0.0115f, 0.019f), new Vector3(0.004f, 0.006f, 0.009f)), 0.002f);
                        return forma + 0.002f * Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(d.x / 0.0085f, 1f) - 0.5f) * 6f) * (p.y < -0.024f ? 1f : 0f);
                    }))
            };
        }

        static float Garras(Vector3 p)
        {
            var d = float.MaxValue;
            foreach (var z in new[] { -0.045f, 0f, 0.045f })
                d = Mathf.Min(d, Curva(p, new[] { new Vector3(0.055f, 0.045f, z), new Vector3(0.1f, 0.08f, z * 1.25f), new Vector3(0.105f, 0.14f - Mathf.Abs(z) * 0.5f, z * 1.4f) }, 0.0135f, 0.0014f, out _));
            return d;
        }

        /// <summary>Costillas de hueso sobre el chaleco: entre ellas se sigue viendo su color.</summary>
        static Pieza Costillas(Cuerpo c, System.Func<Vector3, Pintura> hueso)
        {
            var centro = c.cuello.x;
            var arriba = c.cuello.y - 0.115f;
            return new Pieza
            {
                nombre = "Costillas", paso = 0.0019f, desde = new Vector3(centro - 0.16f, arriba - 0.24f, 0.02f), hasta = new Vector3(centro + 0.16f, arriba + 0.05f, 0.3f),
                forma = p =>
                {
                    var x = Mathf.Abs(p.x - centro);
                    var fondo = p.z - c.relieve.Pecho(p.x, p.y) - 0.007f;
                    // Cada una sale del centro, sube un poco y cae hacia el costado.
                    var y = p.y - arriba - 0.5f * x + 5.2f * x * x;
                    var n = Mathf.Clamp(Mathf.Round(-y / 0.044f), 0f, 4f);
                    var largo = 0.128f - 0.011f * n;
                    var costilla = new Vector3(Mathf.Max(x - largo, 0f), y + n * 0.044f, fondo).magnitude - Mathf.Lerp(0.0098f, 0.0062f, x / largo);
                    var esternon = new Vector2(Mathf.Max(x - 0.006f, 0f), fondo).magnitude - 0.0085f - 0.0025f * Mathf.Cos((p.y - arriba) * 142f);
                    esternon = Mathf.Max(esternon, Mathf.Max(p.y - arriba - 0.022f, arriba - 0.195f - p.y));
                    return Unir(costilla, esternon, 0.009f) * 0.62f;
                },
                pintura = hueso
            };
        }

        /// <summary>Guadaña cruzada a la espalda, con el filo encendido por encima de la cabeza.</summary>
        static Pieza Guadana(Cuerpo c, Pintura hoja, Pintura filo, Pintura palo, System.Func<Vector3, Pintura> hueso)
        {
            var (pie, punta) = (new Vector3(-0.4f, 0.62f, -0.31f), new Vector3(0.36f, 2.02f, -0.25f));
            var curva = Suave(26, punta + new Vector3(0.035f, 0.005f, 0f), new Vector3(0.2f, 2.17f, -0.25f), new Vector3(-0.22f, 2.21f, -0.24f), new Vector3(-0.56f, 1.72f, -0.22f));
            float Hoja(Vector3 p, out float ancho)
            {
                Curva(p, curva, 0f, 0f, out var u);
                var t = Mathf.Min((int)(u * 26f), 25);
                var eje = (curva[t + 1] - curva[t]).normalized;
                var q = p - Vector3.Lerp(curva[t], curva[t + 1], u * 26f - t);
                // Hacia abajo queda el filo.
                var baja = Vector3.Dot(q, Vector3.Cross(eje, Vector3.forward).normalized);
                if (Vector3.Cross(eje, Vector3.forward).y > 0f)
                    baja = -baja;
                var medida = 0.105f * Mathf.Pow(Mathf.Clamp01(1f - u), 0.6f) * Mathf.Clamp01(0.55f + u * 5f) + 0.002f;
                ancho = baja / medida;
                var grueso = Mathf.Lerp(0.0075f, 0.0012f, Mathf.Clamp01(ancho));
                return Mathf.Max(Mathf.Abs(q.z) - grueso, Mathf.Max(-baja - 0.004f, Mathf.Max(baja - medida, Mathf.Abs(Vector3.Dot(q, eje)) - 0.004f)));
            }
            float Palo(Vector3 p) => Tubo(p, pie, punta, 0.0135f, 0.0155f) + 0.0016f * Mathf.Sin(p.y * 70f + Mathf.Sin(p.y * 23f) * 2f);
            float Remate(Vector3 p)
            {
                // Vértebras que atan la hoja al palo
                var eje = (punta - pie).normalized;
                var d = Bola(p - punta - eje * 0.012f, new Vector3(0.032f, 0.032f, 0.027f));
                for (var i = 1; i < 4; i++)
                    d = Mathf.Min(d, Bola(p - punta + eje * (0.036f * i), new Vector3(0.026f, 0.0165f, 0.024f)));
                return d;
            }
            return new Pieza
            {
                nombre = "Guadana", paso = 0.0021f, desde = new Vector3(-0.6f, 0.58f, -0.36f), hasta = new Vector3(0.43f, 2.2f, -0.17f),
                forma = p => Mathf.Min(Hoja(p, out _), Mathf.Min(Palo(p), Remate(p))) * 0.7f,
                pintura = p =>
                {
                    var (acero, madera, vertebra) = (Hoja(p, out var ancho), Palo(p), Remate(p));
                    if (vertebra < acero && vertebra < madera)
                        return hueso(p);
                    return madera < acero ? palo : ancho > 0.8f ? filo : hoja;
                }
            };
        }
    }
}
