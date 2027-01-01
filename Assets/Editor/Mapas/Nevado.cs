using System;
using System.Collections.Generic;
using System.Linq;
using LightWars.Mapas;
using LightWars.Partida;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Mapa "Valle nevado", el más abierto: un lago helado entre dos lomas desde las que se domina todo, una cabaña a cada lado y muy
    /// poco con que cubrirse. Está pensado para el francotirador. Es igual girado media vuelta, para que nadie salga ganando por el
    /// sitio donde empieza.
    /// </summary>
    public static class Nevado
    {
        const float Mitad = 50f;
        // Donde la ladera del valle empieza a subir.
        const float Ladera = 47f;
        const float Hielo = -0.5f;
        const float LadoDelSuelo = 148f;
        // Agachado se cabe por aquí; de pie, no.
        const float RadioDeTronco = 0.15f;

        static readonly Vector3 Sol = new Vector3(0.586f, 0.559f, 0.586f).normalized;
        static readonly Color Madera = new(0.86f, 0.68f, 0.52f), Corteza = new(0.8f, 0.62f, 0.48f), Piedra = new(0.9f, 0.94f, 1f);
        static readonly Color Lumbre = new(2.4f, 1.15f, 0.42f);

        // Dónde empieza cada uno. Los que van seguidos salen en lados contrarios y ninguno ve a otro; solo el noveno y el décimo, a más de
        // sesenta metros. Los de la cuarta pareja salen dentro de las cabañas, mirando a la puerta.
        static readonly (float x, float z, float gira)[] Inicios = { (39.2f, 40.1f, 224f), (-42.4f, 35f, 130f), (5.2f, 46.9f, 186f), (36f, 0f, 325f), (-42.4f, 21.4f, 117f) };

        // Lomas: dónde, cuánto mide lo llano de arriba, dónde acaba la cuesta y lo que sube.
        static readonly (float x, float z, float cima, float falda, float alto)[] Lomas = { (-27f, 29f, 5.2f, 20f, 5.4f), (33f, 27f, 3.2f, 12.5f, 2.3f) };
        // Lomos de nieve para cubrirse agachado: dónde, hacia dónde van, lo que miden a cada lado del centro, su anchura y su altura.
        static readonly (float x, float z, float gira, float largo, float ancho, float alto)[] Lomos =
        {
            (-9f, 16f, 15f, 3.4f, 2.4f, 1.2f), (10f, 25f, -25f, 3.4f, 2.3f, 1.15f), (-41f, 13f, 75f, 3.4f, 2.4f, 1.2f), (20f, 41f, 10f, 3.8f, 2.4f, 1.25f), (-12f, 42f, -12f, 3.8f, 2.4f, 1.25f),
            (18f, 8f, 62f, 3f, 2.3f, 1.1f)
        };
        static readonly Vector2 Cabana = new(35f, 3f);

        static readonly List<(Vector3 pie, float alto, float radio)> pinos = new();
        static Dictionary<(int, int), List<(Vector3 pie, float alto, float radio)>> sombras;
        static readonly List<Vector3> llamas = new();

        static readonly Rect Rama = new(0f, 0.5f, 0.25f, 0.5f), RamaLimpia = new(0.25f, 0.5f, 0.25f, 0.5f), RamaBlanca = new(0f, 0f, 0.25f, 0.5f), Mata = new(0.25f, 0f, 0.25f, 0.5f);
        static readonly Rect Entero = new(0.5f, 0f, 0.25f, 1f), EnteroLimpio = new(0.75f, 0f, 0.25f, 1f);

        [MenuItem("LightWars/Mapas/Construir el valle nevado")]
        public static void Construir() => Hacer(1f);

        /// <summary>Con la luz a medio calcular, para ver la forma.</summary>
        public static void Probar()
        {
            Hacer(0.35f);
            Fotos();
        }

        public static void ConstruirYFotos()
        {
            Hacer(1f);
            Fotos();
        }

        static void Hacer(float calidad)
        {
            var obra = new Obra(23)
            {
                sol = Sol, colorSol = new Color(1.72f, 1.5f, 1.2f), cieloAlto = new Color(0.36f, 0.47f, 0.66f), cieloBajo = new Color(0.44f, 0.5f, 0.6f),
                suelo = new Color(0.66f, 0.7f, 0.76f), copas = PasaElSol, limite = 200f, lejos = 110f, tinteEncima = false, porArriba = 1.35f, conCuestas = true, imagenDeHojas = "pinos.png",
                encima = material => material switch { "nieve" => ("nieve_pisada", 1.3f), "hielo" => ("nieve", 1.9f), "corteza" => ("nieve", 0.4f), "tablas" => ("nieve", 0.33f), _ => ("nieve", 0.52f) },
                acabado = material => material switch { "hielo" => (0.7f, 2f, 0f), "nieve" => (0.85f, 0.3f, 0f), "roca" => (1.2f, 0.4f, 0f), _ => (1.1f, 0.2f, 0f) },
                destello = material => material == "nieve" ? 1f : 0f,
                // Aquí no hay musgo: las mismas piedras y cortezas de la selva, sin su verde.
                gris = material => material switch { "roca" => 0.88f, "corteza" => 0.8f, "hielo" => 0.5f, "tablas" => 0.35f, _ => 0f },
                // Copos sueltos que trae el viento.
                aire = new AireDelMapa { cuantas = 620, color = new Color(1f, 1f, 1f, 0.75f), caja = new Vector3(17f, 9f, 17f), viento = new Vector3(0.9f, -1.15f, 0.45f), forma = new Vector4(0.017f, 0.017f, 0.6f, 0f), bajoTecho = 0f, opaco = true }
            };
            pinos.Clear();
            sombras = null;
            Suelo(obra);
            Barca(obra);
            Obra.DosVeces(g =>
            {
                Loma(obra, g);
                Campo(obra, g);
                CabanaDeTroncos(obra, g);
            });
            Bosque(obra);
            Bordes(obra);
            obra.Cupula(TexturasMapa.CieloDelValle);
            obra.Extra(Templo.Laminas("fuego", llamas, 1f), "LightWars/MapaFuego", m => m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + "fuego.png")));
            llamas.Clear();
            obra.Revisar(PorDondeSeAnda);
            obra.Terminar("nevado", Plantilla, calidad);
        }

        // A las cabañas se entra andando por las dos puertas, y de cada inicio se sale.
        static void PorDondeSeAnda()
        {
            var rejilla = new RejillaMapa(Mitad);
            foreach (var g in new[] { Quaternion.identity, Quaternion.Euler(0f, 180f, 0f) })
            {
                var dentro = g * new Vector3(Cabana.x, 0.3f, Cabana.y);
                void Llega(string que, Vector3 desde)
                {
                    var camino = rejilla.Camino(EnElSuelo(desde), dentro);
                    var ultimo = camino.Count > 0 ? camino[^1] : desde;
                    if ((ultimo - dentro).magnitude > 1.6f)
                        throw new InvalidOperationException($"No se llega andando a la cabaña desde {que}: se queda en {ultimo}");
                    Debug.Log($"MAPA a la cabaña desde {que}: {camino.Count} tramos, " + string.Join(" ", camino.Select(p => p.ToString("0.0"))));
                }
                Llega("el lago", g * new Vector3(Cabana.x - 9f, 0f, Cabana.y));
                Llega("detrás", g * new Vector3(Cabana.x + 6f, 0f, Cabana.y));
                foreach (var s in Inicios)
                    Llega("un inicio", g * new Vector3(s.x, 0f, s.z));
            }
        }

        static Mapa Plantilla()
        {
            var mapa = new GameObject("plantilla").AddComponent<Mapa>();
            mapa.Configurar(Inicios.SelectMany(s => new[] { 0f, 180f }.Select(vuelta =>
                {
                    var inicio = new GameObject("Inicio").transform;
                    inicio.SetParent(mapa.transform, false);
                    inicio.SetPositionAndRotation(DondePisa(Quaternion.Euler(0f, vuelta, 0f) * new Vector3(s.x, 0f, s.z)), Quaternion.Euler(0f, s.gira + vuelta, 0f));
                    return inicio;
                })).ToArray(), Sol, new Color(1.45f, 1.28f, 1.05f), new Color(0.5f, 0.6f, 0.78f), new Color(0.52f, 0.55f, 0.6f),
                new Color(0.7f, 0.78f, 0.88f), new Color(0.98f, 0.93f, 0.84f), 0.0031f, Mitad);
            return mapa;
        }

        // En la nieve o, dentro de una cabaña, en sus tablas.
        static Vector3 DondePisa(Vector3 p)
        {
            var q = p.x * Cabana.x < 0f ? -p : p;
            return Mathf.Abs(q.x - Cabana.x) < 2.7f && Mathf.Abs(q.z - Cabana.y) < 3.6f ? new Vector3(p.x, 0.3f, p.z) : EnElSuelo(p);
        }

        // --- Suelo ------------------------------------------------------------------

        static float Paso(float desde, float hasta, float x)
        {
            var t = Mathf.Clamp01((x - desde) / (hasta - desde));
            return t * t * (3f - 2f * t);
        }

        // Igual en los dos lados.
        static float Ondas(float x, float z, float grano)
        {
            float Una(float a, float b) => Ruido(new Vector3(a * grano + 31f, 7f, b * grano + 17f));
            return (Una(x, z) + Una(-x, -z)) / 2f - 0.5f;
        }

        static float Orilla(float x, float z)
        {
            // Un óvalo torcido y con entrantes.
            var (a, b) = (x * 0.92f + z * 0.39f, z * 0.92f - x * 0.39f);
            return Mathf.Sqrt(a * a / (15.5f * 15.5f) + b * b / (11f * 11f)) + Ondas(x, z, 0.22f) * 0.5f;
        }

        /// <summary>Lo que rodea el valle, en metros desde el centro: redondeado en las esquinas.</summary>
        static float Lejos(float x, float z) => Mathf.Sqrt(Mathf.Sqrt(x * x * x * x + z * z * z * z));

        static float Altura(float x, float z)
        {
            var h = Ondas(x, z, 0.07f) * 1.5f + Ondas(x, z, 0.19f) * 0.42f;
            for (var signo = -1f; signo <= 1f; signo += 2f)
            {
                foreach (var l in Lomas)
                {
                    var (dx, dz) = (x - l.x * signo, z - l.z * signo);
                    var d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d < l.falda)
                        h = Mathf.Lerp(h, l.alto + h * 0.3f, 1f - Paso(l.cima, l.falda, d));
                }
                foreach (var l in Lomos)
                {
                    var (dx, dz) = (x - l.x * signo, z - l.z * signo);
                    if (dx * dx + dz * dz > 49f)
                        continue;
                    var (c, s) = (Mathf.Cos(l.gira * Mathf.Deg2Rad), Mathf.Sin(l.gira * Mathf.Deg2Rad));
                    var (u, v) = (Mathf.Max(0f, Mathf.Abs(dx * c - dz * s) - l.largo), dx * s + dz * c);
                    h += l.alto * (1f - Paso(0.3f, l.ancho, Mathf.Sqrt(u * u + v * v)));
                }
                var (cx, cz) = (x - Cabana.x * signo, z - Cabana.y * signo);
                h = Mathf.Lerp(0.12f, h, Paso(5.6f, 9f, Mathf.Sqrt(cx * cx + cz * cz)));
            }
            h = Mathf.Lerp(Hielo - 0.3f, h, Paso(0.86f, 1.22f, Orilla(x, z)));
            // En las esquinas deja de subir: si no, saldrían cuatro picos.
            var fuera = Mathf.Clamp(Lejos(x, z) - Ladera, 0f, 26f);
            return h + fuera * fuera * 0.021f + (fuera > 0f ? Ondas(x, z, 0.11f) * Mathf.Min(fuera * 0.35f, 3f) : 0f);
        }

        static Vector3 EnElSuelo(Vector3 p) => new(p.x, Altura(p.x, p.z), p.z);

        static void Suelo(Obra obra)
        {
            float Pisada(Vector3 p)
            {
                // Por donde se anda, en las cuestas y a la orilla del lago asoma la tierra.
                var cuesta = Mathf.Abs(Altura(p.x + 0.4f, p.z) - Altura(p.x - 0.4f, p.z)) + Mathf.Abs(Altura(p.x, p.z + 0.4f) - Altura(p.x, p.z - 0.4f));
                var camino = float.MaxValue;
                for (var signo = -1f; signo <= 1f; signo += 2f)
                {
                    var (x, z) = (p.x * signo, p.z * signo);
                    // De la cabaña al lago y de la cabaña a la loma grande del otro lado.
                    camino = Mathf.Min(camino, Mathf.Max(Mathf.Abs(z - 3f - Mathf.Sin(x * 0.2f) * 1.6f) - 0.9f, Mathf.Max(14f - x, x - 31f)));
                    camino = Mathf.Min(camino, Mathf.Max(Mathf.Abs(x - 32f + Mathf.Sin(z * 0.17f) * 2.4f) - 0.8f, Mathf.Max(-24f - z, z + 1f)));
                }
                var orilla = 1f - Mathf.Clamp01(Mathf.Abs(Orilla(p.x, p.z) - 1.04f) / 0.12f);
                var roto = (Ruido(p * 0.55f + Vector3.one * 5f) - 0.5f) * 1.1f + (Ruido(p * 1.7f) - 0.5f) * 0.5f + (Ruido(p * 5f) - 0.5f) * 0.25f;
                return Mathf.Clamp01(0.06f + Mathf.Clamp01(0.5f - camino * 0.55f) * 0.55f + orilla * 0.3f + Mathf.Clamp01(cuesta - 0.42f) * 0.6f + roto * 0.42f);
            }
            obra.Terreno("nieve", LadoDelSuelo, 12, 1.24f, Altura, Pisada, Color.white);

            // El hielo asoma donde el suelo se hunde.
            float Escarcha(Vector3 p) => Mathf.Clamp01(Mathf.Clamp01((Orilla(p.x, p.z) - 0.78f) * 3.2f) + (Ruido(p * 0.4f + Vector3.one * 2f) - 0.58f) * 2.4f + (Ruido(p * 2.3f) - 0.5f) * 0.22f);
            obra.Lamina("hielo", Vector3.up * Hielo, Vector3.right * 38f, Vector3.forward * 30f, new Color(0.78f, 0.86f, 0.9f), nu: 6, nv: 5, capa: Escarcha);
            obra.Choque(new Vector3(0f, Hielo - 0.5f, 0f), new Vector3(34f, 1f, 26f), Quaternion.identity);
        }

        // --- Lo que hay en el campo ---------------------------------------------------

        static Obra.Molde[] rocas;

        static void Roca(Obra obra, float x, float z, float tamano, float gira, float hunde = 0.24f)
        {
            rocas ??= Enumerable.Range(1, 3).Select(Templo.Roca).ToArray();
            var cual = Mathf.Abs(Mathf.RoundToInt(gira)) % 3;
            obra.Poner(rocas[cual], "roca", EnElSuelo(new Vector3(x, 0f, z)) + Vector3.up * (tamano * hunde), Quaternion.Euler(0f, gira, 0f), tamano, -0.35f, true, tono: Piedra);
        }

        static void Loma(Obra obra, Quaternion g)
        {
            // Arriba, dos piedras y un tronco: lo justo para tumbarse detrás a apuntar.
            Vector3 P(float x, float z) => g * new Vector3(-27f + x, 0f, 29f + z);
            var giro = g.eulerAngles.y;
            foreach (var (x, z, t, gira) in new[] { (3.9f, -2.2f, 1.35f, 40f), (1.4f, -4.4f, 1.2f, 95f) })
                Roca(obra, P(x, z).x, P(x, z).z, t, gira + giro);
            Tumbado(obra, P(-2.6f, -4.1f), g * Quaternion.Euler(0f, 78f, 0f), 3.6f, 0.32f);
        }

        /// <summary>Tronco caído, medio hundido en la nieve.</summary>
        static void Tumbado(Obra obra, Vector3 lugar, Quaternion g, float largo, float radio)
        {
            var eje = g * Vector3.forward;
            var (a, b) = (EnElSuelo(lugar - eje * (largo / 2f)), EnElSuelo(lugar + eje * (largo / 2f)));
            var alto = Vector3.up * (radio * 0.72f);
            (a, b) = (a + alto, b + alto);
            obra.Madero("corteza", a, b, radio, radio * 0.84f, 9, Corteza, -0.3f, "tablas");
            obra.ChoqueRedondo((a + b) / 2f, radio, Vector3.Distance(a, b), Quaternion.FromToRotation(Vector3.up, (b - a).normalized));
            // Muñones de las ramas.
            foreach (var (t, vuelta) in new[] { (0.3f, 50f), (0.55f, -35f), (0.8f, 80f) })
            {
                var sale = Quaternion.AngleAxis(vuelta, eje) * Vector3.up;
                var p = Vector3.Lerp(a, b, t);
                obra.Madero("corteza", p, p + (sale + eje * 0.4f).normalized * (radio + 0.32f), 0.07f, 0.04f, 5, Corteza, -0.5f, "tablas");
            }
        }

        static void Campo(Obra obra, Quaternion g)
        {
            var giro = g.eulerAngles.y;
            foreach (var (x, z, t, gira) in new[]
            {
                (3.5f, 32f, 2.5f, 20f), (43f, 14f, 2.3f, 133f), (-43f, 32f, 2.5f, 61f), (25f, 31f, 1.6f, 200f), (-7f, 37f, 1.7f, 310f), (36f, 41f, 2.6f, 84f), (-27f, 45f, 2.2f, 15f),
                (12.4f, 16.6f, 1.6f, 250f), (-20f, 12.6f, 1.9f, 171f)
            })
            {
                var p = g * new Vector3(x, 0f, z);
                Roca(obra, p.x, p.z, t, gira + giro);
                // Otra más pequeña al lado, que le quita el aire de puesta a mano.
                var q = p + Quaternion.Euler(0f, gira * 3f + giro, 0f) * Vector3.forward * (t * 0.95f);
                Roca(obra, q.x, q.z, t * 0.42f, gira * 2f + 40f + giro);
            }
            foreach (var (x, z, gira, largo) in new[] { (-1f, 22.5f, 72f, 5.2f), (39f, 33f, -35f, 4.6f), (-36f, 20f, 20f, 4.4f) })
                Tumbado(obra, g * new Vector3(x, 0f, z), g * Quaternion.Euler(0f, gira, 0f), largo, 0.4f);
            foreach (var (x, z, alto) in new[]
                { (-33f, 46f, 10.5f), (-17f, 38f, 9f), (-47.5f, 15.5f, 11f), (-3.5f, 47f, 10f), (10f, 37f, 8.6f), (28f, 38.5f, 9.6f), (42f, 24f, 9.2f), (17f, 47f, 11f), (24f, 18f, 7.8f), (46.5f, 1.5f, 10.4f), (-44f, 3f, 9.4f) })
                Pino(obra, g * new Vector3(x, 0f, z), alto, 10, 0.24f);
        }

        // Una barca que se quedó atrapada en el hielo, en medio del lago.
        static void Barca(Obra obra)
        {
            float Forma(Vector3 p)
            {
                var q = new Vector3(p.x, p.y, Mathf.Abs(p.z));
                var casco = Bola(p - new Vector3(0f, 0.72f, 0f), new Vector3(0.82f, 0.72f, 2.35f));
                var dentro = Bola(p - new Vector3(0f, 0.78f, 0f), new Vector3(0.74f, 0.64f, 2.22f));
                var d = Mathf.Max(Quitar(casco, dentro, 0.02f), p.y - 0.74f);
                d = Unir(d, Mathf.Max(Mathf.Abs(casco + 0.03f) - 0.05f, Mathf.Abs(p.y - 0.72f) - 0.035f), 0.01f);
                foreach (var z in new[] { 0.12f, 1.1f })
                    d = Mathf.Min(d, Mathf.Max(Caja(q - new Vector3(0f, 0.5f, z), new Vector3(0.8f, 0.03f, 0.13f), 0.01f), casco));
                return d + (Ruido(new Vector3(p.x * 3f, p.y * 14f, p.z * 2f)) - 0.5f) * 0.018f;
            }
            var barca = Obra.Esculpir(Forma, new Vector3(-0.95f, -0.05f, -2.45f), new Vector3(0.95f, 0.85f, 2.45f), 0.035f, 2200);
            obra.Poner(barca, "tablas", new Vector3(0f, Hielo - 0.1f, 0f), Quaternion.Euler(0f, 32f, 7f), 1.25f, -0.5f, true, tono: new Color(0.9f, 0.62f, 0.45f), conHuecos: 700);
        }

        // --- Cabaña -------------------------------------------------------------------

        static void CabanaDeTroncos(Obra obra, Quaternion lado)
        {
            const float ancho = 7.4f, fondo = 5.6f, alto = 2.66f, vuelo = 0.65f, cumbrera = 1.9f;
            var g = lado * Quaternion.Euler(0f, 90f, 0f);
            var pie = lado * new Vector3(Cabana.x, 0.12f, Cabana.y);
            Vector3 C(float x, float y, float z) => pie + g * new Vector3(x, y, z);

            obra.Bloque("tablas", C(0f, 0.05f, 0f), new Vector3(ancho + 0.2f, 0.26f, fondo + 0.2f), g, 0.02f, -2.5f, Madera * 0.9f, corrida: false);
            // Porche hacia el lago, con dos postes que aguantan el alero.
            obra.Bloque("tablas", C(0f, 0.02f, -fondo / 2f - 0.75f), new Vector3(ancho + 0.2f, 0.2f, 1.5f), g, 0.02f, -0.9f, Madera, corrida: false);

            Pared(obra, C(-ancho / 2f, 0f, -fondo / 2f), C(ancho / 2f, 0f, -fondo / 2f), alto, (1.1f, 2.7f, 0f, 2.2f), (4.3f, 5.7f, 1.05f, 1.95f));
            Pared(obra, C(ancho / 2f, 0f, fondo / 2f), C(-ancho / 2f, 0f, fondo / 2f), alto, (1.5f, 2.9f, 1.05f, 1.95f), (4.7f, 6.3f, 0f, 2.2f));
            Pared(obra, C(ancho / 2f, 0f, -fondo / 2f), C(ancho / 2f, 0f, fondo / 2f), alto, (2.1f, 3.5f, 1.05f, 1.95f));
            Pared(obra, C(-ancho / 2f, 0f, fondo / 2f), C(-ancho / 2f, 0f, -fondo / 2f), alto, (2.1f, 3.5f, 1.05f, 1.95f));

            // Tejado a dos aguas con un palmo largo de nieve.
            var cae = Mathf.Atan2(cumbrera, fondo / 2f) * Mathf.Rad2Deg;
            foreach (var s in new[] { -1f, 1f })
            {
                var baja = fondo / 2f + (s < 0f ? 0.05f : vuelo);
                var largo = baja / Mathf.Cos(cae * Mathf.Deg2Rad);
                var falda = g * Quaternion.Euler(s * cae, 0f, 0f);
                var medio = C(0f, alto + cumbrera - baja / 2f * Mathf.Tan(cae * Mathf.Deg2Rad), s * baja / 2f);
                obra.Bloque("tablas", medio + falda * Vector3.up * 0.05f, new Vector3(ancho + vuelo * 2f, 0.12f, largo), falda, 0.02f, -3f, Madera * 0.8f, conBase: true, corrida: false);
                obra.Bloque("nieve", medio + falda * Vector3.up * 0.25f, new Vector3(ancho + vuelo * 2f + 0.16f, 0.34f, largo + 0.14f), falda, 0.13f, -3f, conBase: true, corrida: false, choca: false);
                for (var k = 0; k < 5; k++)
                    obra.Madero("corteza", C((k - 2f) * 1.75f, alto + cumbrera - 0.1f, s * 0.05f), C((k - 2f) * 1.75f, alto + cumbrera - 0.1f - baja * Mathf.Tan(cae * Mathf.Deg2Rad), s * baja), 0.07f, 0.07f, 6, Corteza, -3f, "tablas");
            }
            // El porche lleva su tejadillo, más tendido: si siguiera la caída del tejado no se cabría de pie debajo.
            {
                const float desde = fondo / 2f - 0.1f, hasta = fondo / 2f + 1.6f, tendido = 0.24f;
                var alero = alto + 0.07f;
                var falda = g * Quaternion.Euler(-Mathf.Atan(tendido) * Mathf.Rad2Deg, 0f, 0f);
                var largo = (hasta - desde) * Mathf.Sqrt(1f + tendido * tendido);
                var medio = C(0f, alero - (hasta - desde) / 2f * tendido, -(desde + hasta) / 2f);
                obra.Bloque("tablas", medio + falda * Vector3.up * 0.05f, new Vector3(ancho + vuelo * 2f, 0.12f, largo), falda, 0.02f, -3f, Madera * 0.8f, conBase: true, corrida: false);
                obra.Bloque("nieve", medio + falda * Vector3.up * 0.24f, new Vector3(ancho + vuelo * 2f + 0.16f, 0.32f, largo + 0.14f), falda, 0.13f, -3f, conBase: true, corrida: false, choca: false);
                for (var k = 0; k < 5; k++)
                    obra.Madero("corteza", C((k - 2f) * 1.75f, alero - 0.07f, -desde), C((k - 2f) * 1.75f, alero - 0.07f - (hasta - desde) * tendido, -hasta), 0.06f, 0.06f, 6, Corteza, -2f, "tablas");
            }
            foreach (var s in new[] { -1f, 1f })
            {
                var x = s * ancho / 2f;
                foreach (var mira in new[] { -1f, 1f })
                    obra.Triangulo("tablas", C(x + mira * 0.06f, alto - 0.1f, -fondo / 2f), C(x + mira * 0.06f, alto - 0.1f, fondo / 2f), C(x + mira * 0.06f, alto + cumbrera - 0.05f, 0f), g * Vector3.right * mira, Madera * 0.85f, -2.5f);
                obra.Madero("corteza", C(s * (ancho / 2f - 0.1f), 0f, -fondo / 2f - 1.35f), C(s * (ancho / 2f - 0.1f), 2.35f, -fondo / 2f - 1.35f), 0.1f, 0.1f, 7, Corteza, -0.8f);
                obra.Choque(C(s * (ancho / 2f - 0.1f), 1.2f, -fondo / 2f - 1.35f), new Vector3(0.18f, 2.4f, 0.18f), g);
            }

            // Chimenea de piedra por fuera y lumbre dentro.
            obra.Bloque("roca", C(ancho / 2f + 0.5f, 2.5f, -1.3f), new Vector3(0.75f, 5.4f, 1f), g, 0.08f, -0.4f, Piedra, corrida: false);
            foreach (var s in new[] { -1f, 1f })
                obra.Bloque("roca", C(ancho / 2f - 0.42f, 0.7f, -1.3f + s * 0.68f), new Vector3(0.62f, 1.05f, 0.32f), g, 0.05f, -2.5f, Piedra * 0.85f);
            obra.Bloque("roca", C(ancho / 2f - 0.44f, 1.34f, -1.3f), new Vector3(0.72f, 0.26f, 1.8f), g, 0.05f, -2.5f, Piedra * 0.9f, conBase: true);
            obra.Bloque("roca", C(ancho / 2f - 0.36f, 2.1f, -1.3f), new Vector3(0.5f, 1.3f, 1.15f), g, 0.05f, -2.5f, Piedra * 0.8f);
            obra.Bloque("roca", C(ancho / 2f - 0.14f, 0.7f, -1.3f), new Vector3(0.1f, 1.05f, 1.1f), g, 0.02f, -2.5f, Piedra * 0.3f, choca: false);
            obra.Bloque("roca", C(ancho / 2f - 0.6f, 0.2f, -1.3f), new Vector3(0.95f, 0.12f, 1.8f), g, 0.03f, -2.5f, Piedra * 0.7f);
            foreach (var (z, y, gira) in new[] { (-0.16f, 0.33f, 6f), (0.16f, 0.33f, -8f), (0.01f, 0.46f, 20f) })
            {
                var (c, eje) = (C(ancho / 2f - 0.42f, y, -1.3f + z), g * Quaternion.Euler(0f, gira, 0f) * Vector3.forward * 0.36f);
                obra.Madero("corteza", c - eje, c + eje, 0.07f, 0.065f, 6, Corteza * 0.5f, -3f, "tablas");
            }
            llamas.Add(C(ancho / 2f - 0.45f, 0.36f, -1.3f));
            obra.Antorcha(C(ancho / 2f - 0.8f, 0.75f, -1.3f), Lumbre, 7f);
            obra.Antorcha(C(-0.6f, 2.2f, 0f), new Color(1.5f, 0.95f, 0.5f), 7f);
            Puerto.Caja(obra, C(-3.02f, 0.18f, 0f), 0.95f, g * Quaternion.Euler(0f, 3f, 0f), Madera);
            obra.Bloque("tablas", C(0.4f, 0.98f, 0.9f), new Vector3(1.7f, 0.08f, 0.85f), g, 0.01f, -3f, Madera, conBase: true);
            foreach (var (x, z) in new[] { (-0.35f, 0.6f), (1.15f, 0.6f), (-0.35f, 1.2f), (1.15f, 1.2f) })
                obra.Bloque("tablas", C(x, 0.56f, z), new Vector3(0.09f, 0.78f, 0.09f), g, 0f, -3f, Madera, choca: false);

            // Leña apilada junto a la pared, y un trineo con carga.
            for (var fila = 0; fila < 3; fila++)
            for (var k = 0; k < 6 - fila; k++)
            {
                var c = C(-ancho / 2f - 1.15f, 0.17f + fila * 0.27f, -1.1f + (k + fila * 0.5f) * 0.32f);
                obra.Madero("corteza", c - g * Vector3.right * 0.6f, c + g * Vector3.right * 0.6f, 0.155f, 0.15f, 7, Corteza, -0.5f, "tablas");
            }
            obra.Choque(C(-ancho / 2f - 1.15f, 0.42f, -0.3f), new Vector3(1.2f, 0.9f, 1.95f), g);
            Trineo(obra, lado * new Vector3(Cabana.x - 8.6f, 0f, Cabana.y - 6.4f), lado * Quaternion.Euler(0f, 24f, 0f));
        }

        /// <summary>Pared de troncos tumbados, uno encima de otro.</summary>
        static void Pared(Obra obra, Vector3 a, Vector3 b, float alto, params (float desde, float hasta, float abajo, float arriba)[] huecos)
        {
            var (largo, eje) = (Vector3.Distance(a, b), (b - a).normalized);
            var giro = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up));
            const float junta = RadioDeTronco * 1.78f;
            for (var y = RadioDeTronco; y < alto + 0.02f; y += junta)
            {
                var libres = huecos.Where(h => y > h.abajo && y < h.arriba).OrderBy(h => h.desde).ToArray();
                // Las puntas asoman en las esquinas.
                var x = -0.28f;
                foreach (var h in libres.Append((desde: largo + 0.28f, hasta: 0f, abajo: 0f, arriba: 0f)))
                {
                    if (h.Item1 - x > 0.1f)
                        obra.Madero("corteza", a + eje * x + Vector3.up * y, a + eje * h.Item1 + Vector3.up * y, RadioDeTronco, RadioDeTronco, 7, Corteza, -3f, "tablas");
                    x = h.Item2;
                }
            }
            var cortes = huecos.SelectMany(h => new[] { h.desde, h.hasta }).Append(0f).Append(largo).OrderBy(c => c).ToList();
            for (var i = 0; i + 1 < cortes.Count; i++)
            {
                var medio = (cortes[i] + cortes[i + 1]) / 2f;
                var hueco = huecos.FirstOrDefault(h => medio > h.desde && medio < h.hasta);
                foreach (var (abajo, arriba) in hueco.arriba > 0f ? new[] { (0f, hueco.abajo), (hueco.arriba, alto) } : new[] { (0f, alto) })
                    if (arriba - abajo > 0.05f)
                        obra.Choque(a + eje * medio + Vector3.up * ((abajo + arriba) / 2f), new Vector3(cortes[i + 1] - cortes[i], arriba - abajo, RadioDeTronco * 2f), giro);
            }
            foreach (var h in huecos)
            {
                foreach (var x in new[] { h.desde, h.hasta })
                    obra.Bloque("tablas", a + eje * x + Vector3.up * ((h.abajo + h.arriba) / 2f), new Vector3(0.1f, h.arriba - h.abajo + 0.1f, 0.4f), giro, 0.01f, -2f, Madera, choca: false, conBase: true);
                foreach (var y in h.abajo > 0f ? new[] { h.abajo, h.arriba } : new[] { h.arriba })
                    obra.Bloque("tablas", a + eje * ((h.desde + h.hasta) / 2f) + Vector3.up * y, new Vector3(h.hasta - h.desde + 0.2f, 0.1f, 0.42f), giro, 0.01f, -0.9f, Madera, choca: false, conBase: true);
            }
        }

        static void Trineo(Obra obra, Vector3 lugar, Quaternion g)
        {
            var pie = EnElSuelo(lugar);
            Vector3 T(float x, float y, float z) => pie + g * new Vector3(x, y, z);
            foreach (var x in new[] { -0.55f, 0.55f })
            {
                obra.Madero("tablas", T(x, 0.12f, -1.3f), T(x, 0.12f, 1.15f), 0.05f, 0.05f, 6, Madera, -0.5f);
                obra.Madero("tablas", T(x, 0.12f, 1.15f), T(x, 0.55f, 1.6f), 0.05f, 0.04f, 6, Madera, -0.5f);
                obra.Choque(T(x, 0.3f, 1.37f), new Vector3(0.1f, 0.6f, 0.54f), g);
                foreach (var z in new[] { -1f, 0f, 0.95f })
                    obra.Madero("tablas", T(x, 0.12f, z), T(x, 0.46f, z), 0.04f, 0.04f, 5, Madera, -0.5f);
            }
            obra.Bloque("tablas", T(0f, 0.5f, -0.1f), new Vector3(1.3f, 0.08f, 2.4f), g, 0.01f, -0.8f, Madera, conBase: true);
            obra.Choque(T(0f, 0.25f, -0.1f), new Vector3(1.2f, 0.5f, 2.4f), g);
            Puerto.Caja(obra, T(0.08f, 0.54f, -0.62f), 0.95f, g * Quaternion.Euler(0f, 5f, 0f), Madera);
            Puerto.Caja(obra, T(-0.1f, 0.54f, 0.42f), 0.72f, g * Quaternion.Euler(0f, -9f, 0f), Madera);
        }

        // --- Bosque -------------------------------------------------------------------

        /// <param name="pisos">Coronas de ramas: menos cuanto más lejos quede.</param>
        /// <param name="desnudo">Parte del tronco sin ramas: dentro del campo, para pasar por debajo sin comerse las hojas.</param>
        static void Pino(Obra obra, Vector3 lugar, float alto, int pisos, float desnudo)
        {
            var pie = EnElSuelo(lugar) - Vector3.up * 0.1f;
            var radio = alto * 0.225f;
            var grueso = alto * 0.021f;
            pinos.Add((pie, alto, radio));
            var tuerce = new Vector3(obra.Azar(-0.2f, 0.2f), 0f, obra.Azar(-0.2f, 0.2f));
            obra.Madero("corteza", pie, pie + Vector3.up * (alto * 0.45f) + tuerce, grueso * 1.15f, grueso * 0.72f, 7, Corteza, -0.7f);
            obra.Madero("corteza", pie + Vector3.up * (alto * 0.45f) + tuerce, pie + Vector3.up * (alto * 0.95f), grueso * 0.72f, 0.02f, 5, Corteza, -0.7f);
            obra.ChoqueDeTronco(pie + Vector3.up * (alto * 0.3f), grueso * 1.05f, alto * 0.6f, 0.5f);
            // Por dentro, el árbol entero de frente en dos planos: da cuerpo entre las ramas.
            var vuelta = obra.Azar(0f, 180f);
            for (var k = 0; k < 2; k++)
                obra.Hoja(Entero, pie + Vector3.up * (alto * (desnudo - 0.04f)), Quaternion.Euler(0f, vuelta + k * 90f, 0f), radio * 1.7f, alto * (1.01f - desnudo), 1, 0f, Color.white * 0.82f);
            for (var i = 0; i < pisos; i++)
            {
                var t = (i + 0.4f) / pisos;
                var sale = pie + Vector3.up * (alto * Mathf.Lerp(desnudo, 0.93f, t)) + tuerce * (1f - t);
                var largo = radio * Mathf.Pow(1f - t, 0.8f) * 1.12f + 0.3f;
                var ramas = i < pisos / 2 ? 7 : i < pisos - 2 ? 6 : 4;
                for (var k = 0; k < ramas; k++)
                {
                    var g = Quaternion.Euler(0f, (k + i * 0.38f) * 360f / ramas + obra.Azar(-13f, 13f), 0f);
                    // Las de abajo cuelgan con el peso de la nieve; las de arriba apuntan al cielo.
                    var inclina = Mathf.Lerp(98f, 42f, t * t) + obra.Azar(-7f, 7f);
                    var tono = Color.white * (obra.Azar(0.86f, 1.12f) * Mathf.Lerp(0.8f, 1.12f, t));
                    obra.Hoja(obra.Azar(0f, 1f) < 0.62f ? Rama : obra.Azar(0f, 1f) < 0.55f ? RamaBlanca : RamaLimpia, sale, g * Quaternion.Euler(inclina, 0f, 0f), largo * 0.82f, largo * obra.Azar(0.9f, 1.1f), 2, 30f, tono);
                }
            }
        }

        static void Bosque(Obra obra)
        {
            // Delante, los que se ven de cerca; detrás, árboles enteros en dos planos cruzados hasta lo alto de la ladera.
            for (var i = 0; i < 46; i++)
            {
                var p = EnLaLadera(i / 46f + obra.Azar(-0.006f, 0.006f), obra.Azar(51f, 55f));
                Pino(obra, p, obra.Azar(8.5f, 12.5f), 8, 0.13f);
            }
            for (var i = 0; i < 230; i++)
            {
                var p = EnElSuelo(EnLaLadera(i * 0.618034f % 1f, Mathf.Lerp(55.5f, 71f, Mathf.Sqrt((i + 0.5f) / 230f)))) - Vector3.up * 0.2f;
                var alto = obra.Azar(8f, 14f);
                pinos.Add((p, alto, alto * 0.2f));
                var g = Quaternion.Euler(0f, obra.Azar(0f, 180f), 0f);
                var dibujo = obra.Azar(0f, 1f) < 0.6f ? Entero : EnteroLimpio;
                for (var k = 0; k < 2; k++)
                    obra.Hoja(dibujo, p, g * Quaternion.Euler(0f, k * 90f, 0f), alto * 0.42f, alto, 1, 0f, Color.white * obra.Azar(0.78f, 1.02f));
            }
            // Matas secas que asoman de la nieve.
            var puestas = 0;
            for (var i = 0; i < 2000 && puestas < 150; i++)
            {
                var (x, z) = (obra.Azar(-49f, 49f), obra.Azar(-49f, 49f));
                if (Orilla(x, z) < 1.12f || obra.Ocupado(x, z, 0.4f) || Ruido(new Vector3(x * 0.16f, 3f, z * 0.16f)) < 0.5f
                    || Mathf.Min((new Vector2(x, z) - Cabana).magnitude, (new Vector2(x, z) + Cabana).magnitude) < 6.5f)
                    continue;
                puestas++;
                var g = Quaternion.Euler(0f, obra.Azar(0f, 360f), 0f);
                var t = obra.Azar(0.45f, 0.95f);
                for (var k = 0; k < 2; k++)
                    obra.Hoja(Mata, EnElSuelo(new Vector3(x, 0f, z)) - Vector3.up * 0.05f, g * Quaternion.Euler(0f, k * 90f, 0f), t * 1.1f, t, 1, 0f, Color.white * obra.Azar(0.8f, 1.1f));
            }
        }

        // Una vuelta entera alrededor del valle, de 0 a 1.
        static Vector3 EnLaLadera(float vuelta, float lejos)
        {
            var g = vuelta * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g));
            return d * (lejos / Lejos(d.x, d.z));
        }

        // Sombra de los pinos sobre la nieve: más cerrada junto al tronco y con claros entre las ramas.
        static float PasaElSol(Vector3 p)
        {
            const float casilla = 6f;
            if (sombras == null)
            {
                var nuevas = new Dictionary<(int, int), List<(Vector3, float, float)>>();
                foreach (var pino in pinos)
                {
                    // Todo lo que puede tapar: de su pie a la punta de su sombra.
                    var punta = pino.pie - new Vector3(Sol.x, 0f, Sol.z) * ((pino.alto + 8f) / Sol.y);
                    for (var x = Mathf.FloorToInt((Mathf.Min(pino.pie.x, punta.x) - pino.radio) / casilla); x <= Mathf.FloorToInt((Mathf.Max(pino.pie.x, punta.x) + pino.radio) / casilla); x++)
                    for (var z = Mathf.FloorToInt((Mathf.Min(pino.pie.z, punta.z) - pino.radio) / casilla); z <= Mathf.FloorToInt((Mathf.Max(pino.pie.z, punta.z) + pino.radio) / casilla); z++)
                    {
                        if (!nuevas.TryGetValue((x, z), out var suyos))
                            nuevas[(x, z)] = suyos = new List<(Vector3, float, float)>();
                        suyos.Add(pino);
                    }
                }
                sombras = nuevas;
            }
            if (!sombras.TryGetValue((Mathf.FloorToInt(p.x / casilla), Mathf.FloorToInt(p.z / casilla)), out var cerca))
                return 1f;
            var pasa = 1f;
            foreach (var (pie, alto, radio) in cerca)
            {
                var denso = 0f;
                for (var k = 0; k < 9; k++)
                {
                    var t = 0.12f + 0.1f * k;
                    var y = pie.y + alto * t;
                    if (y < p.y + 0.3f)
                        continue;
                    var q = p + Sol * ((y - p.y) / Sol.y);
                    var ancho = radio * Mathf.Pow(1f - t, 0.8f) + 0.12f;
                    var d = new Vector2(q.x - pie.x, q.z - pie.z).magnitude / ancho;
                    if (d < 1f)
                        denso = Mathf.Max(denso, Mathf.Clamp01((1f - d) * 2.4f) * Mathf.Clamp01(0.35f + 1.3f * Ruido(q * 2.6f)));
                }
                pasa *= 1f - 0.93f * Mathf.Clamp01(denso);
            }
            return pasa;
        }

        static void Bordes(Obra obra)
        {
            // Por la ladera no se sale: un tope que las balas atraviesan, con las esquinas cortadas.
            for (var k = 0; k < 4; k++)
            {
                var g = Quaternion.Euler(0f, k * 90f, 0f);
                obra.Limite(g * new Vector3(0f, 6f, Mitad + 0.5f), new Vector3(104f, 24f, 1f), g);
                obra.Limite(g * new Vector3(43.5f, 6f, 43.5f), new Vector3(34f, 24f, 1f), g * Quaternion.Euler(0f, 45f, 0f));
            }
        }

        /// <summary>
        /// Busca dónde empezar: cuatro sitios que, con los cuatro de enfrente, no se vean entre ellos y queden lo más repartidos posible,
        /// y un quinto que como mucho vea a alguien de muy lejos.
        /// Lo que encuentra se copia a mano en Inicios, y luego PonerInicios lo pasa al mapa.
        /// </summary>
        public static void BuscarInicios()
        {
            var mapa = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Mapas/nevado.prefab"));
            Physics.SyncTransforms();
            // Las ramas llegan a unas diez veces el grueso del tronco: más cerca, taparían la cara al empezar.
            var arboles = mapa.GetComponentsInChildren<CapsuleCollider>().Select(c => (lugar: c.transform.TransformPoint(c.center), ramas: c.radius * 10.2f)).ToArray();
            var sitios = new List<Vector3>();
            for (var z = 1f; z < 48f; z += 1.7f)
            for (var x = -47.5f; x < 48f; x += 1.7f)
            {
                if (Lejos(x, z) > 47.5f || new Vector2(x, z).magnitude < 14f || !Physics.Raycast(new Vector3(x, 30f, z), Vector3.down, out var suelo, 40f, Capas.Mapa)
                    || suelo.normal.y < 0.85f || Mathf.Abs(suelo.point.y - Altura(x, z)) > 0.15f || Physics.CheckCapsule(suelo.point + Vector3.up * 0.75f, suelo.point + Vector3.up * 1.4f, 0.6f, Capas.Mapa)
                    || arboles.Any(p => new Vector2(p.lugar.x - x, p.lugar.z - z).magnitude < p.ramas + 1.6f))
                    continue;
                sitios.Add(suelo.point);
            }
            // También dentro de la cabaña.
            for (var z = -3f; z <= 3f; z += 0.5f)
            for (var x = -2f; x <= 2f; x += 0.5f)
            {
                var p = DondePisa(new Vector3(Cabana.x + x, 0f, Cabana.y + z));
                if (!Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.4f, 0.5f, Capas.Mapa))
                    sitios.Add(p);
            }
            var n = sitios.Count;
            // Los pares van seguidos: el de un lado y, girado media vuelta, el de enfrente.
            var todos = sitios.SelectMany(p => new[] { p, new Vector3(-p.x, p.y, -p.z) }).ToArray();
            // De la cabeza y del pecho, y también algo a cada lado: detrás de un tronco fino no se está a cubierto.
            var alturas = new[] { (1.62f, 1.62f), (1.62f, 1.1f), (1.1f, 1.62f) };
            var alLado = new[] { -0.3f, 0f, 0.3f };
            var porPar = alturas.Length * alLado.Length;
            var filtro = new QueryParameters(Capas.Mapa, false, QueryTriggerInteraction.Ignore);
            var ve = new bool[n, n * 2];
            var (rayos, golpes) = (new NativeArray<RaycastCommand>(n * 2 * porPar, Allocator.TempJob), new NativeArray<RaycastHit>(n * 2 * porPar, Allocator.TempJob));
            for (var a = 0; a < n; a++)
            {
                for (var b = 0; b < n * 2; b++)
                for (var k = 0; k < porPar; k++)
                {
                    var (arriba, abajo) = alturas[k / alLado.Length];
                    var lado = Vector3.Cross(Vector3.up, todos[b] - todos[a * 2]).normalized * alLado[k % alLado.Length];
                    var (de, hasta) = (todos[a * 2] + Vector3.up * arriba + lado, todos[b] + Vector3.up * abajo + lado);
                    rayos[b * porPar + k] = new RaycastCommand(de, (hasta - de).normalized, filtro, Vector3.Distance(de, hasta));
                }
                RaycastCommand.ScheduleBatch(rayos, golpes, 128).Complete();
                for (var b = 0; b < n * 2; b++)
                for (var k = 0; k < porPar && !ve[a, b]; k++)
                    ve[a, b] = golpes[b * porPar + k].colliderEntityId == default;
            }
            rayos.Dispose();
            golpes.Dispose();
            // El par a contra el par b: si se ven de alguna de las dos maneras. Lo demás es lo mismo girado.
            bool SeVen(int a, int b) => ve[a, b * 2] || ve[a, b * 2 + 1] || ve[b, a * 2] || ve[b, a * 2 + 1];
            var buenos = Enumerable.Range(0, n).Where(a => !ve[a, a * 2 + 1]).ToArray();
            float Separan(int a, int b) => Mathf.Min((todos[a * 2] - todos[b * 2]).magnitude, (todos[a * 2] - todos[b * 2 + 1]).magnitude);
            // Se prueban todos los grupos de cuatro, dejando los que ya no pueden separar más que el mejor. La quinta pareja, que solo hace
            // falta de nueve jugadores en adelante, se busca después para el mejor de ellos.
            var mejores = new List<(float nota, int[] grupo)>();
            void Seguir(List<int> grupo, List<int> quedan, float separan)
            {
                if (mejores.Count == 0 || grupo.Count * 1000f + separan > mejores[^1].nota)
                    mejores.Add((grupo.Count * 1000f + separan, grupo.ToArray()));
                if (grupo.Count == 4)
                    return;
                for (var i = 0; i < quedan.Count && grupo.Count + quedan.Count - i > mejores[^1].grupo.Length - 1; i++)
                {
                    var otro = quedan[i];
                    var junto = grupo.Count == 0 ? 999f : Mathf.Min(separan, grupo.Min(g => Separan(g, otro)));
                    if (mejores[^1].grupo.Length == 4 && junto <= mejores[^1].nota - 4000f)
                        continue;
                    grupo.Add(otro);
                    Seguir(grupo, quedan.Skip(i + 1).Where(q => !SeVen(otro, q) && Separan(otro, q) > 9f).ToList(), junto);
                    grupo.RemoveAt(grupo.Count - 1);
                }
            }
            Seguir(new List<int>(), buenos.ToList(), 999f);
            mejores = mejores.AsEnumerable().Reverse().Take(3).ToList();
            string Donde(int g) => FormattableString.Invariant($"({sitios[g].x:0.0}f, {sitios[g].z:0.0}f, {Mathf.Repeat(Mathf.Atan2(-sitios[g].x, -sitios[g].z) * Mathf.Rad2Deg, 360f):0}f)");
            // Desde qué distancia ve a alguno de los del mejor grupo: cuanto más lejos, mejor.
            float VeA(int q) => mejores[0].grupo.SelectMany(g => new[] { (ve[q, g * 2] || ve[g, q * 2], g * 2), (ve[q, g * 2 + 1] || ve[g, q * 2 + 1], g * 2 + 1) })
                .Where(v => v.Item1).Select(v => (todos[q * 2] - todos[v.Item2]).magnitude).DefaultIfEmpty(200f).Min();
            foreach (var otro in buenos.Except(mejores[0].grupo).OrderByDescending(q => Mathf.Min(VeA(q), mejores[0].grupo.Min(g => Separan(g, q)) * 2.5f)).Take(8))
                Debug.Log($"MAPA quinta a {mejores[0].grupo.Min(g => Separan(g, otro)):0} m, ve a alguien a {VeA(otro):0} m: {Donde(otro)}");
            Debug.Log($"MAPA {n} sitios por lado, {buenos.Length} que no ven a su par");
            foreach (var (nota, grupo) in mejores)
                Debug.Log($"MAPA inicios {nota:0}: " + string.Join(", ", grupo.Select(Donde)));
            UnityEngine.Object.DestroyImmediate(mapa);
        }

        /// <summary>Cambia de sitio los inicios del mapa ya hecho: no hace falta volver a calcular la luz.</summary>
        public static void PonerInicios()
        {
            const string ruta = "Assets/Resources/Mapas/nevado.prefab";
            var raiz = PrefabUtility.LoadPrefabContents(ruta);
            var mapa = raiz.GetComponent<Mapa>();
            if (mapa.CuantosInicios != Inicios.Length * 2)
                throw new InvalidOperationException($"El mapa tiene {mapa.CuantosInicios} inicios");
            for (var i = 0; i < mapa.CuantosInicios; i++)
            {
                var (x, z, gira) = Inicios[i / 2];
                mapa.Inicio(i).SetPositionAndRotation(DondePisa(Quaternion.Euler(0f, i % 2 * 180f, 0f) * new Vector3(x, 0f, z)), Quaternion.Euler(0f, gira + i % 2 * 180f, 0f));
            }
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            PrefabUtility.UnloadPrefabContents(raiz);
            var puesto = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ruta));
            Physics.SyncTransforms();
            PorDondeSeAnda();
            UnityEngine.Object.DestroyImmediate(puesto);
            Debug.Log("MAPA inicios puestos");
        }

        /// <summary>Vistas del mapa para revisarlo sin abrir el juego, y la foto de su tarjeta.</summary>
        public static void Fotos() => Obra.Fotos("nevado", new[]
        {
            ("1_loma", EnElSuelo(new Vector3(-25.4f, 0f, 27f)) + Vector3.up * 1.6f, new Vector3(6f, -1f, -10f)),
            ("2_lago", new Vector3(12f, 1.2f, 9f), new Vector3(-8f, 0.4f, -6f)),
            ("3_cabana", EnElSuelo(new Vector3(22f, 0f, -4f)) + Vector3.up * 1.6f, new Vector3(35f, 1.6f, 3f)),
            ("4_dentro", new Vector3(33.2f, 1.9f, 5.6f), new Vector3(35f, 1.2f, -1f)),
            ("5_inicio", EnElSuelo(new Vector3(-40f, 0f, 40f)) + Vector3.up * 1.6f, new Vector3(-20f, 3f, 30f)),
            ("6_orilla", EnElSuelo(new Vector3(-16f, 0f, 14f)) + Vector3.up * 1.6f, new Vector3(20f, 0f, 6f)),
            ("7_bosque", EnElSuelo(new Vector3(30f, 0f, 36f)) + Vector3.up * 1.6f, new Vector3(48f, 4f, 44f)),
            ("8_roca", EnElSuelo(new Vector3(9f, 0f, 36f)) + Vector3.up * 1.6f, new Vector3(2f, 0.8f, 30f)),
            ("9_arriba", new Vector3(56f, 52f, -56f), new Vector3(0f, -6f, 0f)),
            ("a_sol", EnElSuelo(new Vector3(-6f, 0f, -20f)) + Vector3.up * 1.6f, new Vector3(20f, 5f, 10f))
        }, EnElSuelo(new Vector3(17f, 0f, -9f)) + Vector3.up * 1.9f, new Vector3(36f, 2.2f, 4f), 56f);
    }
}
