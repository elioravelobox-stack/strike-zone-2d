using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Mapas;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    // Lo que comparten los legendarios: del cuerpo del artista a un personaje del juego. Cada diseño dice cómo se pinta cada punto del
    // cuerpo y qué le crece encima (PrepararLegendarios.Disenos.cs).
    public static partial class PrepararMilitares
    {
        /// <summary>Un punto de la superficie, con lo que decía de él la foto del artista.</summary>
        struct Sitio
        {
            public int mat, placa;
            public Vector3 p, n;
            public Color foto;
            // Lo claro que es dentro de su propia foto, de 0 a 1.
            public float gris, aspero, metal, emite;
            // A cuántos metros queda la arista más cercana y el pliegue hundido más cercano. Tres centímetros es que no hay.
            public float filo, hueco;
        }

        /// <summary>Cómo queda un punto. En las telas, lo que se tiñe toma el color del jugador.</summary>
        struct Mancha
        {
            public Color c;
            public float brillo, metal, luz, tine, hondo;
            public Mancha(Color c, float brillo, float metal, float luz = 0f, float tine = 0f) => (this.c, this.brillo, this.metal, this.luz, this.tine, hondo) = (c, brillo, metal, luz, tine, 0f);
        }

        sealed class Diseno
        {
            public string clave;
            public string[] fotos;
            public Dictionary<string, Vector3> sitios;
            public RectInt[] donde;
            public int[] caras;
            public float grados = 48f;
            /// <summary>El modelo no trae manos: no hay nada que quitar.</summary>
            public bool sinManos;
            /// <summary>Lo que sobra del modelo, por el centro de cada triángulo y su placa.</summary>
            public Func<Vector3, int, bool> sobra = (_, _) => false;
            public Func<int, int, Bounds, bool> rigida = (_, _, _) => false;
            public Dictionary<int, string> fijas = new();
            /// <summary>Uno en lo duro, y dos si además estorba en primera persona; en las telas, en negativo, los metros que ondean por abajo.</summary>
            public Func<int, int, float> modo = (_, _) => 1f;
            public Func<Sitio, Mancha> pinta;
            /// <summary>Las tiras de color de lo que crece encima: cuál, a lo largo y a lo ancho.</summary>
            public Func<int, float, float, Mancha> tira;
            public Color[] guante = { new(0.024f, 0.027f, 0.035f), new(0.09f, 0.1f, 0.13f), new(0.3f, 0.33f, 0.38f) };
            public Color laminas = new(0.075f, 0.085f, 0.12f), filo = new(0.66f, 0.71f, 0.8f);
            public Color borde = new(0.4f, 0.55f, 1f), luz = Color.white;
            /// <summary>Cuánto toma la luz el color de lo que ilumina, en vez de ser toda igual.</summary>
            public float luzPropia;
            /// <summary>Por cuánto se multiplica lo que no está encendido. El metal claro refleja demasiado y parece de juguete.</summary>
            public float sombra = 1f;
            public RectInt? piernas;
            /// <summary>Faldas y faldones: van con la cadera y siguen a medias a cada pierna, sin partirse por el centro.</summary>
            public Func<int, int, bool> falda = (_, _) => false;
            public Action<Modelado> extra;
            public Action<Brotes> brotes;
            public Action<Cuerpo, MeshCollider, List<Renderer>> adornos;
        }

        // La parte derecha de cada imagen es igual en todos: guantes, láminas del dorso y tiras de lo que crece.
        static readonly RectInt SitioGuantes = new(1408, 0, 640, 448), SitioDorso = new(1408, 448, 640, 32), SitioTiras = new(1408, 480, 640, 544);
        const int Tiras = 8;
        const int Suelto = 20, Rigido = 40;

        /// <summary>Lo que crece sobre el cuerpo y se dobla con él: cristales, ramas, setas y conchas.</summary>
        sealed class Brotes
        {
            public readonly List<Vector3> puntos = new(), normales = new(), raices = new();
            public readonly List<Vector2> dibujo = new();
            /// <summary>Los metros que ondea cada punto con el viento. Cero en lo duro.</summary>
            public readonly List<float> ondas = new();
            public readonly List<int> caras = new();
            readonly MeshCollider choque;
            readonly RectInt sitio;
            public readonly System.Random azar;

            public Brotes(MeshCollider choque, RectInt sitio, int semilla) => (this.choque, this.sitio, azar) = (choque, sitio, new System.Random(semilla));

            public float Azar(float de = 0f, float a = 1f) => Mathf.Lerp(de, a, (float)azar.NextDouble());

            /// <summary>Dónde da en el cuerpo un rayo, y hacia dónde mira ahí.</summary>
            public (Vector3 p, Vector3 n)? Toca(Vector3 desde, Vector3 hacia, float lejos = 1.5f)
            {
                if (!choque.Raycast(new Ray(desde, hacia.normalized), out var golpe, lejos))
                    return null;
                return (golpe.point, Vector3.Dot(golpe.normal, hacia) > 0f ? -golpe.normal : golpe.normal);
            }

            int Punto(Vector3 p, Vector3 n, Vector3 raiz, int tira, float u, float v)
            {
                puntos.Add(p);
                normales.Add(n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.up);
                raices.Add(raiz);
                ondas.Add(0f);
                dibujo.Add(EnSitio(sitio, new Vector2(Mathf.Clamp(u, 0.004f, 0.996f), (tira + Mathf.Clamp(v, 0.06f, 0.94f)) / Tiras)));
                return puntos.Count - 1;
            }

            void Tri(int a, int b, int c)
            {
                var n = Vector3.Cross(puntos[b] - puntos[a], puntos[c] - puntos[a]);
                if (n.sqrMagnitude < 1e-16f)
                    return;
                caras.AddRange(Vector3.Dot(n, normales[a] + normales[b] + normales[c]) >= 0f ? new[] { a, b, c } : new[] { a, c, b });
            }

            /// <summary>Un cristal de caras planas, encendido por la raíz.</summary>
            public void Cristal(Vector3 raiz, Vector3 hacia, float largo, float ancho, int tira, int lados = 5)
            {
                hacia.Normalize();
                var u = Vector3.Cross(hacia, Mathf.Abs(hacia.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(hacia, u);
                var gira = Azar(0f, 6.28f);
                var punta = raiz + hacia * largo + (u * Azar(-0.3f, 0.3f) + w * Azar(-0.3f, 0.3f)) * ancho;
                Vector3 En(int k, float t, float r) => raiz + hacia * (largo * t) + (u * Mathf.Cos(gira + 6.2832f * k / lados) + w * Mathf.Sin(gira + 6.2832f * k / lados)) * (ancho * r);
                for (var k = 0; k < lados; k++)
                {
                    var (a, b, c, d) = (En(k, -0.1f, 0.72f), En(k + 1, -0.1f, 0.72f), En(k + 1, 0.68f, 1f), En(k, 0.68f, 1f));
                    var n = Vector3.Cross(b - a, d - a);
                    n = Vector3.Dot(n, (a + c) / 2f - (raiz + hacia * (largo * 0.3f))) < 0f ? -n : n;
                    var v = 0.12f + 0.76f * ((k * 0.37f) % 1f);
                    var i = Punto(a, n, raiz, tira, 0f, v);
                    Punto(b, n, raiz, tira, 0f, v + 0.05f);
                    Punto(c, n, raiz, tira, 0.7f, v + 0.05f);
                    Punto(d, n, raiz, tira, 0.7f, v);
                    Tri(i, i + 1, i + 2);
                    Tri(i, i + 2, i + 3);
                    var m = Vector3.Cross(c - d, punta - d);
                    m = Vector3.Dot(m, (c + d) / 2f - (raiz + hacia * (largo * 0.6f))) < 0f ? -m : m;
                    var j = Punto(d, m, raiz, tira, 0.72f, v);
                    Punto(c, m, raiz, tira, 0.72f, v + 0.05f);
                    Punto(punta, m, raiz, tira, 1f, v);
                    Tri(j, j + 1, j + 2);
                }
            }

            /// <summary>Un racimo de cristales que sale de donde da el rayo.</summary>
            public void Racimo(Vector3 desde, Vector3 hacia, int cuantos, float largo, float ancho, float abre, int tira, Vector3 empuja = default)
            {
                if (Toca(desde, hacia) is not { } t)
                    return;
                var eje = (t.n + empuja).normalized;
                for (var k = 0; k < cuantos; k++)
                {
                    var lejos = Mathf.Sqrt((k + 0.3f) / cuantos);
                    var d = Quaternion.AngleAxis(k * 137.5f, eje) * Vector3.Cross(eje, Mathf.Abs(eje.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    var raiz = t.p + d * (lejos * abre) - eje * (0.012f + 0.35f * abre * lejos * lejos);
                    var tam = Mathf.Lerp(1f, 0.42f, lejos) * Azar(0.8f, 1.15f);
                    Cristal(raiz, eje + d * (0.75f * lejos), largo * tam, ancho * Mathf.Lerp(1f, 0.6f, lejos), tira);
                }
            }

            /// <summary>Una rama, un cuerno, una raíz o un tentáculo que sigue unos puntos.</summary>
            public void Rama(IReadOnlyList<Vector3> guia, Func<float, float> grueso, int lados, int tira, Vector3? raiz = null, float vueltas = 1f)
            {
                var camino = PrepararRelieves.Curva(guia, Mathf.Max(4, 3 * guia.Count));
                var lado = Vector3.zero;
                var primero = puntos.Count;
                for (var i = 0; i < camino.Count; i++)
                {
                    var t = i / (camino.Count - 1f);
                    var hacia = (camino[Mathf.Min(i + 1, camino.Count - 1)] - camino[Mathf.Max(i - 1, 0)]).normalized;
                    lado = lado == Vector3.zero ? Vector3.Cross(hacia, Mathf.Abs(hacia.y) < 0.9f ? Vector3.up : Vector3.right).normalized : Vector3.ProjectOnPlane(lado, hacia).normalized;
                    var otro = Vector3.Cross(hacia, lado);
                    for (var k = 0; k <= lados; k++)
                    {
                        var n = lado * Mathf.Cos(6.2832f * k / lados) + otro * Mathf.Sin(6.2832f * k / lados);
                        Punto(camino[i] + n * grueso(t), n, raiz ?? camino[i], tira, t * vueltas % 1.0001f, k / (float)lados);
                    }
                }
                for (var i = 0; i + 1 < camino.Count; i++)
                for (var k = 0; k < lados; k++)
                {
                    var a = primero + i * (lados + 1) + k;
                    Tri(a, a + 1, a + lados + 2);
                    Tri(a, a + lados + 2, a + lados + 1);
                }
            }

            /// <summary>Una figura de torno: radio y altura de cada anillo, y en qué tira y a qué parte de ella cae.</summary>
            public void Torno(Vector3 raiz, Vector3 eje, int vueltas, params (float r, float h, int tira, float u)[] perfil)
            {
                eje.Normalize();
                var u = Vector3.Cross(eje, Mathf.Abs(eje.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(eje, u);
                for (var i = 0; i + 1 < perfil.Length; i++)
                {
                    var (a, b) = (perfil[i], perfil[i + 1]);
                    if (a.tira != b.tira)
                        continue;
                    var primero = puntos.Count;
                    // Hacia fuera del perfil, según se recorre.
                    var (dr, dh) = (b.r - a.r, b.h - a.h);
                    for (var k = 0; k <= vueltas; k++)
                    {
                        var d = u * Mathf.Cos(6.2832f * k / vueltas) + w * Mathf.Sin(6.2832f * k / vueltas);
                        var n = d * dh - eje * dr;
                        Vector3 Suave(int otro) => otro >= 0 && otro + 1 < perfil.Length && perfil[otro].tira == a.tira && perfil[otro + 1].tira == a.tira
                            ? (d * (perfil[otro + 1].h - perfil[otro].h) - eje * (perfil[otro + 1].r - perfil[otro].r)).normalized : Vector3.zero;
                        Punto(raiz + d * a.r + eje * a.h, n.normalized + Suave(i - 1), raiz, a.tira, a.u, k * 3f / vueltas % 1.0001f);
                        Punto(raiz + d * b.r + eje * b.h, n.normalized + Suave(i + 1), raiz, b.tira, b.u, k * 3f / vueltas % 1.0001f);
                    }
                    for (var k = 0; k < vueltas; k++)
                    {
                        var c = primero + k * 2;
                        Tri(c, c + 1, c + 3);
                        Tri(c, c + 3, c + 2);
                    }
                }
            }

            /// <summary>Un camino que da vueltas a un brazo o una pierna, pegado a él.</summary>
            public List<Vector3> Enredar(Vector3 a, Vector3 b, float vueltas, float empieza, float alto, int cuantos = 14, float lejos = 0.17f)
            {
                var eje = (b - a).normalized;
                var u = Vector3.Cross(eje, Mathf.Abs(eje.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(eje, u);
                return Enumerable.Range(0, cuantos + 1).Select(i =>
                {
                    var t = i / (float)cuantos;
                    var angulo = empieza + 6.2832f * vueltas * t;
                    var d = u * Mathf.Cos(angulo) + w * Mathf.Sin(angulo);
                    var medio = Vector3.Lerp(a, b, t);
                    return Toca(medio + d * lejos, -d, lejos) is { } toca ? toca.p + d * alto : medio + d * 0.07f;
                }).ToList();
            }

            /// <summary>Una seta: pie, láminas por debajo y sombrero.</summary>
            public void Seta(Vector3 raiz, Vector3 eje, float radio, float alto, int vueltas, int arriba, int abajo, int pie)
            {
                Torno(raiz, eje, Mathf.Max(6, vueltas / 2), (radio * 0.2f, -0.015f, pie, 0f), (radio * 0.14f, alto * 0.5f, pie, 0.5f), (radio * 0.17f, alto, pie, 1f));
                Torno(raiz, eje, vueltas, (radio * 0.15f, alto, abajo, 0f), (radio * 0.65f, alto - radio * 0.02f, abajo, 0.6f), (radio * 0.97f, alto - radio * 0.2f, abajo, 1f),
                    (radio, alto - radio * 0.2f, arriba, 1f), (radio * 0.93f, alto + radio * 0.12f, arriba, 0.8f), (radio * 0.66f, alto + radio * 0.38f, arriba, 0.55f), (radio * 0.3f, alto + radio * 0.55f, arriba, 0.25f), (0.0004f, alto + radio * 0.6f, arriba, 0f));
            }

            /// <summary>Una celda de panal: seis lados y un hueco encendido arriba.</summary>
            public void Celda(Vector3 raiz, Vector3 eje, float radio, float alto, int lado, int tapa, float gira = 0f)
            {
                eje.Normalize();
                var u = Vector3.Cross(eje, Mathf.Abs(eje.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(eje, u);
                Vector3 En(int k, float r, float h) => raiz + (u * Mathf.Cos(gira + k * Mathf.PI / 3f) + w * Mathf.Sin(gira + k * Mathf.PI / 3f)) * (radio * r) + eje * h;
                for (var k = 0; k < 6; k++)
                {
                    var n = (En(k, 1f, 0f) + En(k + 1, 1f, 0f)) / 2f - raiz;
                    var i = Punto(En(k, 1f, -0.02f), n, raiz, lado, 0f, 0.1f);
                    Punto(En(k + 1, 1f, -0.02f), n, raiz, lado, 0f, 0.9f);
                    Punto(En(k + 1, 1f, alto), n, raiz, lado, 1f, 0.9f);
                    Punto(En(k, 1f, alto), n, raiz, lado, 1f, 0.1f);
                    Tri(i, i + 1, i + 2);
                    Tri(i, i + 2, i + 3);
                    var j = Punto(En(k, 1f, alto), eje, raiz, tapa, 1f, 0.2f);
                    Punto(En(k + 1, 1f, alto), eje, raiz, tapa, 1f, 0.8f);
                    Punto(En(k + 1, 0.74f, alto), eje, raiz, tapa, 0.74f, 0.8f);
                    Punto(En(k, 0.74f, alto), eje, raiz, tapa, 0.74f, 0.2f);
                    Punto(raiz + eje * (alto - radio * 0.35f), eje, raiz, tapa, 0f, 0.5f);
                    Tri(j, j + 1, j + 2);
                    Tri(j, j + 2, j + 3);
                    Tri(j + 3, j + 2, j + 4);
                }
            }

            /// <summary>Una superficie cualquiera, pintada con varias tiras seguidas: un ala, un sombrero.</summary>
            /// <param name="centro">De qué punto se aleja la única cara que tiene. Sin él, tiene las dos.</param>
            /// <param name="repite">Cuántas veces se repite el dibujo a lo ancho.</param>
            public void Vela(int largos, int anchos, Func<float, float, Vector3> en, int tira, int cuantas, Vector3 raiz, Func<float, float, float> ondea = null, Vector3? centro = null, int repite = 1)
            {
                foreach (var signo in centro == null ? new[] { 1f, -1f } : new[] { 1f })
                {
                    var primero = puntos.Count;
                    for (var i = 0; i <= largos; i++)
                    for (var k = 0; k <= anchos; k++)
                    {
                        var (a, b, p) = (i / (float)largos, k / (float)anchos, en(i / (float)largos, k / (float)anchos));
                        const float e = 0.012f;
                        var n = PrepararRelieves.Pieza.Recta(Vector3.Cross(en(Mathf.Min(a + e, 1f), b) - en(Mathf.Max(a - e, 0f), b), en(a, Mathf.Min(b + e, 1f)) - en(a, Mathf.Max(b - e, 0f)))) * signo;
                        if (centro is { } c && Vector3.Dot(n, p - c) < 0f)
                            n = -n;
                        Punto(centro == null ? p + n * 0.0006f : p, n, raiz, 0, a, 0.5f);
                        dibujo[^1] = EnSitio(sitio, new Vector2(Mathf.Clamp(a, 0.004f, 0.996f), (tira + Mathf.Clamp(b * repite % 1.0001f * cuantas, 0.05f, cuantas - 0.05f)) / Tiras));
                        ondas[^1] = ondea?.Invoke(a, b) ?? 0f;
                    }
                    for (var i = 0; i < largos; i++)
                    for (var k = 0; k < anchos; k++)
                    {
                        var c = primero + i * (anchos + 1) + k;
                        Tri(c, c + 1, c + anchos + 2);
                        Tri(c, c + anchos + 2, c + anchos + 1);
                    }
                }
            }

            /// <summary>Una hoja o una pluma: dos bordes y las dos caras.</summary>
            public void Hoja(IReadOnlyList<Vector3> una, IReadOnlyList<Vector3> otra, int tira, Vector3 raiz)
            {
                foreach (var signo in new[] { 1f, -1f })
                {
                    var primero = puntos.Count;
                    for (var i = 0; i < una.Count; i++)
                    {
                        var (antes, sigue) = (Mathf.Max(i - 1, 0), Mathf.Min(i + 1, una.Count - 1));
                        var n = Vector3.Cross(una[sigue] - una[antes], otra[i] - una[i] + (otra[antes] - una[antes]) * 0.01f) * signo;
                        Punto(una[i] + n.normalized * 0.0006f, n, raiz, tira, i / (una.Count - 1f), 0.06f);
                        Punto(otra[i] + n.normalized * 0.0006f, n, raiz, tira, i / (una.Count - 1f), 0.94f);
                    }
                    for (var i = 0; i + 1 < una.Count; i++)
                    {
                        var c = primero + i * 2;
                        Tri(c, c + 1, c + 3);
                        Tri(c, c + 3, c + 2);
                    }
                }
            }
        }

        // --- Dibujos ------------------------------------------------------------------------------------

        static Color Tono(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        static float Paso(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));
        static Color Escala(float t, params Color[] tonos)
        {
            t = Mathf.Clamp01(t) * (tonos.Length - 1);
            var i = Mathf.Min((int)t, tonos.Length - 2);
            return Color.Lerp(tonos[i], tonos[i + 1], t - i);
        }

        static float Suma(Vector3 p) => Ruido(p) * 0.55f + Ruido(p * 2.13f + Vector3.one * 7f) * 0.3f + Ruido(p * 4.37f + Vector3.one * 19f) * 0.15f;
        static Vector3 Torcido(Vector3 p, float fino, float cuanto) => p + new Vector3(Ruido(p * fino) - 0.5f, Ruido(p * fino + Vector3.one * 9f) - 0.5f, Ruido(p * fino + Vector3.one * 17f) - 0.5f) * cuanto;

        static float AlAzar(Vector3Int c, int n)
        {
            var h = (uint)(c.x * 73856093 ^ c.y * 19349663 ^ c.z * 83492791 ^ n * 2654435);
            h = (h ^ h >> 13) * 1274126177u;
            return ((h ^ h >> 16) & 0xffff) / 65535f;
        }

        /// <summary>Pedazos repartidos al azar: a cuántos metros queda el borde del suyo y un número propio de cada pedazo.</summary>
        static (float borde, float suyo) Pedazos(Vector3 p, Vector3 tam, int semilla = 0)
        {
            var q = new Vector3(p.x / tam.x, p.y / tam.y, p.z / tam.z);
            var celda = Vector3Int.FloorToInt(q);
            Vector3 Centro(Vector3Int c) => c + new Vector3(AlAzar(c, 1 + semilla), AlAzar(c, 2 + semilla), AlAzar(c, 3 + semilla)) * 0.9f;
            var (cerca, d, cual) = (Vector3.zero, float.MaxValue, celda);
            for (var i = 0; i < 27; i++)
            {
                var c = celda + new Vector3Int(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1);
                var s = Centro(c);
                if ((s - q).sqrMagnitude < d)
                    (cerca, d, cual) = (s, (s - q).sqrMagnitude, c);
            }
            var borde = float.MaxValue;
            for (var i = 0; i < 125; i++)
            {
                var s = Centro(cual + new Vector3Int(i % 5 - 2, i / 5 % 5 - 2, i / 25 - 2));
                if ((s - cerca).sqrMagnitude > 1e-6f)
                    borde = Mathf.Min(borde, Vector3.Dot((s + cerca) / 2f - q, (s - cerca).normalized));
            }
            return (borde * Mathf.Min(tam.x, Mathf.Min(tam.y, tam.z)), AlAzar(cual, 9 + semilla));
        }

        /// <summary>Celdas de panal vistas desde el lado hacia el que mira la superficie.</summary>
        static (float borde, float suyo) Panales(Vector3 p, Vector3 n, float radio)
        {
            var (x, y, z) = (Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            var q = z >= x && z >= y ? new Vector2(p.x, p.y) : x >= y ? new Vector2(p.z, p.y) : new Vector2(p.x, p.z);
            q /= radio;
            var (mejor, d, centro) = (Vector2Int.zero, float.MaxValue, Vector2.zero);
            const float ancho = 1.7320508f;
            var fila = Mathf.RoundToInt(q.y / 1.5f);
            for (var f = fila - 1; f <= fila + 1; f++)
            {
                var corre = (f & 1) == 0 ? 0f : 0.5f;
                var col = Mathf.RoundToInt(q.x / ancho - corre);
                for (var c = col - 1; c <= col + 1; c++)
                {
                    var s = new Vector2((c + corre) * ancho, f * 1.5f);
                    if ((s - q).sqrMagnitude < d)
                        (mejor, d, centro) = (new Vector2Int(c, f), (s - q).sqrMagnitude, s);
                }
            }
            var r = q - centro;
            var lejos = Mathf.Max(Mathf.Abs(r.x), Mathf.Abs(r.x) * 0.5f + Mathf.Abs(r.y) * 0.8660254f);
            return ((ancho / 2f - lejos) * radio, AlAzar(new Vector3Int(mejor.x, mejor.y, z >= x && z >= y ? 0 : x >= y ? 1 : 2), 5));
        }

        /// <summary>A cuánto pasa de un hueso la línea que entra recta por un punto de la piel: así se ve lo de dentro.</summary>
        static float AlTraves(Vector3 p, Vector3 n, Vector3 a, Vector3 b)
        {
            // Entre la línea p - n·s, con s de cero a veinte centímetros, y el tramo a-b.
            var (u, v, w) = (-n * 0.2f, b - a, p - a);
            var (uu, uv, vv, uw, vw) = (Vector3.Dot(u, u), Vector3.Dot(u, v), Vector3.Dot(v, v), Vector3.Dot(u, w), Vector3.Dot(v, w));
            var den = uu * vv - uv * uv;
            var s = den < 1e-9f ? 0f : Mathf.Clamp01((uv * vw - vv * uw) / den);
            var t = Mathf.Clamp01((uv * s + vw) / vv);
            s = Mathf.Clamp01((uv * t - uw) / uu);
            return (p + u * s - a - v * t).magnitude;
        }

        // --- Del modelo al personaje --------------------------------------------------------------------

        /// <summary>Añade al modelo una figura tallada, buscándola desde fuera alrededor de un eje.</summary>
        static void Tallar(Modelado m, Func<Vector3, float> figura, Vector3 de, Vector3 a, float radio, int largos, int alrededor, int mat)
        {
            var (puntos, normales, dibujo, puntas, material, placa) = (m.puntos.ToList(), m.normales.ToList(), m.dibujo.ToList(), m.puntas.ToList(), m.material.ToList(), m.placa.ToList());
            var primero = puntos.Count;
            var eje = (a - de).normalized;
            var u = Vector3.ProjectOnPlane(Vector3.forward, eje).normalized;
            var w = Vector3.Cross(eje, u);
            var tocados = new List<bool>();
            for (var i = 0; i <= largos; i++)
            for (var k = 0; k <= alrededor; k++)
            {
                var angulo = 2f * Mathf.PI * (k / (float)alrededor - 0.5f);
                var (medio, d) = (Vector3.Lerp(de, a, i / (float)largos), u * Mathf.Cos(angulo) + w * Mathf.Sin(angulo));
                var (fuera, dentro, toca) = (radio, 0f, false);
                for (var j = 1; j <= 80 && !toca; j++)
                {
                    var r = radio * (1f - j / 80f);
                    if (figura(medio + d * r) < 0f)
                        (toca, dentro) = (true, r);
                    else
                        fuera = r;
                }
                for (var j = 0; toca && j < 10; j++)
                {
                    var r = (fuera + dentro) / 2f;
                    (fuera, dentro) = figura(medio + d * r) < 0f ? (fuera, r) : (r, dentro);
                }
                var p = medio + d * (toca ? dentro : 0f);
                const float e = 0.0006f;
                var n = new Vector3(figura(p + Vector3.right * e) - figura(p - Vector3.right * e), figura(p + Vector3.up * e) - figura(p - Vector3.up * e), figura(p + Vector3.forward * e) - figura(p - Vector3.forward * e));
                puntos.Add(p);
                normales.Add(n.sqrMagnitude > 1e-14f ? n.normalized : d);
                dibujo.Add(new Vector2(k / (float)alrededor, i / (float)largos));
                tocados.Add(toca);
            }
            for (var i = 0; i < largos; i++)
            for (var k = 0; k < alrededor; k++)
            {
                var (x, y) = (i * (alrededor + 1) + k, (i + 1) * (alrededor + 1) + k);
                if (!tocados[x] && !tocados[x + 1] && !tocados[y] && !tocados[y + 1])
                    continue;
                foreach (var (b, c, d) in new[] { (x, x + 1, y + 1), (x, y + 1, y) })
                {
                    var n = Vector3.Cross(puntos[primero + c] - puntos[primero + b], puntos[primero + d] - puntos[primero + b]);
                    var bien = Vector3.Dot(n, normales[primero + b] + normales[primero + c] + normales[primero + d]) >= 0f;
                    puntas.AddRange(bien ? new[] { primero + b, primero + c, primero + d } : new[] { primero + b, primero + d, primero + c });
                    material.Add(mat);
                    placa.Add(m.placas);
                }
            }
            m.placas++;
            (m.puntos, m.normales, m.dibujo, m.puntas, m.material, m.placa) = (puntos.ToArray(), normales.ToArray(), dibujo.ToArray(), puntas.ToArray(), material.ToArray(), placa.ToArray());
        }

        /// <summary>
        /// Añade un pedrusco de caras planas: un elipsoide tallado a golpes. Cada cara tiene su trozo dentro de la celda de la imagen, y
        /// el del otro lado del cuerpo, que es su espejo, usa la misma.
        /// </summary>
        /// <returns>Su número de placa.</returns>
        static int Roca(Modelado m, int mat, Rect celda, int semilla, Vector3 medio, Vector3 radios, Quaternion gira, float lado = 1f, int golpes = 15, float suelo = -1f)
        {
            var azar = new System.Random(semilla);
            float Al(float de, float a) => Mathf.Lerp(de, a, (float)azar.NextDouble());
            var planos = Enumerable.Range(0, golpes).Select(k =>
            {
                var (y, a) = (1f - 2f * (k + 0.5f) / golpes, k * 2.39996f + Al(-0.35f, 0.35f));
                var r = Mathf.Sqrt(1f - y * y);
                return (n: new Vector3(r * Mathf.Cos(a) + Al(-0.14f, 0.14f), y + Al(-0.14f, 0.14f), r * Mathf.Sin(a) + Al(-0.14f, 0.14f)).normalized, h: Al(0.74f, 0.94f));
            }).ToList();
            if (suelo > -1f)
                planos.Add((Quaternion.Inverse(gira) * Vector3.down, -suelo));
            var caras = new List<(List<Vector3> puntos, Vector3 n, Vector3 u, Vector3 w)>();
            foreach (var (n, h) in planos)
            {
                var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(n, u);
                var borde = new List<Vector3> { n * h + (u + w) * 3f, n * h + (w - u) * 3f, n * h - (u + w) * 3f, n * h + (u - w) * 3f };
                foreach (var (otro, tope) in planos)
                {
                    if (otro == n)
                        continue;
                    var corta = new List<Vector3>();
                    for (var i = 0; i < borde.Count; i++)
                    {
                        var (a, b) = (borde[i], borde[(i + 1) % borde.Count]);
                        var (da, db) = (Vector3.Dot(otro, a) - tope, Vector3.Dot(otro, b) - tope);
                        if (da <= 0f)
                            corta.Add(a);
                        if (da < 0f != db < 0f && Mathf.Abs(da - db) > 1e-9f)
                            corta.Add(Vector3.Lerp(a, b, da / (da - db)));
                    }
                    borde = corta;
                }
                if (borde.Count >= 3)
                    caras.Add((borde.Select(q => Vector3.Scale(q, radios)).ToList(), n, u, w));
            }
            var fila = Mathf.CeilToInt(Mathf.Sqrt(caras.Count));
            var (puntos, normales, dibujo, puntas, material, placa) = (m.puntos.ToList(), m.normales.ToList(), m.dibujo.ToList(), m.puntas.ToList(), m.material.ToList(), m.placa.ToList());
            // La misma escala para todas las caras, la de la más grande.
            var planas = caras.Select(c =>
            {
                var n = new Vector3(c.n.x / radios.x, c.n.y / radios.y, c.n.z / radios.z).normalized;
                var u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(n, u);
                var en = c.puntos.Select(q => new Vector2(Vector3.Dot(q, u), Vector3.Dot(q, w))).ToArray();
                var (de, a) = (new Vector2(en.Min(q => q.x), en.Min(q => q.y)), new Vector2(en.Max(q => q.x), en.Max(q => q.y)));
                return (n, en: en.Select(q => q - (de + a) / 2f).ToArray(), ancho: Mathf.Max(a.x - de.x, a.y - de.y));
            }).ToArray();
            var escala = 0.94f / planas.Max(c => c.ancho);
            for (var k = 0; k < caras.Count; k++)
            {
                var primero = puntos.Count;
                Vector3 Fuera(Vector3 v) => Vector3.Scale(gira * v, new Vector3(lado, 1f, 1f));
                for (var i = 0; i < caras[k].puntos.Count; i++)
                {
                    puntos.Add(Vector3.Scale(medio, new Vector3(lado, 1f, 1f)) + Fuera(caras[k].puntos[i]));
                    normales.Add(Fuera(planas[k].n).normalized);
                    var en = (new Vector2(k % fila + 0.5f, k / fila + 0.5f) + planas[k].en[i] * escala) / fila;
                    dibujo.Add(new Vector2(celda.x + celda.width * en.x, celda.y + celda.height * en.y));
                }
                for (var i = 1; i + 1 < caras[k].puntos.Count; i++)
                {
                    var (a, b, c) = (primero, primero + i, primero + i + 1);
                    puntas.AddRange(Vector3.Dot(Vector3.Cross(puntos[b] - puntos[a], puntos[c] - puntos[a]), normales[a]) >= 0f ? new[] { a, b, c } : new[] { a, c, b });
                    material.Add(mat);
                    placa.Add(m.placas);
                }
            }
            (m.puntos, m.normales, m.dibujo, m.puntas, m.material, m.placa) = (puntos.ToArray(), normales.ToArray(), dibujo.ToArray(), puntas.ToArray(), material.ToArray(), placa.ToArray());
            return m.placas++;
        }

        // Qué punto del cuerpo cae en cada punto de la imagen final. La cuarta cifra dice si cae alguno.
        static (Vector4[] donde, Vector3[] mira, int[] cual) Hornear(Modelado m, List<int> caras, RectInt[] sitios)
        {
            var (donde, mira, cual) = (new Vector4[AnchoFinal * AltoFinal], new Vector3[AnchoFinal * AltoFinal], new int[AnchoFinal * AltoFinal]);
            foreach (var c in caras)
            {
                var sitio = sitios[m.material[c]];
                Vector2 En(int k) => Vector2.Scale(EnSitio(sitio, m.dibujo[m.puntas[c * 3 + k]]), new Vector2(AnchoFinal, AltoFinal));
                var (a, b, d) = (En(0), En(1), En(2));
                var area = (b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x);
                if (Mathf.Abs(area) < 1e-4f)
                    continue;
                var margen = 1.6f * Mathf.Max((b - a).magnitude, Mathf.Max((d - b).magnitude, (a - d).magnitude)) / Mathf.Abs(area);
                var (x0, x1) = (Mathf.Max(sitio.x, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, d.x))) - 2), Mathf.Min(sitio.xMax - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, d.x))) + 2));
                var (y0, y1) = (Mathf.Max(sitio.y, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, d.y))) - 2), Mathf.Min(sitio.yMax - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, d.y))) + 2));
                for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var w1 = ((p.x - a.x) * (d.y - a.y) - (p.y - a.y) * (d.x - a.x)) / area;
                    var w2 = ((b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x)) / area;
                    var dentro = Mathf.Min(1f - w1 - w2, Mathf.Min(w1, w2));
                    var n = y * AnchoFinal + x;
                    if (dentro < -margen || dentro < 0f && donde[n].w > 0f || donde[n].w >= 1f)
                        continue;
                    Vector4 s = m.puntos[m.puntas[c * 3]] * (1f - w1 - w2) + m.puntos[m.puntas[c * 3 + 1]] * w1 + m.puntos[m.puntas[c * 3 + 2]] * w2;
                    s.w = dentro < 0f ? 0.5f : 1f;
                    (donde[n], cual[n]) = (s, c);
                    mira[n] = (m.normales[m.puntas[c * 3]] * (1f - w1 - w2) + m.normales[m.puntas[c * 3 + 1]] * w1 + m.normales[m.puntas[c * 3 + 2]] * w2).normalized;
                }
            }
            return (donde, mira, cual);
        }

        /// <summary>De cada punto de la imagen, a cuánto queda la arista que sobresale y el pliegue que se hunde más cercanos.</summary>
        static (float[] filo, float[] hueco) Aristas(Modelado m, List<int> caras, Vector4[] donde)
        {
            const float casilla = 0.02f, tope = 0.03f;
            var lados = new Dictionary<(Vector3Int, Vector3Int), (Vector3 a, Vector3 b, Vector3 n, Vector3 medio, int cuantas, float dobla)>();
            foreach (var c in caras)
            {
                var (a, b, d) = (m.puntos[m.puntas[c * 3]], m.puntos[m.puntas[c * 3 + 1]], m.puntos[m.puntas[c * 3 + 2]]);
                var n = Vector3.Cross(b - a, d - a);
                if (n.sqrMagnitude < 1e-16f)
                    continue;
                n = n.normalized;
                foreach (var (x, y) in new[] { (a, b), (b, d), (d, a) })
                {
                    var (i, j) = (Vector3Int.RoundToInt(x * 20000f), Vector3Int.RoundToInt(y * 20000f));
                    if (i == j)
                        continue;
                    var llave = (i.x, i.y, i.z).CompareTo((j.x, j.y, j.z)) < 0 ? (i, j) : (j, i);
                    var medio = (a + b + d) / 3f;
                    if (!lados.TryGetValue(llave, out var otro))
                        lados[llave] = (x, y, n, medio, 1, 0f);
                    else
                        // Positivo si la arista sobresale, negativo si se hunde.
                        lados[llave] = (otro.a, otro.b, otro.n, otro.medio, otro.cuantas + 1, Vector3.Angle(otro.n, n) * (Vector3.Dot(otro.n, medio - otro.medio) < 0f ? 1f : -1f));
                }
            }
            var (salen, entran) = (new Dictionary<Vector3Int, List<(Vector3, Vector3)>>(), new Dictionary<Vector3Int, List<(Vector3, Vector3)>>());
            foreach (var l in lados.Values)
            {
                var mapa = l.cuantas == 1 || l.dobla is > 34f and < 170f ? salen : l.dobla is < -34f and > -170f ? entran : null;
                if (mapa == null)
                    continue;
                var trozos = Mathf.CeilToInt((l.b - l.a).magnitude / casilla) + 1;
                foreach (var celda in Enumerable.Range(0, trozos + 1).Select(k => Vector3Int.FloorToInt(Vector3.Lerp(l.a, l.b, k / (float)trozos) / casilla)).Distinct())
                {
                    if (!mapa.TryGetValue(celda, out var lista))
                        mapa[celda] = lista = new List<(Vector3, Vector3)>();
                    lista.Add((l.a, l.b));
                }
            }
            float Cerca(Dictionary<Vector3Int, List<(Vector3, Vector3)>> mapa, Vector3 p)
            {
                var (d, celda) = (tope * tope, Vector3Int.FloorToInt(p / casilla));
                for (var i = 0; i < 27; i++)
                {
                    if (!mapa.TryGetValue(celda + new Vector3Int(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1), out var lista))
                        continue;
                    foreach (var (a, b) in lista)
                    {
                        var t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / Mathf.Max((b - a).sqrMagnitude, 1e-12f));
                        d = Mathf.Min(d, (p - a - (b - a) * t).sqrMagnitude);
                    }
                }
                return Mathf.Sqrt(d);
            }
            var (filo, hueco) = (new float[donde.Length], new float[donde.Length]);
            Parallel.For(0, AltoFinal, y =>
            {
                for (var n = y * AnchoFinal; n < (y + 1) * AnchoFinal; n++)
                {
                    if (donde[n].w > 0f)
                        (filo[n], hueco[n]) = (Cerca(salen, donde[n]), Cerca(entran, donde[n]));
                }
            });
            return (filo, hueco);
        }

        static Foto LeerAlguna(string sinFinal, params string[] finales)
        {
            foreach (var final in finales)
            foreach (var tipo in new[] { ".png", ".jpeg", ".jpg" })
            {
                if (File.Exists(sinFinal + final + tipo))
                    return Leer(sinFinal + final + tipo);
            }
            return null;
        }

        static void Construir(Diseno d, RuntimeAnimatorController control)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            var carpeta = $"{Descargas}{d.clave}/";
            var m = LeerModelo(carpeta + "cuerpo.bin");
            // Algún artista dibujó en la casilla de al lado: se devuelve a la suya.
            foreach (var mat in m.material.Distinct().ToArray())
            {
                var suyos = Enumerable.Range(0, m.material.Length).Where(c => m.material[c] == mat).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).Distinct().ToArray();
                var corre = new Vector2(Mathf.Floor(suyos.Min(i => m.dibujo[i].x) + 0.01f), Mathf.Floor(suyos.Min(i => m.dibujo[i].y) + 0.01f));
                foreach (var i in suyos)
                    m.dibujo[i] -= corre;
            }
            d.extra?.Invoke(m);
            var antes = m.puntas.Length / 3;
            var medios = Enumerable.Range(0, antes).Select(c => (m.puntos[m.puntas[c * 3]] + m.puntos[m.puntas[c * 3 + 1]] + m.puntos[m.puntas[c * 3 + 2]]) / 3f).ToArray();
            var cajas = Enumerable.Range(0, antes).GroupBy(c => m.placa[c]).ToDictionary(g => g.Key, g =>
            {
                var caja = new Bounds(m.puntos[m.puntas[g.First() * 3]], Vector3.zero);
                foreach (var c in g)
                for (var k = 0; k < 3; k++)
                    caja.Encapsulate(m.puntos[m.puntas[c * 3 + k]]);
                return caja;
            });
            var choque = Choque(m);
            bool Dura(int c) => d.rigida(m.material[c] % Suelto, m.placa[c], cajas[m.placa[c]]);
            var sirven = new HashSet<int>(Enumerable.Range(0, antes).Where(c => !d.sobra(medios[c], m.placa[c]) && (d.sinManos || EnLaMano(Dura(c) ? cajas[m.placa[c]].center : medios[c], d.sitios) < 0.004f)));
            var visibles = SeVen(m, choque, _ => true).Where(sirven.Contains).ToList();
            var horno = Hornear(m, visibles, d.donde);
            var aristas = Aristas(m, visibles, horno.donde);
            var (materialAntes, placaAntes) = (m.material, m.placa);

            var suyo = new int[m.puntos.Length];
            for (var c = 0; c < antes; c++)
            for (var k = 0; k < 3; k++)
                suyo[m.puntas[c * 3 + k]] = c;
            var (quedan, puestos) = (new List<int>(), (Vector3[])m.puntos.Clone());
            for (var mat = 0; mat < d.caras.Length; mat++)
            {
                var mudan = new Vector3[m.puntos.Length];
                var suyas = Aligerador.Reducir(m.puntos, visibles.Where(c => m.material[c] == mat).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).ToArray(), d.caras[mat], mudan);
                foreach (var i in suyas)
                    puestos[i] = mudan[i];
                quedan.AddRange(suyas);
            }
            m.puntos = puestos;
            var deCara = Enumerable.Range(0, quedan.Count / 3).Select(c => suyo[quedan[c * 3]]).ToArray();
            m.material = deCara.Select(c => materialAntes[c] + (d.rigida(materialAntes[c], placaAntes[c], cajas[placaAntes[c]]) ? Rigido : Suelto)).ToArray();
            m.placa = deCara.Select(c => placaAntes[c]).ToArray();
            m.puntas = quedan.ToArray();
            Alisar(m, d.grados);
            var rincones = Rincones(m, choque);

            var objeto = PonerHuesos(m, d.sitios, material => material >= Rigido, d.fijas, SitioGuantes, out var numero, out var deLaFoto, SitioDorso, d.piernas);
            var (colores, relieve) = Pintar(d, carpeta + "textures/", horno, aristas, materialAntes, placaAntes, deLaFoto);
            var piel = objeto.GetComponentInChildren<SkinnedMeshRenderer>();
            var malla = piel.sharedMesh;
            var (dibujo, duro, puesto) = (malla.uv, new float[malla.vertexCount], new bool[malla.vertexCount]);
            var cadera = d.sitios["Pelvis"].y;
            var enReposo = malla.vertices;
            for (var c = 0; c < m.material.Length; c++)
            for (var k = 0; k < 3; k++)
            {
                var v = m.puntas[c * 3 + k];
                if (puesto[v])
                    continue;
                puesto[v] = true;
                if (m.material[c] < Suelto)
                {
                    duro[v] = 1f;
                    continue;
                }
                dibujo[v] = EnSitio(d.donde[m.material[c] % Suelto], dibujo[v]);
                var modo = d.modo(m.material[c] % Suelto, m.placa[c]);
                duro[v] = modo > 0f ? modo : modo * Mathf.Pow(Mathf.Clamp01((cadera - enReposo[v].y) / 0.6f), 1.5f) - 3e-5f;
            }
            var (puntos, normales, uv, pesos, quieto, caras) = (enReposo.ToList(), malla.normals.ToList(), dibujo.ToList(), malla.boneWeights.ToList(),
                enReposo.Select((p, i) => new Vector4(i < rincones.Length ? rincones[i] : 0.9f, p.x * 9f - p.y * 5f, p.y, duro[i])).ToList(), m.puntas.ToList());

            // Las faldas: arriba con la cadera y abajo, a medias, con la pierna de su lado.
            var (muslos, deLado) = ((numero["L Thigh"], numero["R Thigh"]), Mathf.Sign(malla.bindposes[numero["L Thigh"]].inverse.GetPosition().x));
            foreach (var v in Enumerable.Range(0, m.material.Length).Where(c => m.material[c] >= Suelto && d.falda(m.material[c] % Suelto, m.placa[c])).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).Distinct())
            {
                var baja = 0.62f * Mathf.SmoothStep(0f, 1f, (cadera - enReposo[v].y) / 0.45f);
                var izquierda = Mathf.SmoothStep(0f, 1f, 0.5f + 0.5f * deLado * enReposo[v].x / 0.13f);
                pesos[v] = new BoneWeight { boneIndex0 = numero["Pelvis"], weight0 = 1f - baja, boneIndex1 = muslos.Item1, weight1 = baja * izquierda, boneIndex2 = muslos.Item2, weight2 = baja * (1f - izquierda) };
            }

            var brotes = new Brotes(choque, SitioTiras, d.clave.Length * 31 + d.clave[0]);
            if (d.brotes != null)
            {
                d.brotes(brotes);
                var deCuerpo = m.puntas.Take(quedan.Count).Distinct().ToArray();
                var suyos = new int[brotes.puntos.Count];
                Parallel.For(0, suyos.Length, i =>
                {
                    var cerca = float.MaxValue;
                    foreach (var v in deCuerpo)
                    {
                        var lejos = (enReposo[v] - brotes.raices[i]).sqrMagnitude;
                        if (lejos < cerca)
                            (cerca, suyos[i]) = (lejos, v);
                    }
                });
                var primero = puntos.Count;
                for (var i = 0; i < suyos.Length; i++)
                {
                    puntos.Add(brotes.puntos[i]);
                    normales.Add(brotes.normales[i]);
                    uv.Add(brotes.dibujo[i]);
                    pesos.Add(pesos[suyos[i]]);
                    var hondo = (brotes.puntos[i] - brotes.raices[i]).magnitude;
                    quieto.Add(new Vector4(Mathf.Lerp(0.55f, 1f, hondo / 0.05f), brotes.puntos[i].x * 5f - brotes.puntos[i].y * 4f, brotes.puntos[i].y, brotes.ondas[i] > 0f ? -brotes.ondas[i] - 3e-5f : 1f));
                }
                caras.AddRange(brotes.caras.Select(i => i + primero));
            }
            var poses = malla.bindposes;
            malla.Clear();
            malla.indexFormat = IndexFormat.UInt32;
            malla.SetVertices(puntos);
            malla.SetNormals(normales);
            malla.SetUVs(0, uv);
            malla.SetUVs(1, quieto);
            malla.boneWeights = pesos.ToArray();
            malla.bindposes = poses;
            malla.SetTriangles(caras, 0);
            malla.RecalculateTangents();

            var cuerpo = Unir(objeto, d.clave);
            var cerca = GuardarLegendaria(SoloLoUsado(cuerpo.malla, cuerpo.malla.triangles.ToList()), d.clave);
            var sitiosDeLejos = new Vector3[cerca.vertexCount];
            var lejos = GuardarLegendaria(SoloLoUsado(cerca, Aligerador.Reducir(cerca.vertices, cerca.triangles, CarasDeLejos, sitiosDeLejos), sitiosDeLejos), d.clave + "_lejos");
            var ruta = $"{TallerLegendarios}{d.clave}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(Shader.Find("LightWars/Legendario")), ruta);
            material.SetTexture("_Colores", colores);
            material.SetTexture("_Relieve", relieve);
            material.SetColor("_Borde", d.borde);
            material.SetColor("_Luz", d.luz);
            material.SetFloat("_LuzPropia", d.luzPropia);
            EditorUtility.SetDirty(material);
            var vestido = Piel(cuerpo, "Piel", cerca, material, SkinQuality.Bone4);
            PonerDePie(cuerpo);
            var adornos = new List<Renderer>();
            d.adornos?.Invoke(cuerpo, choque, adornos);
            Object.DestroyImmediate(choque.gameObject);
            Terminar(cuerpo, vestido, lejos, control, null, adornos.ToArray());
            Debug.Log($"MIL {d.clave}: de {antes} a {cerca.GetIndexCount(0) / 3} triángulos de cerca ({brotes.caras.Count / 3} crecidos) y {lejos.GetIndexCount(0) / 3} de lejos, {cerca.vertexCount} puntos, {reloj.Elapsed.TotalSeconds:0} s");
        }

        static (Texture2D colores, Texture2D relieve) Pintar(Diseno d, string carpeta, (Vector4[] donde, Vector3[] mira, int[] cual) horno, (float[] filo, float[] hueco) aristas, int[] materiales, int[] placas, Rect deLaFoto)
        {
            var (colores, relieve) = (new Color[AnchoFinal * AltoFinal], new Color[AnchoFinal * AltoFinal]);
            Array.Fill(colores, new Color(0.03f, 0.03f, 0.035f, 0f));
            Array.Fill(relieve, new Color(0.5f, 0.5f, 0.2f, 0f));
            var hondo = new float[AnchoFinal * AltoFinal];
            static float Gris(Color32 c) => (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
            void Poner(int n, Mancha s, bool tela, float nx, float ny)
            {
                var k = Mathf.Lerp(d.sombra, 1f, s.luz);
                colores[n] = new Color(Mathf.Clamp01(s.c.r * k), Mathf.Clamp01(s.c.g * k), Mathf.Clamp01(s.c.b * k), Mathf.Clamp01(s.luz));
                relieve[n] = new Color(nx, ny, Mathf.Clamp01(s.brillo), Mathf.Clamp01(tela ? s.tine : s.metal));
                hondo[n] = s.hondo;
            }
            for (var mat = 0; mat < d.donde.Length; mat++)
            {
                var sitio = d.donde[mat];
                var hay = mat < d.fotos.Length && d.fotos[mat] != null;
                var color = hay ? LeerAlguna(carpeta + d.fotos[mat], "_baseColor", "_diffuse") : null;
                var normal = hay ? LeerAlguna(carpeta + d.fotos[mat], "_normal") : null;
                var metal = hay ? LeerAlguna(carpeta + d.fotos[mat], "_metallicRoughness") : null;
                var espejo = hay && metal == null ? LeerAlguna(carpeta + d.fotos[mat], "_specularGlossiness") : null;
                var emite = hay ? LeerAlguna(carpeta + d.fotos[mat], "_emissive") : null;
                var (bajo, alto) = (0f, 1f);
                if (color != null)
                {
                    var orden = Enumerable.Range(0, 40000).Select(i => Gris(color.pixeles[(int)((long)i * 7919 * 13 % color.pixeles.Length)])).Where(g => g > 0.02f).OrderBy(g => g).ToArray();
                    (bajo, alto) = (orden[orden.Length / 25], orden[orden.Length * 49 / 50]);
                }
                Parallel.For(0, sitio.height, y =>
                {
                    for (var x = 0; x < sitio.width; x++)
                    {
                        var n = (sitio.y + y) * AnchoFinal + sitio.x + x;
                        if (horno.donde[n].w <= 0f)
                            continue;
                        static Color De32(Color32 c) => new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
                        var c = horno.cual[n];
                        var s = new Sitio { mat = mat, placa = placas[c], p = horno.donde[n], n = horno.mira[n], foto = Color.gray, gris = 0.5f, aspero = 0.5f, filo = aristas.filo[n], hueco = aristas.hueco[n] };
                        var r = new Color(0.5f, 0.5f, 1f);
                        if (color != null)
                        {
                            s.foto = Media(sitio, color, x, y, i => De32(color.pixeles[i]));
                            s.gris = Mathf.Clamp01(Mathf.InverseLerp(bajo, alto, 0.3f * s.foto.r + 0.59f * s.foto.g + 0.11f * s.foto.b));
                        }
                        if (normal != null)
                            r = Media(sitio, normal, x, y, i => De32(normal.pixeles[i]));
                        if (metal != null)
                        {
                            var q = Media(sitio, metal, x, y, i => De32(metal.pixeles[i]));
                            (s.aspero, s.metal) = (q.g, q.b);
                        }
                        else if (espejo != null)
                        {
                            var q = Media(sitio, espejo, x, y, i => De32(espejo.pixeles[i]));
                            (s.aspero, s.metal) = (1f - q.a, Mathf.Max(q.r, Mathf.Max(q.g, q.b)));
                        }
                        if (emite != null)
                        {
                            var q = Media(sitio, emite, x, y, i => De32(emite.pixeles[i]));
                            s.emite = Mathf.Max(q.r, Mathf.Max(q.g, q.b));
                        }
                        Poner(n, d.pinta(s), d.modo(mat, s.placa) < 0f, r.r, r.g);
                    }
                });
            }
            // Los guantes del soldado y, si hacen falta, sus botas, en los tonos del personaje.
            var militar = DeLosGuantesDe;
            Foto Trozo(string que, Rect de)
            {
                var foto = Leer(Ruta($"{Fotos}{militar.modelo}/{militar.prefijo}_", "body", que));
                var (x0, y0, an, al) = ((int)(de.x * foto.ancho), (int)(de.y * foto.alto), (int)(de.width * foto.ancho), (int)(de.height * foto.alto));
                return new Foto { ancho = an, alto = al, pixeles = Enumerable.Range(0, an * al).Select(i => foto.pixeles[Mathf.Clamp(y0 + i / an, 0, foto.alto - 1) * foto.ancho + Mathf.Clamp(x0 + i % an, 0, foto.ancho - 1)]).ToArray() };
            }
            foreach (var (sitio, de) in d.piernas is { } botas ? new[] { (SitioGuantes, deLaFoto), (botas, DeLasPiernas) } : new[] { (SitioGuantes, deLaFoto) })
            {
                var (color, normal, brilla) = (Trozo("color", de), Trozo("normal", de), Trozo("specular", de));
                Parallel.For(0, sitio.height, y =>
                {
                    for (var x = 0; x < sitio.width; x++)
                    {
                        var n = (sitio.y + y) * AnchoFinal + sitio.x + x;
                        var g = Media(sitio, color, x, y, i => new Color(Gris(color.pixeles[i]), 0f, 0f)).r;
                        var r = Media(sitio, normal, x, y, i => new Color(normal.pixeles[i].r / 255f, normal.pixeles[i].g / 255f, 0f));
                        var c = Escala(Mathf.InverseLerp(0.05f, 0.6f, g), d.guante);
                        colores[n] = new Color(c.r, c.g, c.b, 0f);
                        relieve[n] = new Color(r.r, r.g, 0.2f + 0.6f * Media(sitio, brilla, x, y, i => new Color(brilla.pixeles[i].g / 255f, 0f, 0f)).r, 0f);
                    }
                });
            }
            for (var y = 0; y < SitioDorso.height; y++)
            for (var x = 0; x < SitioDorso.width; x++)
            {
                var (n, v) = ((SitioDorso.y + y) * AnchoFinal + SitioDorso.x + x, y / (float)SitioDorso.height);
                var filo = Mathf.Exp(-Mathf.Pow((v - 0.5f) / 0.05f, 2f)) * (0.55f + 0.45f * Mathf.PerlinNoise(x * 0.11f, 3f));
                var c = Color.Lerp(d.laminas, d.filo, filo);
                colores[n] = new Color(c.r, c.g, c.b, v > 0.8f ? 0.6f : 0f);
                relieve[n] = new Color(0.5f, 0.5f, 0.72f, 1f);
            }
            if (d.tira != null)
            {
                Parallel.For(0, SitioTiras.height, y =>
                {
                    for (var x = 0; x < SitioTiras.width; x++)
                    {
                        var v = (y + 0.5f) / SitioTiras.height * Tiras;
                        Poner((SitioTiras.y + y) * AnchoFinal + SitioTiras.x + x, d.tira(Mathf.Min((int)v, Tiras - 1), (x + 0.5f) / SitioTiras.width, v % 1f), false, 0.5f, 0.5f);
                    }
                });
            }
            Parallel.For(1, AltoFinal - 1, y =>
            {
                for (var x = 1; x < AnchoFinal - 1; x++)
                {
                    var n = y * AnchoFinal + x;
                    var (dx, dy) = (hondo[n + 1] - hondo[n - 1], hondo[n + AnchoFinal] - hondo[n - AnchoFinal]);
                    if (dx == 0f && dy == 0f)
                        continue;
                    relieve[n].r = Mathf.Clamp01(relieve[n].r + dx * 0.35f);
                    relieve[n].g = Mathf.Clamp01(relieve[n].g + dy * 0.35f);
                }
            });
            return (ImagenLegendaria(d.clave + "_colores", colores, true), ImagenLegendaria(d.clave + "_relieve", relieve, false));
        }
    }
}
