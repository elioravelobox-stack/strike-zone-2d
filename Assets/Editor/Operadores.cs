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

        public static readonly Operador[] Todos = { Jaguar(), Kitsune(), Minotauro(), Anubis(), Valquiria(), Oni(), Kraken(), Parca(), Gorgona(), Golem(), Fenix() };

        /// <summary>Solo las placas de los antebrazos: el bulto que comparten todos por delante del arma.</summary>
        public static IEnumerable<(Marco, Pieza[])> Brazales(Cuerpo c) => new[] { c.brazoDerecho, c.brazoIzquierdo }
            .Select(brazo => (brazo.marco, new[] { Coraza(brazo, false, Metal(Acero), Metal(Acero)) }));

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

        /// <summary>Cuello de pelo grueso por encima de los hombros, más fino por delante.</summary>
        static Pieza CuelloDePelo(Vector3 cuello, float radio, float grosor, Color claro, Color oscuro, float delante = 0.6f) => new()
        {
            nombre = "Pelo",
            paso = 0.0024f,
            desde = cuello + new Vector3(-radio - grosor * 1.6f - 0.03f, -grosor * 1.9f - 0.06f, -radio - grosor * 1.6f),
            hasta = cuello + new Vector3(radio + grosor * 1.6f + 0.03f, grosor * 1.6f, radio + grosor * 1.6f),
            forma = p =>
            {
                var q = p - cuello;
                var frente = Mathf.SmoothStep(0f, 1f, (q.z / (new Vector2(q.x, q.z).magnitude + 0.01f) - 0.3f) * 1.8f);
                // Cae por delante y sube por la nuca.
                q.y += 0.035f + 0.2f * Mathf.Max(q.z, 0f) - 0.1f * Mathf.Max(-q.z, 0f);
                q.x *= 0.84f;
                q.y *= 0.8f;
                return (Aro(q, radio, grosor * Mathf.Lerp(1f, delante, frente)) - Mechones(p, 0.032f)) * 0.55f;
            },
            pintura = p => Pelo(Color.Lerp(oscuro, claro, Mathf.Clamp01(Mechones(p, 1.5f) + 0.45f + (p.y - cuello.y) * 4f)))
        };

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

        static float Disco(Vector3 p, float radio) => Unir(Bola(p, new Vector3(radio, radio, 0.013f)),
            Aro(new Vector3(p.x, p.z - 0.004f, p.y), radio * 0.86f, 0.0055f), 0.004f);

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

        /// <summary>Collar ancho apoyado en el pecho, hecho de filas de piedras entre hilos de metal.</summary>
        static Pieza Pectoral(Cuerpo c, float dentro, float fuera, Color hilo, params Color[] filas)
        {
            var centro = c.cuello + new Vector3(0f, -0.005f, 0f);
            float Lejos(Vector3 p) => new Vector2((p.x - centro.x) * 1.1f, (p.y - centro.y) * 0.95f).magnitude;
            void Sitio(Vector3 p, out float enFila, out int fila, out float enPiedra)
            {
                var u = Mathf.Clamp01((Lejos(p) - dentro) / (fuera - dentro)) * filas.Length;
                fila = Mathf.Min((int)u, filas.Length - 1);
                enFila = u - fila;
                var radio = dentro + (fila + 0.5f) * (fuera - dentro) / filas.Length;
                var piedras = Mathf.Round(radio * 6.28f / 0.0135f);
                enPiedra = Mathf.Repeat(Mathf.Atan2(p.x - centro.x, centro.y - p.y) / 6.28f * piedras + 0.5f, 1f);
            }
            return new Pieza
            {
                nombre = "Pectoral", paso = 0.0017f, desde = new Vector3(centro.x - fuera - 0.02f, centro.y - fuera * 1.06f - 0.03f, 0f), hasta = new Vector3(centro.x + fuera + 0.02f, centro.y + 0.015f, 0.3f),
                forma = p =>
                {
                    Sitio(p, out var u, out _, out var v);
                    var lejos = Lejos(p);
                    var fondo = c.relieve.Pecho(p.x, p.y);
                    var (dx, dy) = ((c.relieve.Pecho(p.x + 0.004f, p.y) - fondo) / 0.004f, (c.relieve.Pecho(p.x, p.y + 0.004f) - fondo) / 0.004f);
                    var bulto = 0.0035f * Mathf.Sqrt(Mathf.Clamp01(4f * u * (1f - u))) * Mathf.Sqrt(Mathf.Clamp01(4f * v * (1f - v)));
                    return Mathf.Max(Mathf.Abs(p.z - fondo - 0.006f) / Mathf.Sqrt(1f + dx * dx + dy * dy) - 0.006f - bulto,
                        Mathf.Max(Mathf.Max(dentro - lejos, lejos - fuera), p.y - centro.y - 0.012f + 0.42f * Mathf.Max(Mathf.Abs(p.x - centro.x) - 0.08f, 0f))) * 0.8f;
                },
                pintura = p =>
                {
                    Sitio(p, out var u, out var fila, out var v);
                    var color = filas[fila];
                    return u is < 0.13f or > 0.87f || v is < 0.1f or > 0.9f ? Metal(hilo, 0.75f)
                        : color == Oro ? Metal(Oro * 0.85f, 0.7f) : new Pintura(color, 0.85f);
                }
            };
        }

        // --- Jaguar -------------------------------------------------------------

        static Pintura Manchas(Vector3 p, Color claro)
        {
            // Manchas en forma de anillo alrededor de puntos repartidos sin orden.
            var q = p * 27f;
            var c = Vector3Int.FloorToInt(q);
            var (cerca, id) = (9f, 0f);
            for (var x = -1; x <= 1; x++)
            for (var y = -1; y <= 1; y++)
            for (var z = -1; z <= 1; z++)
            {
                var k = c + new Vector3Int(x, y, z);
                var punto = k + new Vector3(Ruido(k + Vector3.one * 0.5f), Ruido(k + Vector3.one * 7.5f), Ruido(k + Vector3.one * 3.5f)) * 0.85f;
                var d = (q - punto).magnitude;
                if (d < cerca)
                    (cerca, id) = (d, Ruido(k + Vector3.one * 5.5f));
            }
            var roto = Ruido(p * 120f) * 0.16f;
            var anillo = cerca + roto > 0.3f && cerca + roto < 0.5f;
            var centro = cerca + roto <= 0.3f;
            var color = anillo || id < 0.3f && centro ? new Color(0.05f, 0.035f, 0.025f)
                : centro ? new Color(claro.r * 0.72f, claro.g * 0.58f, claro.b * 0.45f) : claro;
            return Pelo(color);
        }

        static Operador Jaguar()
        {
            var pelaje = new Color(0.84f, 0.5f, 0.17f);
            var turquesa = new Color(0.05f, 0.55f, 0.6f);
            var rojo = new Color(0.62f, 0.07f, 0.04f);
            var jade = new Color(0.08f, 0.62f, 0.4f);
            float Cabeza(Vector3 p)
            {
                var d = Doblar(p);
                var craneo = Bola(p - new Vector3(0f, 0.085f, -0.015f), new Vector3(0.108f, 0.078f, 0.125f));
                var hocico = Bola(p - new Vector3(0f, 0.068f, 0.135f), new Vector3(0.05f, 0.032f, 0.075f));
                var nariz = Tubo(p, new Vector3(0f, 0.122f, 0.06f), new Vector3(0f, 0.09f, 0.195f), 0.028f, 0.019f);
                var morro = Bola(d - new Vector3(0.027f, 0.053f, 0.178f), new Vector3(0.033f, 0.026f, 0.036f));
                var mejilla = Unir(Bola(d - new Vector3(0.076f, 0.06f, 0.045f), new Vector3(0.036f, 0.036f, 0.055f)),
                    Tubo(d, new Vector3(0.098f, 0.05f, 0f), new Vector3(0.1f, -0.06f, -0.01f), 0.03f, 0.018f), 0.03f);
                var forma = Unir(Unir(Unir(Unir(craneo, hocico, 0.04f), nariz, 0.02f), morro, 0.014f), mejilla, 0.03f);
                var oreja = Bola(d - new Vector3(0.088f, 0.158f, -0.035f), new Vector3(0.033f, 0.037f, 0.016f));
                oreja = Quitar(oreja, Bola(d - new Vector3(0.09f, 0.16f, -0.016f), new Vector3(0.022f, 0.026f, 0.014f)), 0.006f);
                forma = Unir(forma, oreja, 0.014f);
                // Las fauces abiertas dejan ver la cara del guerrero.
                forma = Quitar(forma, Bola(p - new Vector3(0f, -0.035f, 0.1f), new Vector3(0.072f, 0.074f, 0.17f)), 0.01f);
                forma = Quitar(forma, Bola(Girar(d - new Vector3(0.05f, 0.112f, 0.112f), 0f, 30f, 22f), new Vector3(0.027f, 0.013f, 0.03f)), 0.005f);
                // Ceño fruncido
                forma = Unir(forma, Tubo(d, new Vector3(0.012f, 0.122f, 0.125f), new Vector3(0.076f, 0.138f, 0.062f), 0.0135f, 0.008f), 0.014f);
                var quijada = Curva(d, new[] { new Vector3(0.088f, -0.045f, -0.005f), new Vector3(0.074f, -0.092f, 0.05f), new Vector3(0.045f, -0.112f, 0.118f), new Vector3(0f, -0.114f, 0.145f) }, 0.019f, 0.017f, out _);
                return (Unir(forma, quijada, 0.018f) - Mechones(p, 0.004f)) * 0.8f;
            }
            return new Operador
            {
                clave = "jaguar",
                tela = new Color(0.33f, 0.36f, 0.2f), manchaClara = new Color(0.62f, 0.55f, 0.33f), manchaOscura = new Color(0.12f, 0.15f, 0.09f),
                chaleco = new Color(0.2f, 0.2f, 0.13f), correaje = new Color(0.17f, 0.12f, 0.08f), guantes = new Color(0.16f, 0.11f, 0.07f),
                borde = new Color(0.35f, 0.75f, 0.35f), giro = -30f, inclinacion = 4f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Jaguar", desde = new Vector3(-0.16f, -0.16f, -0.17f), hasta = new Vector3(0.16f, 0.22f, 0.24f), forma = Cabeza,
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                if (Bola(p - new Vector3(0f, 0.086f, 0.21f), new Vector3(0.021f, 0.014f, 0.02f)) < 0f)
                                    return new Pintura(new Color(0.07f, 0.03f, 0.03f), 0.7f);
                                // Encías y paladar
                                if (Bola(p - new Vector3(0f, -0.035f, 0.1f), new Vector3(0.0735f, 0.0755f, 0.172f)) < 0f && p.y > -0.02f)
                                    return new Pintura(new Color(0.3f, 0.035f, 0.035f), 0.7f);
                                if ((d - new Vector3(0.09f, 0.16f, -0.016f)).magnitude < 0.022f)
                                    return Pelo(new Color(0.8f, 0.66f, 0.5f));
                                var blanco = Mathf.Clamp01((0.07f - d.y) * 40f) * Mathf.Clamp01((d.z - 0.115f) * 30f);
                                var bigote = Mathf.Sin(d.z * 330f) * Mathf.Sin(d.y * 420f + d.z * 60f) > 0.72f;
                                if (blanco > 0.5f)
                                    return Pelo(bigote ? new Color(0.1f, 0.07f, 0.05f) : new Color(0.93f, 0.85f, 0.72f));
                                if (Bola(Girar(d - new Vector3(0.05f, 0.112f, 0.112f), 0f, 30f, 22f), new Vector3(0.034f, 0.019f, 0.04f)) < 0f)
                                    return Pelo(new Color(0.06f, 0.04f, 0.03f));
                                return Manchas(p * 1.15f, Color.Lerp(pelaje, new Color(0.93f, 0.8f, 0.58f), Mathf.Clamp01(-d.y * 12f)));
                            }
                        },
                        new Pieza
                        {
                            nombre = "Colmillos", paso = 0.0014f, desde = new Vector3(-0.09f, -0.13f, 0.06f), hasta = new Vector3(0.09f, 0.06f, 0.225f),
                            forma = p =>
                            {
                                var d = Doblar(p);
                                var grande = Curva(d, new[] { new Vector3(0.033f, 0.042f, 0.186f), new Vector3(0.036f, 0.008f, 0.193f), new Vector3(0.033f, -0.03f, 0.182f) }, 0.0115f, 0.0015f, out _);
                                var abajo = Curva(d, new[] { new Vector3(0.036f, -0.105f, 0.13f), new Vector3(0.039f, -0.078f, 0.138f), new Vector3(0.037f, -0.052f, 0.134f) }, 0.0095f, 0.0015f, out _);
                                var fila = Mathf.Clamp(Mathf.Round((d.x - 0.006f) / 0.011f), 0f, 1f);
                                var chico = Mathf.Min(Tubo(d, new Vector3(0.006f + fila * 0.011f, 0.036f, 0.205f), new Vector3(0.006f + fila * 0.011f, 0.018f, 0.204f), 0.0055f, 0.0025f),
                                    Tubo(d, new Vector3(0.006f + fila * 0.011f, -0.104f, 0.143f), new Vector3(0.006f + fila * 0.011f, -0.088f, 0.146f), 0.005f, 0.0025f));
                                return Mathf.Min(grande, Mathf.Min(abajo, chico));
                            },
                            pintura = _ => new Pintura(new Color(0.96f, 0.9f, 0.76f), 0.6f, 0f, Grano.Hueso)
                        },
                        new Pieza
                        {
                            nombre = "Cara", desde = new Vector3(-0.1f, -0.16f, -0.1f), hasta = new Vector3(0.1f, 0.08f, 0.13f),
                            forma = p =>
                            {
                                var d = Doblar(p);
                                var cara = Bola(p - new Vector3(0f, -0.03f, 0.008f), new Vector3(0.07f, 0.1f, 0.082f));
                                // Mascarilla blindada
                                var mascara = Mathf.Max(Bola(p - new Vector3(0f, -0.055f, 0.02f), new Vector3(0.071f, 0.075f, 0.088f)), p.y + 0.028f + d.x * 0.18f);
                                var arista = Tubo(p, new Vector3(0f, -0.03f, 0.108f), new Vector3(0f, -0.105f, 0.088f), 0.012f, 0.014f);
                                mascara = Unir(mascara, arista, 0.02f);
                                mascara = Quitar(mascara, Caja(Girar(d - new Vector3(0.033f, -0.07f, 0.098f), 0f, 25f, 18f), new Vector3(0.014f, 0.0022f, 0.03f), 0.001f), 0.002f);
                                mascara = Quitar(mascara, Caja(Girar(d - new Vector3(0.033f, -0.081f, 0.096f), 0f, 25f, 18f), new Vector3(0.012f, 0.0022f, 0.03f), 0.001f), 0.002f);
                                return Mathf.Min(cara, mascara);
                            },
                            pintura = p => p.y < -0.026f - Mathf.Abs(p.x) * 0.18f
                                ? Metal(new Color(0.16f, 0.17f, 0.13f), 0.5f)
                                : new Pintura(p.y > 0.004f || p.y < -0.012f ? new Color(0.05f, 0.05f, 0.045f) : new Color(0.45f, 0.29f, 0.19f), 0.3f)
                        },
                        Ojos(new Vector3(0.031f, 0.003f, 0.082f), new Vector3(0.012f, 0.005f, 0.008f), -8f, new Color(0.35f, 0.42f, 0.33f)),
                        Ojos(new Vector3(0.05f, 0.112f, 0.101f), new Vector3(0.019f, 0.0085f, 0.012f), 22f, new Color(0.35f, 1f, 0.3f)),
                        Penacho(new Vector3(0f, 0.1f, -0.085f), 17, 76f, 0.24f, 0.365f, 0.0175f, (u, x) => u is > 0.8f and < 0.93f
                            ? x < 0.45f ? new Color(0.03f, 0.12f, 0.5f) : Oro : Color.Lerp(new Color(0.02f, 0.3f, 0.14f), new Color(0.03f, 0.58f, 0.5f), u)),
                        Penacho(new Vector3(0f, 0.115f, -0.05f), 13, 70f, 0.14f, 0.19f, 0.015f, (u, _) => u > 0.8f ? Oro : u < 0.4f ? turquesa : rojo)
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, Negro),
                        CuelloDePelo(c.cuello + new Vector3(0f, -0.03f, -0.015f), 0.142f, 0.05f, new Color(0.9f, 0.6f, 0.26f), new Color(0.2f, 0.1f, 0.04f), -1.2f),
                        Capa(c.cuello, 0.24f, 0.33f, 0.92f, p => Manchas(p, pelaje), 0.004f),
                        Pectoral(c, 0.075f, 0.165f, Oro, jade, turquesa, rojo, jade),
                        Radio(c, new Color(0.3f, 1f, 0.3f)),
                        Faldon(c, 0.088f, 0.07f, 0.4f, 0.05f, (x, y) =>
                        {
                            // Grecas en escalera
                            var fila = Mathf.Repeat(y * 6f, 1f);
                            var escalon = Mathf.Abs(Mathf.Repeat(x * 1.5f + 0.5f, 1f) - 0.5f) * 2f;
                            if (Mathf.Abs(x) > 0.88f || y > 0.96f || fila < 0.12f)
                                return Metal(Oro, 0.6f);
                            return Pano(fila - 0.12f < 0.88f * Mathf.Floor(escalon * 4f + 1f) / 5f ? (int)(y * 6f) % 2 == 0 ? jade * 0.75f : rojo : new Color(0.1f, 0.07f, 0.05f));
                        })
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 1f, 3, Metal(new Color(0.2f, 0.24f, 0.15f), 0.5f), Metal(Oro)) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 1f, 3, Metal(new Color(0.2f, 0.24f, 0.15f), 0.5f), Metal(Oro)) })
                }.Concat(Corazas(c, Metal(new Color(0.2f, 0.24f, 0.15f), 0.5f), Metal(Oro), Escalones, Metal(Oro)))
                    .Append(Cinturon(c, new Color(0.24f, 0.16f, 0.09f), Metal(Oro), p => Disco(p, 0.043f), new Pintura(jade, 0.85f)))
            };
        }

        static bool Escalones(Vector3 p) => p.y < -0.02f && Mathf.Abs(p.x) < 0.012f + 0.012f * Mathf.Floor(Mathf.Repeat(p.y * 26f, 1f) * 3f) && Mathf.Abs(p.x) > 0.006f;

        /// <summary>Abanico de plumas largas detrás de la cabeza. El color depende de la altura en la pluma y de lo lejos de su centro.</summary>
        static Pieza Penacho(Vector3 base_, int plumas, float abertura, float corto, float largo, float ancho, Func<float, float, Color> color)
        {
            float Pluma(Vector3 p, out float altura, out float alCentro, out float cana)
            {
                var q = p - base_;
                var salto = 2f * abertura / (plumas - 1);
                var mitad = (plumas - 1) / 2;
                var cual = Mathf.Round(Mathf.Atan2(q.x, q.y) * Mathf.Rad2Deg / salto);
                var mejor = float.MaxValue;
                (altura, alCentro, cana) = (0f, 0f, 1f);
                for (var i = cual - 2; i <= cual + 1; i++)
                {
                    var n = Mathf.Clamp((int)i, -mitad, mitad);
                    var r = Girar(q, 0f, 0f, -n * salto);
                    var alto = Mathf.Lerp(largo, corto, Mathf.Pow(Mathf.Abs(n) / (float)mitad, 1.4f)) * (0.94f + 0.06f * Mathf.Abs(n % 2));
                    var u = Mathf.Clamp01(r.y / alto);
                    // Se vencen hacia fuera y hacia atrás por la punta.
                    var x = r.x - (0.12f * n / mitad + 0.012f * (n % 2)) * alto * u * u;
                    var medio = ancho * Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(u * 1.7f)) * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(u, 7f)))
                        * (1f + 0.1f * Mathf.Sin(u * 90f + n));
                    var z = r.z + Mathf.Abs(n % 2) * 0.008f + 0.09f * u * u * alto / 0.4f;
                    var plana = Mathf.Max(Mathf.Abs(x) - medio, Mathf.Max(Mathf.Abs(z - 0.25f * Mathf.Abs(x)) - 0.0028f, Mathf.Max(-r.y, r.y - alto)));
                    var tallo = Mathf.Max(new Vector2(x, z - 0.002f).magnitude - 0.0026f, Mathf.Max(-r.y, r.y - alto * 0.95f));
                    var d = Mathf.Min(plana, tallo);
                    if (d < mejor)
                        (mejor, altura, alCentro, cana) = (d, u, Mathf.Abs(x) / ancho, Mathf.Abs(x));
                }
                return mejor * 0.6f;
            }
            return new Pieza
            {
                nombre = "Penacho", paso = 0.0018f,
                desde = base_ + new Vector3(-largo - 0.04f, -0.08f, -0.15f), hasta = base_ + new Vector3(largo + 0.04f, largo + 0.02f, 0.03f),
                forma = p => Pluma(p, out _, out _, out _),
                pintura = p =>
                {
                    Pluma(p, out var u, out var x, out var cana);
                    var barba = 0.8f + 0.3f * (Ruido(new Vector3(u * 260f - x * 14f, x * 3f, 1f)) - 0.3f);
                    return cana < 0.0028f ? new Pintura(color(u, x) * 0.4f, 0.5f) : new Pintura(color(u, x) * barba, 0.5f);
                }
            };
        }

        // --- Kitsune ------------------------------------------------------------

        static Operador Kitsune()
        {
            var blanco = new Color(0.93f, 0.92f, 0.9f);
            var rojo = new Color(0.78f, 0.05f, 0.06f);
            var neon = new Color(0.1f, 0.9f, 1f);
            float Mascara(Vector3 p)
            {
                var d = Doblar(p);
                var cara = Bola(p - new Vector3(0f, 0.005f, 0.015f), new Vector3(0.086f, 0.102f, 0.082f));
                var hocico = Tubo(p, new Vector3(0f, -0.028f, 0.06f), new Vector3(0f, -0.052f, 0.152f), 0.044f, 0.015f);
                var mejilla = Tubo(d, new Vector3(0.05f, -0.02f, 0.045f), new Vector3(0.108f, -0.058f, 0f), 0.036f, 0.004f);
                var ceja = Tubo(d, new Vector3(0.016f, 0.028f, 0.092f), new Vector3(0.074f, 0.062f, 0.052f), 0.01f, 0.006f);
                var forma = Unir(Unir(Unir(cara, hocico, 0.045f), mejilla, 0.03f), ceja, 0.02f);
                var q = Girar(d - new Vector3(0.058f, 0.085f, 0.01f), 0f, 0f, -17f);
                var u = Mathf.Clamp01(q.y / 0.135f);
                float Oreja(float ancho, float fondo) => Bola(new Vector3(q.x, 0f, q.z), new Vector3(ancho * (1f - u) + 0.002f, 1f, fondo * (1f - u) + 0.002f));
                var oreja = Mathf.Max(Oreja(0.04f, 0.022f), Mathf.Max(-q.y, q.y - 0.135f));
                var hueco = Bola(q - new Vector3(0f, 0.045f, 0.022f), new Vector3(0.02f, 0.05f, 0.016f));
                forma = Unir(forma, Quitar(oreja, hueco, 0.005f), 0.018f);
                forma = Quitar(forma, Bola(Girar(d - new Vector3(0.041f, 0.018f, 0.088f), 0f, 30f, 22f), new Vector3(0.026f, 0.0085f, 0.03f)), 0.004f);
                // Boca
                forma = Quitar(forma, Curva(d, new[] { new Vector3(0f, -0.068f, 0.15f), new Vector3(0.022f, -0.062f, 0.118f), new Vector3(0.052f, -0.044f, 0.078f) }, 0.0025f, 0.0018f, out _), 0.003f);
                return Mathf.Max(forma, -p.z - 0.02f) * 0.85f;
            }
            Pintura PintarMascara(Vector3 p)
            {
                var d = Doblar(p);
                var q = Girar(d - new Vector3(0.058f, 0.085f, 0.01f), 0f, 0f, -17f);
                var esRojo = Bola(Girar(d - new Vector3(0.041f, 0.018f, 0.088f), 0f, 30f, 22f), new Vector3(0.034f, 0.0145f, 0.05f)) < 0f
                    || Bola(p - new Vector3(0f, 0.074f, 0.08f), new Vector3(0.0085f, 0.028f, 0.05f)) < 0f
                    || Bola(d - new Vector3(0.022f, 0.076f, 0.08f), new Vector3(0.0045f, 0.018f, 0.05f)) < 0f
                    || Tubo(d, new Vector3(0.05f, -0.03f, 0.075f), new Vector3(0.1f, -0.045f, 0.01f), 0.0055f, 0.002f) < 0.002f
                    || Tubo(d, new Vector3(0.045f, -0.05f, 0.075f), new Vector3(0.09f, -0.066f, 0.01f), 0.0045f, 0.002f) < 0.002f
                    || Bola(q - new Vector3(0f, 0.045f, 0.022f), new Vector3(0.023f, 0.055f, 0.018f)) < 0.001f;
                if ((p - new Vector3(0f, -0.044f, 0.165f)).magnitude < 0.0155f)
                    return new Pintura(Negro, 0.8f);
                return new Pintura(esRojo ? rojo : blanco, 0.72f, 0f, Grano.Hueso);
            }
            return new Operador
            {
                clave = "kitsune",
                tela = new Color(0.13f, 0.14f, 0.2f), manchaClara = new Color(0.24f, 0.25f, 0.34f), manchaOscura = new Color(0.05f, 0.05f, 0.08f),
                chaleco = new Color(0.085f, 0.085f, 0.11f), correaje = new Color(0.06f, 0.06f, 0.075f), guantes = new Color(0.05f, 0.05f, 0.06f),
                borde = new Color(0.15f, 0.75f, 1f), giro = 22f, inclinacion = 6f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza { nombre = "Mascara", paso = 0.0017f, desde = new Vector3(-0.15f, -0.13f, -0.03f), hasta = new Vector3(0.15f, 0.23f, 0.18f), forma = Mascara, pintura = PintarMascara },
                        Ojos(new Vector3(0.041f, 0.018f, 0.077f), new Vector3(0.022f, 0.0065f, 0.012f), 22f, neon),
                        new Pieza
                        {
                            // Capucha táctica con un ribete de luz
                            nombre = "Capucha", desde = new Vector3(-0.17f, -0.2f, -0.19f), hasta = new Vector3(0.17f, 0.17f, 0.1f),
                            forma = p =>
                            {
                                var arruga = Mathf.Sin(p.y * 55f + p.z * 30f + Mathf.Sin(p.x * 30f)) * 0.0025f;
                                var capucha = Mathf.Abs(Unir(Bola(p - new Vector3(0f, 0.014f, -0.035f), new Vector3(0.118f, 0.132f, 0.13f)),
                                    Tubo(p, new Vector3(0f, -0.07f, -0.045f), new Vector3(0f, -0.17f, -0.05f), 0.1f, 0.135f), 0.05f) + arruga) - 0.006f;
                                return Mathf.Max(capucha, p.z - 0.036f + p.y * 0.12f) * 0.85f;
                            },
                            pintura = p => p.z > 0.0315f - p.y * 0.12f ? new Pintura(neon, 0.4f, 0f, Grano.Liso, 0.9f) : Pano(new Color(0.055f, 0.055f, 0.075f))
                        }
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, Negro),
                        Colas(c.cadera + new Vector3(0f, 0.06f, -0.13f), new Color(1f, 1f, 1f), rojo),
                        Bufanda(c, rojo),
                        Radio(c, neon),
                        Faldon(c, 0.085f, 0.075f, 0.42f, 0.06f, (x, y) => Mathf.Abs(x) > 0.86f || y > 0.97f && y < 1.02f ? Pano(rojo)
                            : Mathf.Abs(Mathf.Repeat(y * 5f + Mathf.Abs(x) * 0.9f, 1f) - 0.5f) < 0.045f && y > 0.4f ? new Pintura(neon, 0.4f, 0f, Grano.Liso, 0.85f)
                            : new Vector2(x, (y - 0.24f) * 4.7f).magnitude is > 0.42f and < 0.55f ? Pano(blanco) : Pano(new Color(0.05f, 0.05f, 0.07f)))
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 0.94f, 3, new Pintura(new Color(0.07f, 0.07f, 0.09f), 0.62f), new Pintura(neon, 0.4f, 0f, Grano.Liso, 0.8f)) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 0.94f, 3, new Pintura(new Color(0.07f, 0.07f, 0.09f), 0.62f), new Pintura(neon, 0.4f, 0f, Grano.Liso, 0.8f)) }),
                    (c.cinturon, new[] { Cuerda(c, new Color(0.86f, 0.8f, 0.66f)), Papeles(c, blanco) })
                }.Concat(Corazas(c, new Pintura(new Color(0.07f, 0.07f, 0.09f), 0.62f), new Pintura(rojo, 0.6f), p => Mathf.Abs(p.x) < 0.0035f && p.y < -0.05f, new Pintura(neon, 0.4f, 0f, Grano.Liso, 0.9f)))
                    .Append(Cinturon(c, new Color(0.09f, 0.09f, 0.12f), new Pintura(rojo, 0.7f), p => Disco(p, 0.036f), new Pintura(neon, 0.5f, 0f, Grano.Liso, 1f)))
            };
        }

        /// <summary>Cuerda gruesa trenzada, como las de los templos.</summary>
        static Pieza Cuerda(Cuerpo c, Color color)
        {
            var (rx, rz) = (c.cintura.x + 0.024f, c.cintura.y + 0.024f);
            return new Pieza
            {
                nombre = "Cuerda", paso = 0.0019f, desde = new Vector3(-rx - 0.04f, -0.01f, -rz - 0.04f), hasta = new Vector3(rx + 0.04f, 0.085f, rz + 0.04f),
                forma = p =>
                {
                    var a = Mathf.Atan2(p.x / rx, p.z / rz);
                    var q = new Vector2(new Vector2(p.x, p.z).magnitude - new Vector2(Mathf.Sin(a) * rx, Mathf.Cos(a) * rz).magnitude, p.y - 0.038f);
                    var vuelta = Mathf.Atan2(q.y, q.x);
                    return (q.magnitude - 0.0185f - 0.0055f * Mathf.Abs(Mathf.Sin(vuelta * 1.5f + a * 15f))) * 0.65f;
                },
                pintura = p => new Pintura(color * (0.7f + 0.5f * Ruido(new Vector3(p.x * 200f, p.y * 200f, p.z * 200f))), 0.2f, 0f, Grano.Tela)
            };
        }

        /// <summary>Papeles blancos en zigzag que cuelgan de la cuerda.</summary>
        static Pieza Papeles(Cuerpo c, Color color)
        {
            var (rx, rz) = (c.cintura.x + 0.052f, c.cintura.y + 0.052f);
            return new Pieza
            {
                nombre = "Papeles", paso = 0.0017f, desde = new Vector3(-rx - 0.05f, -0.17f, -0.05f), hasta = new Vector3(rx + 0.05f, 0.035f, rz + 0.03f),
                forma = p =>
                {
                    var d = float.MaxValue;
                    foreach (var g in new[] { -76f, -44f, 45f, 77f })
                    {
                        var q = Girar(p - new Vector3(Mathf.Sin(g * Mathf.Deg2Rad) * rx, 0.02f, Mathf.Cos(g * Mathf.Deg2Rad) * rz), 0f, g, 0f);
                        for (var i = 0; i < 4; i++)
                        {
                            var h = q - new Vector3(i % 2 == 0 ? -0.0085f : 0.0085f, -0.022f - i * 0.036f, i * 0.0022f);
                            h.y -= h.x * 0.5f;
                            d = Mathf.Min(d, Caja(h, new Vector3(0.0165f, 0.0205f, 0.0016f), 0.0008f));
                        }
                    }
                    return d * 0.8f;
                },
                pintura = _ => new Pintura(color, 0.25f)
            };
        }

        /// <summary>Colas de zorro abiertas en abanico por detrás.</summary>
        static Pieza Colas(Vector3 base_, Color claro, Color punta)
        {
            var guias = new List<Vector3[]>();
            foreach (var (angulo, largo, fondo) in new[] { (-66f, 0.62f, 0f), (-40f, 0.8f, 0.035f), (-15f, 0.98f, 0f), (15f, 0.98f, 0.035f), (40f, 0.8f, 0f), (66f, 0.62f, 0.035f) })
            {
                var hacia = Quaternion.Euler(0f, 0f, -angulo) * Vector3.up;
                var lado = Mathf.Sign(angulo) * Vector3.right;
                guias.Add(Suave(22, base_, base_ + hacia * (largo * 0.45f) + lado * 0.05f + Vector3.back * (0.12f + fondo),
                    base_ + hacia * (largo * 0.85f) + lado * 0.07f + Vector3.back * (0.16f + fondo),
                    base_ + hacia * largo - lado * 0.05f + Vector3.up * 0.09f + Vector3.back * (0.12f + fondo)));
            }
            float Cola(Vector3 p, out float altura, out float mechon)
            {
                var (mejor, u, lejos) = (float.MaxValue, 0f, Vector3.zero);
                foreach (var guia in guias)
                {
                    Curva(p, guia, 0f, 0f, out var a);
                    var t = Mathf.Min((int)(a * 22f), 21);
                    var q = p - Vector3.Lerp(guia[t], guia[t + 1], a * 22f - t);
                    var d = q.magnitude - Mathf.Lerp(0.02f, 0.085f, Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(a, 0.8f)), 0.75f)) * (1f - 0.75f * a * a * a);
                    if (d < mejor)
                        (mejor, u, lejos) = (d, a, q.normalized + guia[22] * 3f);
                }
                // El pelo va a lo largo de la cola.
                var largo = (p - base_).magnitude * Vector3.up;
                mechon = (Ruido(lejos * 7f + largo * 7f) - 0.5f) * 0.9f + (Ruido(lejos * 17f + largo * 11f) - 0.5f) * 0.6f + (Ruido(lejos * 33f + largo * 18f) - 0.5f) * 0.25f;
                altura = u;
                return mejor;
            }
            return new Pieza
            {
                nombre = "Colas", paso = 0.003f, desde = new Vector3(-0.66f, base_.y - 0.1f, base_.z - 0.34f), hasta = new Vector3(0.66f, base_.y + 1.18f, base_.z + 0.07f),
                forma = p => (Cola(p, out _, out var m) - m * 0.021f) * 0.6f,
                pintura = p =>
                {
                    Cola(p, out var u, out var m);
                    return new Pintura(Color.Lerp(claro, punta, Mathf.SmoothStep(0f, 1f, (u - 0.66f + m * 0.2f) * 6f)) * (0.88f + 0.35f * m), 0.25f);
                }
            };
        }

        static Pieza Bufanda(Cuerpo c, Color color)
        {
            var caida = Suave(24, c.cuello + new Vector3(-0.08f, -0.02f, 0.07f), c.cuello + new Vector3(-0.2f, -0.1f, -0.02f),
                c.cuello + new Vector3(-0.3f, -0.12f, -0.12f), c.cuello + new Vector3(-0.42f, -0.34f, -0.1f));
            return new Pieza
            {
                nombre = "Bufanda", paso = 0.0026f, desde = c.cuello + new Vector3(-0.5f, -0.45f, -0.2f), hasta = c.cuello + new Vector3(0.16f, 0.07f, 0.16f),
                forma = p =>
                {
                    var q = p - c.cuello - new Vector3(0f, -0.012f, 0.008f);
                    var vuelta = Mathf.Min(Aro(new Vector3(q.x, (q.y + q.z * 0.18f) * 0.62f, q.z), 0.082f, 0.024f),
                        Aro(new Vector3(q.x, (q.y - 0.03f - q.z * 0.1f + q.x * 0.12f) * 0.62f, q.z), 0.075f, 0.021f));
                    vuelta += Mathf.Sin(Mathf.Atan2(q.x, q.z) * 9f + q.y * 190f) * 0.0028f;
                    // El extremo suelto es una cinta ancha y fina con ondas.
                    var d = Curva(new Vector3(p.x, p.y, p.z), caida, 0f, 0f, out var u);
                    var i = Mathf.Min((int)(u * 24f), 23);
                    var eje = caida[i] + (caida[i + 1] - caida[i]) * (u * 24f - i);
                    var r = p - eje;
                    var ancho = 0.042f + 0.03f * u - 0.02f * Mathf.Abs(Mathf.Sin(p.x * 60f + p.y * 25f)) * Mathf.Clamp01(u * 8f - 7f);
                    var cinta = Mathf.Max(Mathf.Abs(r.z + Mathf.Sin((p.x * 0.8f - p.y) * 62f) * 0.011f) - 0.0075f, d - ancho);
                    return Unir(vuelta, cinta, 0.012f) * 0.5f;
                },
                pintura = p => Pano(color * (0.85f + 0.4f * Ruido(p * 40f)))
            };
        }

        // --- Minotauro ----------------------------------------------------------

        static Operador Minotauro()
        {
            var brasa = new Color(1f, 0.38f, 0.05f);
            var cobre = new Color(0.72f, 0.4f, 0.2f);
            var cuerno = Suave(16, new Vector3(0.07f, 0.055f, 0f), new Vector3(0.24f, 0.02f, -0.015f), new Vector3(0.31f, 0.13f, 0.05f), new Vector3(0.235f, 0.33f, 0.075f));
            float Yelmo(Vector3 p)
            {
                var d = Doblar(p);
                var craneo = Bola(p - new Vector3(0f, 0.025f, -0.005f), new Vector3(0.102f, 0.105f, 0.112f));
                var frente = Bola(p - new Vector3(0f, 0.05f, 0.05f), new Vector3(0.085f, 0.055f, 0.065f));
                var hocico = Tubo(p, new Vector3(0f, -0.01f, 0.065f), new Vector3(0f, -0.088f, 0.125f), 0.058f, 0.048f);
                hocico = Unir(hocico, Bola(d - new Vector3(0.03f, -0.09f, 0.14f), new Vector3(0.033f, 0.03f, 0.03f)), 0.025f);
                var pomulo = Bola(d - new Vector3(0.07f, -0.035f, 0.04f), new Vector3(0.035f, 0.05f, 0.05f));
                var forma = Unir(Unir(Unir(craneo, frente, 0.04f), hocico, 0.045f), pomulo, 0.03f);
                var ceja = Tubo(d, new Vector3(0.006f, 0.018f, 0.12f), new Vector3(0.086f, 0.052f, 0.062f), 0.017f, 0.014f);
                forma = Unir(forma, ceja, 0.012f);
                forma = Quitar(forma, Bola(Girar(d - new Vector3(0.05f, 0.008f, 0.098f), 0f, 32f, 17f), new Vector3(0.026f, 0.0105f, 0.03f)), 0.004f);
                forma = Quitar(forma, Bola(d - new Vector3(0.026f, -0.088f, 0.17f), new Vector3(0.0125f, 0.0095f, 0.02f)), 0.005f);
                // Cresta y juntas de las placas
                var cresta = Mathf.Max(Caja(p - new Vector3(0f, 0.06f, 0.02f), new Vector3(0.0075f, 0.082f, 0.115f), 0.004f), craneo - 0.014f);
                forma = Unir(forma, cresta, 0.005f);
                forma += 0.0032f * Mathf.Clamp01(1f - Mathf.Abs(d.x - 0.034f - Mathf.Max(p.y, 0f) * 0.12f) / 0.0022f) * (p.y > 0.03f ? 1f : 0f);
                forma += 0.0032f * Mathf.Clamp01(1f - Mathf.Abs(p.y + 0.052f - d.x * 0.35f) / 0.0022f);
                // Remaches
                var k = Mathf.Clamp(Mathf.Round((p.y - 0.04f) / 0.022f), 0f, 3f);
                var remache = (d - new Vector3(0.047f + k * 0.004f, 0.04f + k * 0.022f, 0.102f - k * k * 0.0048f)).magnitude - 0.0052f;
                forma = Unir(forma, remache, 0.002f);
                var oreja = Girar(d - new Vector3(0.105f, 0.005f, -0.01f), 0f, 0f, 18f);
                forma = Unir(forma, Quitar(Bola(oreja - new Vector3(0.04f, 0f, 0f), new Vector3(0.05f, 0.02f, 0.012f)), Bola(oreja - new Vector3(0.042f, 0f, 0.011f), new Vector3(0.036f, 0.011f, 0.01f)), 0.003f), 0.01f);
                return forma * 0.85f;
            }
            return new Operador
            {
                clave = "minotauro",
                tela = new Color(0.3f, 0.21f, 0.15f), manchaClara = new Color(0.47f, 0.34f, 0.23f), manchaOscura = new Color(0.12f, 0.08f, 0.06f),
                chaleco = new Color(0.16f, 0.12f, 0.1f), correaje = new Color(0.12f, 0.08f, 0.06f), guantes = new Color(0.12f, 0.075f, 0.05f),
                borde = new Color(1f, 0.45f, 0.12f), giro = -14f, inclinacion = 7f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Yelmo", paso = 0.0018f, desde = new Vector3(-0.21f, -0.15f, -0.13f), hasta = new Vector3(0.21f, 0.17f, 0.19f), forma = Yelmo,
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                var adorno = Tubo(d, new Vector3(0.006f, 0.018f, 0.12f), new Vector3(0.086f, 0.052f, 0.062f), 0.017f, 0.014f) < 0.003f || d.x < 0.0085f && p.y > 0f;
                                return adorno ? Metal(cobre, 0.68f) : Metal(new Color(0.34f, 0.35f, 0.37f), 0.62f);
                            }
                        },
                        new Pieza
                        {
                            nombre = "Cuernos", paso = 0.002f, desde = new Vector3(-0.35f, -0.03f, -0.07f), hasta = new Vector3(0.35f, 0.37f, 0.13f),
                            forma = p =>
                            {
                                var h = Curva(Doblar(p), cuerno, 0.042f, 0.003f, out var u);
                                return (h + Mathf.Sin(u * 115f) * 0.0016f * Mathf.Clamp01(1f - u * 1.5f) - (u < 0.2f && u > 0.13f || u < 0.075f ? 0.005f : 0f)) * 0.8f;
                            },
                            pintura = p =>
                            {
                                Curva(Doblar(p), cuerno, 0.042f, 0.003f, out var u);
                                return u < 0.2f && u > 0.13f || u < 0.075f ? Metal(cobre, 0.7f)
                                    : new Pintura(Color.Lerp(new Color(0.82f, 0.7f, 0.52f), new Color(0.09f, 0.06f, 0.05f), Mathf.SmoothStep(0f, 1f, u * 1.5f - 0.4f)), 0.55f, 0f, Grano.Hueso);
                            }
                        },
                        Ojos(new Vector3(0.05f, 0.008f, 0.089f), new Vector3(0.021f, 0.0075f, 0.012f), 17f, brasa),
                        new Pieza
                        {
                            nombre = "Argolla", paso = 0.0013f, desde = new Vector3(-0.035f, -0.15f, 0.13f), hasta = new Vector3(0.035f, -0.08f, 0.2f),
                            forma = p => Aro(Girar(p - new Vector3(0f, -0.117f, 0.172f), 78f, 0f, 0f), 0.021f, 0.0042f), pintura = _ => Metal(Oro, 0.85f)
                        }
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, new Color(0.1f, 0.07f, 0.06f)),
                        CuelloDePelo(c.cuello + new Vector3(0f, -0.02f, -0.025f), 0.15f, 0.068f, new Color(0.42f, 0.25f, 0.14f), new Color(0.07f, 0.04f, 0.03f)),
                        Capa(c.cuello, 0.25f, 0.34f, 0.8f, p => Pano(new Color(0.33f, 0.045f, 0.035f) * (0.75f + 0.5f * Ruido(p * 18f)))),
                        Radio(c, brasa),
                        // Tiras de cuero con tachuelas
                        Faldon(c, 0.115f, 0.115f, 0.3f, 0f, (x, y) =>
                        {
                            var tira = Mathf.Repeat(x * 2.5f + 0.5f, 1f) - 0.5f;
                            var tachuela = new Vector2(tira * 0.092f, (Mathf.Repeat(y * 6f, 1f) - 0.5f) * 0.05f).magnitude;
                            return Mathf.Abs(tira) > 0.45f ? new Pintura(new Color(0.01f, 0.008f, 0.007f), 0.05f)
                                : tachuela < 0.0085f || y > 0.93f ? Metal(cobre) : new Pintura(new Color(0.23f, 0.12f, 0.07f), 0.42f, 0f, Grano.Tela);
                        })
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 1.22f, 3, Metal(new Color(0.34f, 0.35f, 0.37f), 0.6f), Metal(cobre), Puas) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 1.22f, 3, Metal(new Color(0.34f, 0.35f, 0.37f), 0.6f), Metal(cobre), Puas) })
                }.Concat(Corazas(c, Metal(new Color(0.34f, 0.35f, 0.37f), 0.6f), Metal(cobre), p => Mathf.Repeat(p.y * 22f, 1f) < 0.12f, Metal(cobre)))
                    .Append(Cinturon(c, new Color(0.2f, 0.11f, 0.07f), Metal(cobre), p => Mathf.Min(Disco(p, 0.05f),
                        Curva(Doblar(p), new[] { new Vector3(0.03f, 0.012f, 0.004f), new Vector3(0.07f, 0.016f, 0.006f), new Vector3(0.088f, 0.05f, 0.008f) }, 0.0105f, 0.002f, out _)), new Pintura(brasa, 0.5f, 0f, Grano.Liso, 1f)))
            };
        }

        static float Puas(Vector3 p) => Mathf.Min(Tubo(p, new Vector3(0.06f, 0.05f, 0f), new Vector3(0.1f, 0.115f, 0f), 0.014f, 0.0015f),
            Mathf.Min(Tubo(p, new Vector3(0.082f, 0.022f, 0.035f), new Vector3(0.135f, 0.062f, 0.045f), 0.012f, 0.0015f),
                Tubo(p, new Vector3(0.082f, 0.022f, -0.035f), new Vector3(0.135f, 0.062f, -0.045f), 0.012f, 0.0015f)));

        // --- Anubis -------------------------------------------------------------

        static Operador Anubis()
        {
            var obsidiana = new Color(0.03f, 0.031f, 0.038f);
            var lapis = new Color(0.03f, 0.13f, 0.52f);
            var llama = new Color(1f, 0.72f, 0.18f);
            Vector3 EnOreja(Vector3 d) => Girar(d - new Vector3(0.046f, 0.078f, -0.012f), -4f, 0f, -9f);
            float Oreja(Vector3 q, float ancho, float fondo, float alto)
            {
                var u = Mathf.Clamp01(q.y / alto);
                var perfil = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.3f, 1f, u)), 0.8f);
                return Mathf.Max(Bola(new Vector3(q.x, 0f, q.z), new Vector3(ancho * perfil + 0.0015f, 1f, fondo * perfil + 0.0015f)), Mathf.Max(-q.y - 0.03f, q.y - alto));
            }
            float Cabeza(Vector3 p)
            {
                var d = Doblar(p);
                var craneo = Bola(p - new Vector3(0f, 0.022f, -0.005f), new Vector3(0.075f, 0.08f, 0.092f));
                var hocico = Tubo(p, new Vector3(0f, 0.004f, 0.055f), new Vector3(0f, -0.034f, 0.225f), 0.045f, 0.0195f);
                var mandibula = Tubo(p, new Vector3(0f, -0.045f, 0.03f), new Vector3(0f, -0.062f, 0.2f), 0.034f, 0.011f);
                var forma = Unir(Unir(craneo, hocico, 0.05f), mandibula, 0.012f);
                forma = Unir(forma, Bola(p - new Vector3(0f, -0.022f, 0.238f), new Vector3(0.0155f, 0.0125f, 0.0135f)), 0.008f);
                forma = Unir(forma, Tubo(d, new Vector3(0.016f, 0.05f, 0.085f), new Vector3(0.07f, 0.056f, 0.042f), 0.0125f, 0.007f), 0.018f);
                forma = Quitar(forma, Curva(d, new[] { new Vector3(0.006f, -0.049f, 0.235f), new Vector3(0.024f, -0.046f, 0.15f), new Vector3(0.05f, -0.034f, 0.07f) }, 0.0024f, 0.002f, out _), 0.003f);
                forma = Quitar(forma, Bola(Girar(d - new Vector3(0.047f, 0.03f, 0.072f), 0f, 48f, 9f), new Vector3(0.022f, 0.0085f, 0.02f)), 0.004f);
                var q = EnOreja(d);
                var oreja = Quitar(Oreja(q, 0.041f, 0.02f, 0.225f), Oreja(q - new Vector3(0f, 0.012f, 0.015f), 0.027f, 0.015f, 0.185f), 0.004f);
                return Unir(forma, oreja, 0.02f) * 0.82f;
            }
            return new Operador
            {
                clave = "anubis",
                tela = new Color(0.1f, 0.1f, 0.105f), manchaClara = new Color(0.2f, 0.18f, 0.145f), manchaOscura = new Color(0.035f, 0.035f, 0.04f),
                chaleco = new Color(0.075f, 0.072f, 0.07f), correaje = new Color(0.055f, 0.05f, 0.045f), guantes = new Color(0.045f, 0.045f, 0.05f),
                borde = new Color(1f, 0.68f, 0.22f), giro = 40f, inclinacion = 5f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Chacal", paso = 0.0017f, desde = new Vector3(-0.13f, -0.11f, -0.11f), hasta = new Vector3(0.13f, 0.32f, 0.27f), forma = Cabeza,
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                var ojo = Girar(d - new Vector3(0.047f, 0.03f, 0.072f), 0f, 48f, 9f);
                                var linea = Bola(ojo, new Vector3(0.027f, 0.0128f, 0.04f)) < 0f
                                    || Curva(d, new[] { new Vector3(0.062f, 0.026f, 0.06f), new Vector3(0.07f, 0.012f, 0.035f), new Vector3(0.076f, 0.014f, 0.005f) }, 0.0035f, 0.0015f, out _) < 0.004f
                                    || Tubo(d, new Vector3(0.05f, 0.02f, 0.07f), new Vector3(0.05f, -0.018f, 0.075f), 0.003f, 0.001f) < 0.004f;
                                var dentro = Oreja(EnOreja(d) - new Vector3(0f, 0.012f, 0.015f), 0.029f, 0.017f, 0.187f) < 0.0012f;
                                var anillo = Mathf.Abs(p.z - 0.165f) < 0.0045f && p.y > -0.05f || Mathf.Abs(p.z - 0.15f) < 0.002f && p.y > -0.05f;
                                return linea || dentro || anillo ? Metal(Oro, 0.8f) : new Pintura(obsidiana, 0.72f, 0.25f, Grano.Metal);
                            }
                        },
                        Ojos(new Vector3(0.045f, 0.03f, 0.066f), new Vector3(0.018f, 0.0062f, 0.012f), 9f, llama),
                        new Pieza
                        {
                            // Tocado de faraón: rayas de oro y negro que caen sobre el pecho
                            nombre = "Tocado", paso = 0.0021f, desde = new Vector3(-0.19f, -0.36f, -0.19f), hasta = new Vector3(0.19f, 0.15f, 0.13f),
                            forma = p =>
                            {
                                var d = Doblar(p);
                                var raya = Mathf.Sin((p.y - d.x * 0.35f) * 235f) * 0.0013f;
                                var casco = Mathf.Abs(Bola(p - new Vector3(0f, 0.02f, -0.028f), new Vector3(0.108f, 0.102f, 0.108f))) - 0.006f;
                                casco = Mathf.Max(casco, p.z - 0.022f - 0.35f * Mathf.Max(p.y - 0.045f, 0f));
                                var ala = Tubo(d, new Vector3(0.095f, 0.01f, -0.02f), new Vector3(0.128f, -0.115f, -0.012f), 0.022f, 0.034f);
                                var q = Girar(d - new Vector3(0.094f, -0.215f, 0.052f), -12f, 14f, 5f);
                                var caida = Caja(q, new Vector3(0.036f + 0.02f * Mathf.Clamp01(-q.y * 5f + 0.3f), 0.125f, 0.011f), 0.009f);
                                return (Unir(Unir(casco, ala, 0.02f), caida, 0.03f) + raya) * 0.8f;
                            },
                            pintura = p => Mathf.Sin((p.y - Mathf.Abs(p.x) * 0.35f) * 235f) > 0.1f
                                ? Metal(new Color(0.82f, 0.56f, 0.2f), 0.62f) : new Pintura(new Color(0.025f, 0.03f, 0.06f), 0.5f)
                        },
                        new Pieza
                        {
                            nombre = "Diadema", paso = 0.0015f, desde = new Vector3(-0.13f, 0.02f, -0.15f), hasta = new Vector3(0.13f, 0.16f, 0.15f),
                            forma = p =>
                            {
                                var cinta = Mathf.Max(Mathf.Abs(Bola(p - new Vector3(0f, 0.02f, -0.012f), new Vector3(0.112f, 0.108f, 0.115f))) - 0.004f, Mathf.Abs(p.y - 0.072f - p.z * 0.1f) - 0.009f);
                                var cobra = Curva(p, new[] { new Vector3(0f, 0.076f, 0.082f), new Vector3(0f, 0.09f, 0.103f), new Vector3(0f, 0.115f, 0.098f), new Vector3(0f, 0.13f, 0.108f), new Vector3(0f, 0.126f, 0.122f) }, 0.0078f, 0.0052f, out _);
                                var cuello = Bola(p - new Vector3(0f, 0.108f, 0.098f), new Vector3(0.0165f, 0.019f, 0.006f));
                                return Mathf.Min(cinta, Unir(cobra, cuello, 0.006f)) * 0.85f;
                            },
                            pintura = _ => Metal(Oro, 0.85f)
                        }
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, obsidiana),
                        Pectoral(c, 0.07f, 0.182f, Oro, lapis, Oro, new Color(0.04f, 0.45f, 0.42f), new Color(0.6f, 0.08f, 0.03f), lapis),
                        Radio(c, llama),
                        Capa(c.cuello, 0.23f, 0.35f, 1.12f, p => p.y < c.cuello.y - 1.05f && p.y > c.cuello.y - 1.09f
                            ? Metal(new Color(0.75f, 0.5f, 0.18f), 0.5f) : Pano(new Color(0.035f, 0.034f, 0.045f))),
                        Faldon(c, 0.095f, 0.115f, 0.42f, 0.03f, (x, y) =>
                        {
                            var centro = Mathf.Abs(x) < 0.3f;
                            if (Mathf.Abs(Mathf.Abs(x) - 0.33f) < 0.05f || Mathf.Abs(x) > 0.93f || y > 0.97f)
                                return Metal(Oro, 0.7f);
                            if (centro)
                                return Mathf.Repeat(y * 9f + Mathf.Abs(x), 1f) < 0.5f ? new Pintura(lapis, 0.7f) : Mathf.Repeat(y * 9f + Mathf.Abs(x), 1f) < 0.62f ? Metal(Oro, 0.7f) : new Pintura(new Color(0.55f, 0.07f, 0.03f), 0.6f);
                            return Mathf.Repeat(y * 13f + Mathf.Abs(x) * 0.8f, 1f) < 0.42f ? Metal(new Color(0.8f, 0.55f, 0.2f), 0.55f) : Pano(new Color(0.03f, 0.03f, 0.045f));
                        })
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 1.08f, 4, new Pintura(obsidiana, 0.72f, 0.35f, Grano.Metal), Metal(Oro, 0.8f)) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 1.08f, 4, new Pintura(obsidiana, 0.72f, 0.35f, Grano.Metal), Metal(Oro, 0.8f)) })
                }.Concat(Corazas(c, new Pintura(obsidiana, 0.72f, 0.35f, Grano.Metal), Metal(Oro, 0.8f), p => Mathf.Abs(p.x) < 0.004f || Mathf.Abs(Mathf.Repeat(p.y * 13f + Mathf.Abs(p.x) * 9f, 1f) - 0.5f) < 0.07f, Metal(Oro, 0.8f)))
                    .Append(Cinturon(c, new Color(0.11f, 0.1f, 0.095f), Metal(Oro, 0.82f), p =>
                    {
                        // Sol con alas
                        var d = Doblar(p);
                        var ala = Mathf.Max(Caja(d - new Vector3(0.062f, 0.006f + d.x * 0.16f, 0f), new Vector3(0.042f, 0.019f - d.x * 0.1f, 0.005f), 0.003f), -1f);
                        return Mathf.Min(Disco(p, 0.034f), ala + 0.0011f * Mathf.Sin(d.y * 700f));
                    }, new Pintura(lapis, 0.9f)))
            };
        }

        // --- Valquiria ----------------------------------------------------------

        static Operador Valquiria()
        {
            var hielo = new Color(0.35f, 0.8f, 1f);
            var plata = new Color(0.72f, 0.76f, 0.82f);
            float Yelmo(Vector3 p)
            {
                var d = Doblar(p);
                var casco = Bola(p - new Vector3(0f, 0.03f, -0.005f), new Vector3(0.1f, 0.108f, 0.115f));
                var cara = Bola(p - new Vector3(0f, -0.035f, 0.025f), new Vector3(0.078f, 0.1f, 0.085f));
                var forma = Unir(casco, cara, 0.03f);
                var nariz = Tubo(p, new Vector3(0f, 0.055f, 0.108f), new Vector3(0f, -0.055f, 0.118f), 0.0135f, 0.008f);
                forma = Unir(forma, nariz, 0.012f);
                var cresta = Mathf.Max(Caja(p - new Vector3(0f, 0.08f, -0.005f), new Vector3(0.0085f, 0.085f, 0.13f), 0.005f), casco - 0.02f);
                forma = Unir(forma, cresta, 0.006f);
                var borde = Mathf.Max(casco - 0.007f, Mathf.Abs(p.y - 0.032f + d.x * 0.12f) - 0.011f);
                forma = Unir(forma, borde, 0.004f);
                // Rendija de los ojos y de la boca
                forma = Quitar(forma, Bola(Girar(d - new Vector3(0.04f, 0.0f, 0.098f), 0f, 26f, 13f), new Vector3(0.03f, 0.0115f, 0.03f)), 0.004f);
                forma = Quitar(forma, Caja(p - new Vector3(0f, -0.09f, 0.11f), new Vector3(0.0045f, 0.034f, 0.03f), 0.002f), 0.003f);
                forma += 0.003f * Mathf.Clamp01(1f - Mathf.Abs(p.y + 0.055f + d.x * 0.5f) / 0.002f) * (p.z > 0f ? 1f : 0f);
                return forma * 0.88f;
            }
            // Ala de plumas de metal: pivote, ángulos y largo de la primera y la última pluma.
            Pieza Ala(string nombre, Vector3 pivote, int plumas, float desde, float hasta, float largoA, float largoB, float ancho, float fondo, float paso, Vector3 limite)
            {
                float Pluma(Vector3 p, out float altura, out float orilla)
                {
                    var d = Doblar(p) - pivote;
                    var angulo = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    var salto = (hasta - desde) / (plumas - 1);
                    var centro = Mathf.Round((angulo - desde) / salto);
                    var (mejor, a, b) = (float.MaxValue, 0f, 0f);
                    for (var i = centro - 2; i <= centro + 2; i++)
                    {
                        var n = Mathf.Clamp(i, 0, plumas - 1);
                        var g = (desde + salto * n) * Mathf.Deg2Rad;
                        var (eje, lado) = (new Vector2(Mathf.Cos(g), Mathf.Sin(g)), new Vector2(-Mathf.Sin(g), Mathf.Cos(g)));
                        var largo = Mathf.Lerp(largoA, largoB, n / (plumas - 1));
                        var (x, y) = (Vector2.Dot(new Vector2(d.x, d.y), lado), Vector2.Dot(new Vector2(d.x, d.y), eje));
                        var u = Mathf.Clamp01(y / largo);
                        // Las puntas se doblan hacia arriba.
                        x -= 0.05f * largo * u * u;
                        var medio = ancho * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(u, 5f))) * Mathf.Lerp(0.45f, 1f, Mathf.Min(u * 2.5f, 1f));
                        var z = d.z + fondo * u * u - n * 0.0055f;
                        var e = Mathf.Max(Mathf.Abs(x) - medio, Mathf.Max(Mathf.Abs(z) - 0.0035f - 0.003f * Mathf.Clamp01(1f - Mathf.Abs(x) / ancho), Mathf.Max(-y, y - largo)));
                        if (e < mejor)
                            (mejor, a, b) = (e, u, medio - Mathf.Abs(x));
                    }
                    (altura, orilla) = (a, b);
                    return mejor * 0.6f;
                }
                return new Pieza
                {
                    nombre = nombre, paso = paso, desde = new Vector3(-limite.x, pivote.y - limite.y, pivote.z - limite.z), hasta = new Vector3(limite.x, pivote.y + limite.y, pivote.z + 0.06f),
                    forma = p => Pluma(p, out _, out _),
                    pintura = p =>
                    {
                        Pluma(p, out var u, out var orilla);
                        if (u > 0.35f && orilla < ancho * 0.13f)
                            return new Pintura(hielo, 0.6f, 0.2f, Grano.Liso, 0.3f + 0.6f * u);
                        return Metal(Color.Lerp(plata, new Color(0.35f, 0.45f, 0.62f), u * 0.7f), 0.74f);
                    }
                };
            }
            return new Operador
            {
                clave = "valquiria",
                tela = new Color(0.6f, 0.64f, 0.69f), manchaClara = new Color(0.86f, 0.88f, 0.92f), manchaOscura = new Color(0.27f, 0.32f, 0.4f),
                chaleco = new Color(0.27f, 0.31f, 0.37f), correaje = new Color(0.17f, 0.19f, 0.23f), guantes = new Color(0.12f, 0.14f, 0.18f),
                borde = new Color(0.4f, 0.75f, 1f), giro = -18f, inclinacion = 2f,
                vestir = c => new[]
                {
                    (new Marco(c.cabeza, c.mirada), new[]
                    {
                        new Pieza
                        {
                            nombre = "Yelmo", paso = 0.0018f, desde = new Vector3(-0.13f, -0.15f, -0.15f), hasta = new Vector3(0.13f, 0.18f, 0.16f), forma = Yelmo,
                            pintura = p =>
                            {
                                var d = Doblar(p);
                                var dorado = Mathf.Abs(p.y - 0.032f + d.x * 0.12f) < 0.0115f || d.x < 0.0092f && p.y > 0.04f || Tubo(p, new Vector3(0f, 0.055f, 0.108f), new Vector3(0f, -0.055f, 0.118f), 0.0135f, 0.008f) < 0.001f;
                                return dorado ? Metal(Oro, 0.78f) : Metal(p.y < 0.02f ? new Color(0.5f, 0.55f, 0.62f) : plata, 0.76f);
                            }
                        },
                        Ojos(new Vector3(0.04f, 0f, 0.087f), new Vector3(0.025f, 0.0085f, 0.012f), 13f, hielo),
                        Ala("AlasDelYelmo", new Vector3(0.095f, 0.03f, -0.01f), 6, 82f, 22f, 0.24f, 0.13f, 0.02f, 0.05f, 0.0017f, new Vector3(0.27f, 0.29f, 0.1f))
                    }),
                    (new Marco(Vector3.zero, Quaternion.identity), new[]
                    {
                        Cuello(c, new Color(0.14f, 0.17f, 0.22f)),
                        CuelloDePelo(c.cuello + new Vector3(0f, -0.025f, -0.02f), 0.145f, 0.058f, new Color(1f, 1f, 1f), new Color(0.5f, 0.55f, 0.62f)),
                        Trenzas(c, new Color(0.86f, 0.62f, 0.3f)),
                        Ala("Alas", c.pecho + new Vector3(0.05f, 0.05f, -0.18f), 13, 80f, -58f, 0.66f, 0.27f, 0.036f, 0.09f, 0.0024f, new Vector3(0.63f, 0.72f, 0.2f)),
                        Ala("Cobertoras", c.pecho + new Vector3(0.05f, 0.05f, -0.15f), 10, 84f, -50f, 0.38f, 0.16f, 0.03f, 0.05f, 0.0024f, new Vector3(0.45f, 0.45f, 0.13f)),
                        Capa(c.cuello, 0.2f, 0.27f, 1f, p => Pano(new Color(0.16f, 0.27f, 0.45f) * (0.8f + 0.4f * Ruido(p * 16f)))),
                        Radio(c, hielo),
                        Faldon(c, 0.088f, 0.08f, 0.42f, 0.06f, (x, y) => Mathf.Abs(x) > 0.88f || y > 0.96f ? Metal(plata, 0.6f)
                            : Copo(x * 0.085f, (0.3f - y) * 0.42f, 0.056f, 0.0036f) || Copo(x * 0.085f, (y - 0.66f) * 0.42f, 0.038f, 0.003f) ? new Pintura(hielo, 0.4f, 0f, Grano.Liso, 0.95f)
                            : Pano(new Color(0.12f, 0.22f, 0.4f)))
                    }),
                    (EnHombro(c, true), new[] { Hombrera(true, 1.05f, 3, Metal(plata, 0.74f), Metal(Oro, 0.78f)) }),
                    (EnHombro(c, false), new[] { Hombrera(false, 1.05f, 3, Metal(plata, 0.74f), Metal(Oro, 0.78f)) })
                }.Concat(Corazas(c, Metal(plata, 0.74f), Metal(Oro, 0.78f), p => p.z > 0f && Copo(p.x, p.y + 0.18f, 0.036f, 0.0028f), new Pintura(hielo, 0.4f, 0f, Grano.Liso, 1f)))
                    .Append(Cinturon(c, new Color(0.3f, 0.33f, 0.38f), Metal(plata, 0.8f), p => Disco(p, 0.042f), new Pintura(hielo, 0.5f, 0f, Grano.Liso, 1f)))
            };
        }

        /// <summary>Copo de hielo de seis puntas.</summary>
        static bool Copo(float x, float y, float radio, float grueso)
        {
            var angulo = Mathf.Repeat(Mathf.Atan2(y, x) * Mathf.Rad2Deg, 60f) - 30f;
            var (lejos, lado) = (new Vector2(x, y).magnitude * Mathf.Cos(angulo * Mathf.Deg2Rad), new Vector2(x, y).magnitude * Mathf.Abs(Mathf.Sin(angulo * Mathf.Deg2Rad)));
            return lejos < radio && lado < grueso
                || lado < radio * 0.3f && (Mathf.Abs(lejos - lado * 0.6f - radio * 0.6f) < grueso || Mathf.Abs(lejos - lado * 0.6f - radio * 0.3f) < grueso * 0.8f);
        }

        static Pieza Trenzas(Cuerpo c, Color color)
        {
            var camino = Suave(12, c.cabeza + new Vector3(0.07f, -0.06f, 0f), c.cabeza + new Vector3(0.11f, -0.15f, 0.08f),
                c.cuello + new Vector3(0.085f, -0.09f, 0.17f), c.cuello + new Vector3(0.08f, -0.27f, 0.155f));
            return new Pieza
            {
                nombre = "Trenzas", paso = 0.0018f, desde = c.cuello + new Vector3(-0.17f, -0.32f, -0.04f), hasta = c.cuello + new Vector3(0.17f, 0.13f, 0.21f),
                forma = p =>
                {
                    var d = Doblar(p);
                    var trenza = Curva(d, camino, 0.0195f, 0.0125f, out var u);
                    var nudo = Mathf.Abs(Mathf.Sin(u * 38f + Mathf.Sign(d.x - 0.085f) * 0.8f));
                    return (trenza + (1f - nudo) * 0.006f + (u > 0.93f ? 0.004f : 0f)) * 0.6f;
                },
                pintura = p =>
                {
                    Curva(Doblar(p), camino, 0.0195f, 0.0125f, out var u);
                    return u is > 0.86f and < 0.92f ? Metal(Oro, 0.8f) : Pelo(color * 1.25f);
                }
            };
        }
    }
}
