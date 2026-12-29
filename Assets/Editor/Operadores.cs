using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>Uniforme y piezas de un personaje. Se piden con el cuerpo ya en su postura.</summary>
    public sealed class Operador
    {
        /// <summary>La misma de CatalogoPersonajes.</summary>
        public string clave;
        public Color tela, manchaClara, manchaOscura, chaleco, correaje, guantes;
        public Color borde;
        /// <summary>Hacia dónde mira la cabeza: grados a un lado y hacia abajo.</summary>
        public float giro, inclinacion;
        public Func<Cuerpo, IEnumerable<(Marco marco, Pieza[] piezas)>> vestir;
    }

    /// <summary>
    /// Dónde está cada parte del cuerpo. Todo se mide con el personaje mirando hacia +z, con el suelo en y = 0 y
    /// la derecha del personaje en +x.
    /// </summary>
    public sealed class Cuerpo
    {
        public Vector3 cabeza, cuello, pecho, cadera;
        public Vector3 hombroDerecho, hombroIzquierdo, codoDerecho, codoIzquierdo;
        public Quaternion mirada;
        public Miembro brazoDerecho, brazoIzquierdo, piernaDerecha, piernaIzquierda;
        public Marco cinturon;
        /// <summary>Medio ancho y medio fondo a la altura del cinturón.</summary>
        public Vector2 cintura;
        public Relieve relieve;
    }

    /// <summary>Del codo a la muñeca o de la rodilla al tobillo: baja por -y desde su marco y mira hacia +z.</summary>
    public sealed class Miembro
    {
        public Marco marco;
        public float largo, radio;
    }

    /// <summary>Hasta dónde sobresale el cuerpo por delante en cada punto, para apoyar cosas encima.</summary>
    public sealed class Relieve
    {
        const float Paso = 0.005f;
        const int Ancho = 161;
        const int Alto = 331;
        readonly float[,] pecho = new float[Ancho, Alto];
        readonly float[,] lleno;

        /// <param name="puntos">Los triángulos del cuerpo, de tres en tres.</param>
        public Relieve(Vector3[] puntos)
        {
            for (var i = 0; i + 2 < puntos.Length; i += 3)
            {
                var (a, b, c) = (puntos[i], puntos[i + 1], puntos[i + 2]);
                var area = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                if (Mathf.Abs(area) < 1e-9f)
                    continue;
                var (min, max) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
                for (var y = Mathf.Max(Mathf.CeilToInt(min.y / Paso), 0); y <= max.y / Paso && y < Alto; y++)
                for (var x = Mathf.Max(Mathf.CeilToInt(min.x / Paso) + Ancho / 2, 0); x <= max.x / Paso + Ancho / 2 && x < Ancho; x++)
                {
                    var (px, py) = ((x - Ancho / 2) * Paso, y * Paso);
                    var u = ((px - a.x) * (c.y - a.y) - (c.x - a.x) * (py - a.y)) / area;
                    var v = ((b.x - a.x) * (py - a.y) - (px - a.x) * (b.y - a.y)) / area;
                    if (u >= 0f && v >= 0f && u + v <= 1f)
                        pecho[x, y] = Mathf.Max(pecho[x, y], a.z + (b.z - a.z) * u + (c.z - a.z) * v);
                }
            }
            lleno = (float[,])pecho.Clone();
            Suavizar(pecho, 3);
        }

        public float Pecho(float x, float y) => Leer(pecho, x, y);

        /// <summary>
        /// Por dónde cae una tela colgada a cierta altura: recta desde lo que más sobresale. Devuelve su profundidad según
        /// los metros que baja.
        /// </summary>
        public Func<float, float> Caida(float centro, float ancho, float arriba, float largo)
        {
            var filas = new float[Mathf.CeilToInt(largo / Paso) + 12];
            var fondo = 0f;
            for (var i = 0; i < filas.Length; i++)
            {
                for (var x = -ancho; x <= ancho; x += Paso)
                    fondo = Mathf.Max(fondo, Leer(lleno, centro + x, arriba - i * Paso));
                filas[i] = fondo;
            }
            var suaves = filas.Select((_, i) => Enumerable.Range(i - 9, 19).Average(k => filas[Mathf.Clamp(k, 0, filas.Length - 1)])).ToArray();
            return baja =>
            {
                var a = Mathf.Clamp(baja / Paso, 0f, suaves.Length - 1.001f);
                return Mathf.Lerp(suaves[(int)a], suaves[(int)a + 1], a - (int)a);
            };
        }

        static float Leer(float[,] mapa, float x, float y)
        {
            var (a, b) = (Mathf.Clamp(x / Paso + Ancho / 2, 0f, Ancho - 1.001f), Mathf.Clamp(y / Paso, 0f, Alto - 1.001f));
            var (i, j) = ((int)a, (int)b);
            return Mathf.Lerp(Mathf.Lerp(mapa[i, j], mapa[i + 1, j], a - i), Mathf.Lerp(mapa[i, j + 1], mapa[i + 1, j + 1], a - i), b - j);
        }

        static void Suavizar(float[,] mapa, int radio)
        {
            for (var vuelta = 0; vuelta < 2; vuelta++)
            {
                var antes = (float[,])mapa.Clone();
                for (var x = 0; x < Ancho; x++)
                for (var y = 0; y < Alto; y++)
                {
                    var suma = 0f;
                    for (var k = -radio; k <= radio; k++)
                        suma += vuelta == 0 ? antes[Mathf.Clamp(x + k, 0, Ancho - 1), y] : antes[x, Mathf.Clamp(y + k, 0, Alto - 1)];
                    mapa[x, y] = suma / (radio * 2 + 1);
                }
            }
        }
    }

    /// <summary>Lugar y postura en que se coloca un grupo de piezas.</summary>
    public readonly struct Marco
    {
        public readonly Vector3 lugar;
        public readonly Quaternion giro;
        public Marco(Vector3 lugar, Quaternion giro) => (this.lugar, this.giro) = (lugar, giro);
    }

    /// <summary>
    /// Los personajes del juego. Son criaturas de leyenda con equipo militar, diseñadas para el juego y modeladas con las
    /// fórmulas de <see cref="Escultor"/>.
    /// </summary>
    public static partial class Operadores
    {
        static readonly Color Oro = new(0.95f, 0.66f, 0.24f);
        static readonly Color Acero = new(0.56f, 0.58f, 0.61f);
        static readonly Color Negro = new(0.035f, 0.036f, 0.04f);

        public static readonly Operador[] Todos = { Parca() };

        // --- Piezas que comparten varios ----------------------------------------

        static Pintura Metal(Color color, float brillo = 0.72f) => new(color, brillo, 1f, Grano.Metal);
        static Pintura Pano(Color color) => new(color, 0.16f, 0f, Grano.Tela);
        static Pintura Pelo(Color color) => new(color, 0.22f, 0f, Grano.Pelo);

        static float Mechones(Vector3 p, float largo) =>
            ((Ruido(new Vector3(p.x * 120f, p.y * 15f, p.z * 120f)) - 0.5f) * 0.75f + (Ruido(new Vector3(p.x * 215f, p.y * 26f, p.z * 215f)) - 0.5f) * 0.7f) * largo;

        static Marco EnHombro(Cuerpo c, bool derecho)
        {
            var (hombro, codo) = derecho ? (c.hombroDerecho, c.codoDerecho) : (c.hombroIzquierdo, c.codoIzquierdo);
            var arriba = (hombro - codo).normalized;
            // La hombrera cae menos que el brazo.
            arriba = Vector3.Slerp(arriba, Vector3.up, 0.35f);
            return new Marco(hombro, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, arriba), arriba));
        }

        /// <summary>Hombrera de láminas que se montan unas sobre otras.</summary>
        static Pieza Hombrera(bool derecha, float tamano, int laminas, Pintura cara, Pintura canto, Func<Vector3, float> adorno = null)
        {
            Vector3 Lado(Vector3 p) => new((derecha ? p.x : -p.x) / tamano, p.y / tamano, p.z / tamano);
            const float alto = 0.052f;
            float Lamina(Vector3 p, int i, out float filo)
            {
                var ancho = 0.088f + 0.004f * i;
                var centro = new Vector3(0.016f + 0.003f * i, -0.004f - alto * i * 0.82f, 0f);
                var q = p - centro;
                var cascaron = Mathf.Abs(Bola(q, new Vector3(ancho, 0.082f, ancho * 1.02f))) - 0.0042f;
                // Cada lámina es una franja del cascarón, solo por fuera del brazo.
                filo = q.y + 0.018f + 0.9f * q.x * 0.12f;
                var arriba = i == 0 ? -1f : q.y - 0.045f;
                return Mathf.Max(cascaron, Mathf.Max(-filo, Mathf.Max(arriba, -q.x - 0.045f)));
            }
            return new Pieza
            {
                nombre = "Hombrera",
                desde = new Vector3(-0.16f, -0.2f, -0.13f) * tamano,
                hasta = new Vector3(0.16f, 0.12f, 0.13f) * tamano,
                forma = p =>
                {
                    var q = Lado(p);
                    var d = float.MaxValue;
                    for (var i = 0; i < laminas; i++)
                        d = Mathf.Min(d, Lamina(q, i, out _));
                    if (adorno != null)
                        d = Unir(d, adorno(q), 0.006f);
                    return d * tamano * 0.85f;
                },
                pintura = p =>
                {
                    var q = Lado(p);
                    var (d, orilla) = (float.MaxValue, 1f);
                    for (var i = 0; i < laminas; i++)
                    {
                        var e = Lamina(q, i, out var filo);
                        if (e < d)
                            (d, orilla) = (e, filo);
                    }
                    return orilla < 0.011f || adorno != null && adorno(q) < d + 0.001f ? canto : cara;
                }
            };
        }

        /// <summary>Tela que cuelga por la espalda, con pliegues y el borde gastado.</summary>
        static Pieza Capa(Vector3 cuello, float anchoArriba, float anchoAbajo, float largo, Func<Vector3, Pintura> pintura, float pelo = 0f)
        {
            var arriba = cuello.y - 0.035f;
            float Bajada(Vector3 p) => Mathf.Clamp01((arriba - p.y) / largo);
            float Fondo(float x, float y)
            {
                var t = Bajada(new Vector3(x, y, 0f));
                var pliegue = (Mathf.Sin(x * 34f + Mathf.Sin(y * 4.3f) * 1.3f) * 0.021f + Mathf.Sin(x * 71f + y * 3f) * 0.006f) * Mathf.Sqrt(t);
                return cuello.z - 0.085f - 0.12f * t - 0.06f * t * t + pliegue + x * x * Mathf.Lerp(2.1f, 0.35f, t);
            }
            return new Pieza
            {
                nombre = "Capa",
                paso = 0.003f,
                desde = new Vector3(-anchoAbajo - 0.05f, arriba - largo - 0.03f, -0.5f),
                hasta = new Vector3(anchoAbajo + 0.05f, arriba + 0.04f, 0.12f),
                forma = p =>
                {
                    var ancho = Mathf.Lerp(anchoArriba, anchoAbajo, Mathf.Sqrt(Bajada(p)));
                    // En los pliegues la distancia se mide de lado, para que la tela tenga el mismo grueso en todas partes.
                    var fondo = Fondo(p.x, p.y);
                    var (dx, dy) = ((Fondo(p.x + 0.002f, p.y) - fondo) / 0.002f, (Fondo(p.x, p.y + 0.002f) - fondo) / 0.002f);
                    var tela = Mathf.Abs(p.z - fondo) / Mathf.Sqrt(1f + dx * dx + dy * dy) - 0.0055f;
                    if (pelo > 0f)
                        tela = (tela - pelo * (0.4f + Mechones(p, 1f))) * 0.7f;
                    var roto = (Ruido(new Vector3(p.x * 30f, 0f, 3f)) - 0.5f) * 0.05f + (Ruido(new Vector3(p.x * 110f, 0f, 8f)) - 0.5f) * 0.018f;
                    return Mathf.Max(tela, Mathf.Max(Mathf.Abs(p.x) - ancho - (Ruido(new Vector3(0f, p.y * 24f, 1f)) - 0.5f) * 0.02f,
                        Mathf.Max(p.y - arriba, arriba - largo + roto - p.y)));
                },
                pintura = pintura
            };
        }

        /// <summary>Tubo de tela entre la cabeza y el torso.</summary>
        static Pieza Cuello(Cuerpo c, Color color) => new()
        {
            nombre = "Cuello",
            desde = c.cuello + new Vector3(-0.11f, -0.1f, -0.11f),
            hasta = c.cuello + new Vector3(0.11f, 0.12f, 0.13f),
            forma = p => Tubo(p, c.cuello - Vector3.up * 0.06f, c.cabeza - Vector3.up * 0.03f, 0.074f, 0.062f)
                + Mathf.Sin(p.y * 260f + Mathf.Sin(p.x * 40f)) * 0.0016f,
            pintura = _ => Pano(color)
        };

        static Pieza Ojos(Vector3 lugar, Vector3 radios, float inclinado, Color color) => new()
        {
            nombre = "Ojos",
            paso = 0.0012f,
            desde = new Vector3(-0.11f, lugar.y - 0.04f, lugar.z - 0.04f),
            hasta = new Vector3(0.11f, lugar.y + 0.04f, lugar.z + 0.04f),
            forma = p => Bola(Girar(Doblar(p) - lugar, 0f, 28f, inclinado), radios),
            pintura = _ => new Pintura(color, 0.5f, 0f, Grano.Liso, 1f)
        };

        /// <summary>Placa curva con el borde de otro metal para la espinilla, con rodillera, o para el antebrazo.</summary>
        static Pieza Coraza(Miembro miembro, bool pierna, Pintura cara, Pintura canto, Func<Vector3, bool> dibujo = null, Pintura tinta = default)
        {
            var (arriba, abajo) = pierna ? (-0.115f, -miembro.largo * 0.80f) : (-0.055f, -miembro.largo * 0.88f);
            var radio = miembro.radio + 0.009f;
            float Radio(float y) => radio * Mathf.Lerp(1.07f, pierna ? 0.9f : 0.8f, Mathf.InverseLerp(arriba, abajo, y));
            float Placa(Vector3 p, out float orilla)
            {
                var angulo = Mathf.Abs(Mathf.Atan2(p.x, p.z));
                var plano = new Vector2(p.x, p.z).magnitude;
                // Una arista por delante, como la quilla de un barco.
                var r = Radio(p.y) + 0.009f * Mathf.Clamp01(1f - angulo * 1.6f);
                var tope = arriba + 0.035f * Mathf.Cos(angulo * 1.7f);
                orilla = Mathf.Min((1.75f - angulo) * r, Mathf.Min(tope - p.y, p.y - abajo + 0.02f * Mathf.Cos(angulo * 1.7f)));
                return Mathf.Max(Mathf.Abs(plano - r) - 0.0045f, -orilla);
            }
            float Rodilla(Vector3 p, out float orilla)
            {
                var q = p - new Vector3(0f, -0.005f, radio * 0.25f);
                var bola = Bola(q, new Vector3(radio * 1.02f, 0.085f, radio * 1.12f));
                orilla = Mathf.Min(q.z - radio * 0.34f, 0.063f - new Vector2(q.x * 0.95f, q.y).magnitude);
                var punta = Unir(Mathf.Abs(bola) - 0.005f, Bola(q - new Vector3(0f, 0.004f, radio * 1.1f), new Vector3(0.02f, 0.034f, 0.012f)), 0.012f);
                return Mathf.Max(punta, -orilla);
            }
            float Correa(Vector3 p)
            {
                var d = float.MaxValue;
                foreach (var t in new[] { 0.2f, 0.78f })
                {
                    var y = Mathf.Lerp(arriba, abajo, t);
                    d = Mathf.Min(d, Mathf.Max(Mathf.Abs(new Vector2(p.x, p.z).magnitude - Radio(y) + 0.003f) - 0.004f, Mathf.Abs(p.y - y) - 0.011f));
                }
                // Por detrás no se ven: la pierna es más estrecha que la placa.
                return Mathf.Max(d, (Mathf.Abs(Mathf.Atan2(p.x, p.z)) - 1.95f) * radio);
            }
            return new Pieza
            {
                nombre = pierna ? "Greba" : "Brazal",
                desde = new Vector3(-radio * 1.35f, abajo - 0.03f, -radio * 1.3f), hasta = new Vector3(radio * 1.35f, 0.09f, radio * 1.65f),
                forma = p => Mathf.Min(Mathf.Min(Placa(p, out _), Correa(p)), pierna ? Rodilla(p, out _) : 1f) * 0.85f,
                pintura = p =>
                {
                    var d = Placa(p, out var orilla);
                    if (pierna && Rodilla(p, out var otra) < d)
                        return otra < 0.009f ? canto : cara;
                    if (Correa(p) < d)
                        return new Pintura(new Color(0.05f, 0.045f, 0.04f), 0.35f, 0f, Grano.Tela);
                    return orilla < 0.009f ? canto : dibujo != null && dibujo(p) ? tinta : cara;
                }
            };
        }

        static IEnumerable<(Marco, Pieza[])> Corazas(Cuerpo c, Pintura cara, Pintura canto, Func<Vector3, bool> dibujo = null, Pintura tinta = default)
        {
            foreach (var pierna in new[] { c.piernaDerecha, c.piernaIzquierda })
                yield return (pierna.marco, new[] { Coraza(pierna, true, cara, canto, dibujo, tinta) });
            foreach (var brazo in new[] { c.brazoDerecho, c.brazoIzquierdo })
                yield return (brazo.marco, new[] { Coraza(brazo, false, cara, canto, dibujo, tinta) });
        }

        /// <summary>Cinturón táctico con hebilla, cargadores y dos granadas.</summary>
        static (Marco, Pieza[]) Cinturon(Cuerpo c, Color cuero, Pintura metal, Func<Vector3, float> hebilla, Pintura? centro = null)
        {
            var (rx, rz) = (c.cintura.x + 0.006f, c.cintura.y + 0.006f);
            Vector3 Borde(float grados) => new(Mathf.Sin(grados * Mathf.Deg2Rad) * rx, 0f, Mathf.Cos(grados * Mathf.Deg2Rad) * rz);
            Vector3 En(Vector3 p, float grados, float baja) => Girar(p - Borde(grados) + Vector3.up * baja, 0f, grados, 0f);
            float Banda(Vector3 p) => Mathf.Max(Mathf.Abs(Bola(new Vector3(p.x, 0f, p.z), new Vector3(rx, 1f, rz))) - 0.007f, Mathf.Abs(p.y) - 0.024f);
            float Bolsas(Vector3 p)
            {
                var d = float.MaxValue;
                foreach (var g in new[] { -98f, -62f, 58f, 92f })
                {
                    var q = En(p, g, 0.045f) - new Vector3(0f, 0f, 0.022f);
                    var saco = Caja(q, new Vector3(0.031f, 0.056f, 0.02f), 0.009f);
                    var tapa = Caja(q - new Vector3(0f, 0.036f, 0.003f), new Vector3(0.033f, 0.023f, 0.021f), 0.007f);
                    d = Mathf.Min(d, Mathf.Min(saco, tapa));
                }
                return d;
            }
            float Hierros(Vector3 p)
            {
                var d = float.MaxValue;
                foreach (var g in new[] { -98f, -62f, 58f, 92f })
                    d = Mathf.Min(d, Bola(En(p, g, 0.045f) - new Vector3(0f, 0.022f, 0.047f), new Vector3(0.006f, 0.006f, 0.004f)));
                foreach (var g in new[] { -34f, 33f })
                {
                    var q = En(p, g, 0.03f) - new Vector3(0f, 0f, 0.028f);
                    var granada = Bola(q, new Vector3(0.0215f, 0.029f, 0.0215f)) + 0.0012f * Mathf.Sin(q.y * 420f);
                    var cuello = Tubo(q, new Vector3(0f, 0.025f, 0f), new Vector3(0f, 0.043f, 0f), 0.009f, 0.007f);
                    var palanca = Tubo(q, new Vector3(0.008f, 0.043f, 0.004f), new Vector3(0.02f, 0.008f, 0.016f), 0.0035f, 0.003f);
                    d = Mathf.Min(d, Mathf.Min(granada, Mathf.Min(cuello, palanca)));
                }
                return d;
            }
            Vector3 EnHebilla(Vector3 p) => p - new Vector3(0f, 0f, rz + 0.03f);
            return (c.cinturon, new[]
            {
                new Pieza
                {
                    nombre = "Cinturon", desde = new Vector3(-rx - 0.06f, -0.13f, -rz - 0.05f), hasta = new Vector3(rx + 0.06f, 0.05f, rz + 0.06f),
                    forma = p => Mathf.Min(Banda(p), Bolsas(p)) * 0.8f,
                    pintura = p => new Pintura(cuero * (Bolsas(p) < Banda(p) ? 1f : 0.7f), 0.3f, 0f, Grano.Tela)
                },
                new Pieza
                {
                    nombre = "Hebilla", paso = 0.0016f, desde = new Vector3(-rx - 0.06f, -0.1f, -0.02f), hasta = new Vector3(rx + 0.06f, 0.07f, rz + 0.09f),
                    forma = p => Mathf.Min(Hierros(p), hebilla(EnHebilla(p))) * 0.85f,
                    pintura = p => Hierros(p) < hebilla(EnHebilla(p)) ? new Pintura(new Color(0.13f, 0.14f, 0.1f), 0.45f, 0.5f, Grano.Metal)
                        : centro != null && EnHebilla(p) is var q && new Vector2(q.x, q.y).magnitude < 0.017f && q.z > 0f ? centro.Value : metal
                }
            });
        }

        /// <summary>Paño que cuelga del cinturón por delante y se apoya en los muslos.</summary>
        static Pieza Faldon(Cuerpo c, float ancho, float anchoAbajo, float largo, float punta, Func<float, float, Pintura> pintura)
        {
            var centro = c.cinturon.lugar.x + (c.cinturon.giro * Vector3.forward).x * 0.05f;
            var arriba = c.cinturon.lugar.y - 0.028f;
            var caida = c.relieve.Caida(centro, ancho, arriba, largo + punta);
            float Fondo(float x, float y) => caida(arriba - y) + 0.019f - (x - centro) * (x - centro) * 0.4f
                + 0.0045f * Mathf.Sin((x - centro) * 85f + 1f + y * 3f) * Mathf.Clamp01((arriba - y) * 4f);
            return new Pieza
            {
                nombre = "Faldon", paso = 0.0022f,
                desde = new Vector3(centro - ancho - 0.05f, arriba - largo - punta - 0.02f, 0.02f), hasta = new Vector3(centro + ancho + 0.05f, arriba + 0.01f, 0.42f),
                forma = p =>
                {
                    var fondo = Fondo(p.x, p.y);
                    var (dx, dy) = ((Fondo(p.x + 0.002f, p.y) - fondo) / 0.002f, (Fondo(p.x, p.y + 0.002f) - fondo) / 0.002f);
                    var t = Mathf.Clamp01((arriba - p.y) / largo);
                    var x = Mathf.Abs(p.x - centro);
                    var medio = Mathf.Lerp(ancho, anchoAbajo, t);
                    return Mathf.Max(Mathf.Abs(p.z - fondo) / Mathf.Sqrt(1f + dx * dx + dy * dy) - 0.0045f,
                        Mathf.Max(x - medio, Mathf.Max(p.y - arriba, arriba - largo - punta * (1f - x / medio) - p.y))) * 0.85f;
                },
                pintura = p =>
                {
                    var t = Mathf.Clamp01((arriba - p.y) / largo);
                    return pintura((p.x - centro) / Mathf.Lerp(ancho, anchoAbajo, t), (arriba - p.y) / largo);
                }
            };
        }

        /// <summary>Radio con antena sujeta al chaleco.</summary>
        static Pieza Radio(Cuerpo c, Color luz)
        {
            var lugar = new Vector3(-0.104f, 1.325f, 0f);
            lugar.z = c.relieve.Pecho(lugar.x, lugar.y) + 0.016f;
            return new Pieza
            {
                nombre = "Radio", paso = 0.0017f, desde = lugar + new Vector3(-0.05f, -0.06f, -0.03f), hasta = lugar + new Vector3(0.05f, 0.2f, 0.04f),
                forma = p =>
                {
                    var q = p - lugar;
                    var caja = Caja(q, new Vector3(0.024f, 0.045f, 0.016f), 0.005f);
                    caja = Quitar(caja, Caja(q - new Vector3(0f, -0.012f, 0.017f), new Vector3(0.016f, 0.0015f + 0.018f * (Mathf.Sin(q.y * 900f) > 0f ? 1f : 0f), 0.002f), 0.0005f), 0.001f);
                    var antena = Mathf.Min(Tubo(q, new Vector3(-0.014f, 0.04f, 0f), new Vector3(-0.014f, 0.075f, 0f), 0.0065f, 0.0055f),
                        Tubo(q, new Vector3(-0.014f, 0.07f, 0f), new Vector3(-0.024f, 0.185f, -0.005f), 0.0036f, 0.0028f));
                    return Mathf.Min(caja, Mathf.Min(antena, Tubo(q, new Vector3(0.011f, 0.04f, 0f), new Vector3(0.011f, 0.056f, 0f), 0.006f, 0.006f)));
                },
                pintura = p => (p - lugar - new Vector3(0.011f, 0.03f, 0.016f)).magnitude < 0.0065f
                    ? new Pintura(luz, 0.5f, 0f, Grano.Liso, 1f) : new Pintura(new Color(0.045f, 0.047f, 0.05f), 0.42f)
            };
        }
    }
}
