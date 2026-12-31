using System;
using System.Collections.Generic;
using System.Linq;
using LightWars.Mapas;
using UnityEditor;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Mapa "Ciudad del desierto": calles de arena entre casas de adobe, con azoteas a las que se sube por fuera, un puente entre
    /// dos de ellas, un mercado con toldos alrededor de la fuente y un oasis en cada extremo. Es igual girado media vuelta, para
    /// que nadie salga ganando por el sitio donde empieza.
    /// </summary>
    public static class Desierto
    {
        const float Mitad = 34f;
        // El piso de las azoteas.
        const float Azotea = 3.45f;
        const float Losa = 0.25f;
        // Agachado se cabe por aquí; de pie, no.
        const float Agachado = 1.42f;

        static readonly Vector3 Sol = new Vector3(-0.6f, 0.62f, -0.34f).normalized;

        static readonly Color Turquesa = new(0.2f, 0.98f, 1.02f), Granate = new(1.35f, 0.24f, 0.18f), Ocre = new(1.75f, 1.02f, 0.26f);
        static readonly Color Indigo = new(0.26f, 0.4f, 1.15f), Crema = new(1.65f, 1.5f, 1.18f), Barro = new(1.02f, 0.5f, 0.32f);
        static readonly Color Madera = new(0.95f, 0.72f, 0.5f), Oro = new(1.9f, 1.3f, 0.4f);
        static readonly Color Lumbre = new(1f, 0.72f, 0.44f);

        static readonly List<(Vector3 lugar, Color color, float radio)> brillos = new();
        static readonly List<(Vector3 centro, float radio)> palmas = new();
        static readonly List<(Vector3 centro, float radio)> aguas = new();

        static Obra.Molde jarron, tinaja, saco, cupula, fruta;

        [MenuItem("LightWars/Mapas/Construir el desierto")]
        public static void Construir() => Hacer(1f);

        /// <summary>Con menos rayos de luz, para ver cambios antes.</summary>
        public static void Probar()
        {
            Hacer(0.35f);
            Fotos();
        }

        public static void ConstruirYFotos()
        {
            Construir();
            Fotos();
        }

        static void Hacer(float calidad)
        {
            var obra = new Obra(23)
            {
                sol = Sol, colorSol = new Color(2.35f, 1.72f, 1.02f), cieloAlto = new Color(0.44f, 0.6f, 0.8f),
                cieloBajo = new Color(0.66f, 0.52f, 0.36f), suelo = new Color(0.56f, 0.42f, 0.26f), limite = Mitad, encima = Encima,
                tinteEncima = false, copas = PasaElSol,
                acabado = material => material switch { "arena" => (0.9f, 0.22f, 0f), "cal" => (1.1f, 0.2f, 0f), "arenisca" => (1.1f, 0.35f, 0f), _ => (1.1f, 0.25f, 0f) },
                // Arena que se lleva el viento.
                aire = new AireDelMapa { cuantas = 320, color = new Color(1f, 0.82f, 0.52f, 0.3f), caja = new Vector3(18f, 5f, 18f), viento = new Vector3(3.4f, -0.12f, 1.3f), forma = new Vector4(0.008f, 0.075f, 0.2f, 0.4f), bajoTecho = 0.2f }
            };
            brillos.Clear();
            palmas.Clear();
            aguas.Clear();
            (jarron, tinaja, saco, cupula) = (Vasija(0.17f, 0.26f, 0.07f), Vasija(0.3f, 0.4f, 0.17f), Saco(), Cupula());
            fruta = Obra.Esculpir(p => Bola(p, Vector3.one), Vector3.one * -1.2f, Vector3.one * 1.2f, 0.2f, 48);

            Suelo(obra);
            Fuente(obra);
            Obra.DosVeces(g =>
            {
                CasaGrande(obra, g);
                CasaChica(obra, g);
                Puente(obra, g);
                Mercado(obra, g);
                Oasis(obra, g);
                Afueras(obra, g);
                CasaChica(obra, g, new Vector3(-6.4f, 0f, 17.6f));
                CasaChica(obra, g * Quaternion.Euler(0f, 90f, 0f), new Vector3(-2.2f, 0f, 17.8f));
                Barrio(obra, g);
                Campamento(obra, g);
            });
            Muralla(obra);
            Horizonte(obra);
            obra.Cupula(TexturasMapa.CieloDelDesierto);
            obra.Extra(Agua(), "LightWars/MapaAgua", m =>
            {
                m.SetColor("_Fondo", new Color(0.03f, 0.3f, 0.31f));
                m.SetColor("_Reflejo", new Color(0.5f, 0.8f, 0.84f));
            });
            obra.Extra(Templo.Laminas("fuego", llamas, 1f), "LightWars/MapaFuego", m => m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + "fuego.png")));
            llamas.Clear();
            obra.Luces(brillos, Array.Empty<(Vector3, Vector3, Vector3, Color)>());
            obra.Terminar("desierto", Plantilla, calidad);
        }

        // El viento deja arena encima de todo; donde salta la cal asoma el adobe.
        static (string, float) Encima(string material) => material switch
        {
            "arena" => ("losa", 1.05f),
            "cal" => ("adobe", 1f),
            _ => ("arena", 1f)
        };

        static Mapa Plantilla()
        {
            var mapa = new GameObject("plantilla").AddComponent<Mapa>();
            // Dónde empieza cada uno y hacia dónde mira. Los que van seguidos salen en lados contrarios.
            var sitios = new[] { (31.8f, 31.2f, 240f), (31.8f, 1.2f, 270f), (-29.4f, 31.2f, 120f), (-18.6f, 16.8f, 225f), (0.6f, 30f, 180f) };
            mapa.Configurar(sitios.SelectMany(s => new[] { 0f, 180f }.Select(vuelta =>
                {
                    var inicio = new GameObject("Inicio").transform;
                    inicio.SetParent(mapa.transform, false);
                    inicio.SetPositionAndRotation(Quaternion.Euler(0f, vuelta, 0f) * new Vector3(s.Item1, 0f, s.Item2), Quaternion.Euler(0f, s.Item3 + vuelta, 0f));
                    return inicio;
                })).ToArray(), Sol, new Color(1.6f, 1.2f, 0.74f), new Color(0.44f, 0.52f, 0.62f), new Color(0.4f, 0.31f, 0.2f),
                new Color(0.93f, 0.8f, 0.62f), new Color(1f, 0.86f, 0.6f), 0.0078f, Mitad);
            return mapa;
        }

        // --- Piezas -----------------------------------------------------------------

        // Lámina pegada a una pared que mira hacia "mira".
        static void Pegada(Obra obra, string material, Vector3 centro, Vector3 mira, float ancho, float alto, Color tono, float arena = -0.6f) =>
            obra.Lamina(material, centro, Vector3.Cross(mira, Vector3.up) * ancho, Vector3.up * alto, tono, arena);

        // La casa de un lado es de adobe y la del otro va encalada: así se sabe dónde se está.
        static (string material, Color tono) Pared(Quaternion g) => g == Quaternion.identity ? ("adobe", new Color(1.12f, 1f, 0.86f)) : ("cal", new Color(1.12f, 1.08f, 1f));

        /// <summary>Muro con puertas y ventanas; cada hueco lleva su dintel de madera.</summary>
        /// <param name="remata">Las puntas se alargan medio grueso, para cerrar la esquina con los muros que llegan de lado.</param>
        /// <param name="huecos">Desde, hasta, abajo y arriba, en metros a lo largo del muro.</param>
        static void Muro(Obra obra, Vector3 a, Vector3 b, float alto, (string material, Color tono) pared, Color marco, bool remata,
            params (float desde, float hasta, float abajo, float arriba)[] huecos)
        {
            const float grueso = 0.34f;
            var largo = Vector3.Distance(a, b);
            var eje = (b - a) / largo;
            var giro = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up));
            var cortes = huecos.SelectMany(h => new[] { h.desde, h.hasta }).Append(0f).Append(largo).OrderBy(c => c).ToList();
            for (var i = 0; i + 1 < cortes.Count; i++)
            {
                var (desde, hasta) = (cortes[i], cortes[i + 1]);
                var hueco = huecos.FirstOrDefault(h => (desde + hasta) / 2f > h.desde && (desde + hasta) / 2f < h.hasta);
                if (remata && i == 0)
                    desde -= grueso / 2f;
                if (remata && i + 2 == cortes.Count)
                    hasta += grueso / 2f;
                foreach (var (abajo, arriba) in hueco.arriba > 0f ? new[] { (0f, hueco.abajo), (hueco.arriba, alto) } : new[] { (0f, alto) })
                    if (arriba - abajo > 0.02f)
                        obra.Bloque(pared.material, a + eje * ((desde + hasta) / 2f) + Vector3.up * ((abajo + arriba) / 2f), new Vector3(hasta - desde, arriba - abajo, grueso),
                            giro, 0f, -0.05f, pared.tono, conBase: abajo > 0f, corrida: false);
            }
            foreach (var h in huecos)
            {
                var medio = a + eje * ((h.desde + h.hasta) / 2f);
                obra.Bloque("tablas", medio + Vector3.up * (h.arriba + 0.06f), new Vector3(h.hasta - h.desde + 0.44f, 0.2f, grueso + 0.08f), giro, 0.015f, -0.4f, Madera * 0.8f, choca: false, conBase: true);
                // Los pasos rotos no llevan marco.
                if (h.arriba <= Agachado + 0.01f)
                    continue;
                foreach (var x in new[] { h.desde, h.hasta })
                    obra.Bloque("pintura", a + eje * x + Vector3.up * ((h.abajo + h.arriba) / 2f), new Vector3(0.1f, h.arriba - h.abajo, grueso + 0.05f), giro, 0f, -0.35f, marco, choca: false, conBase: true);
                if (h.abajo > 0f)
                    obra.Bloque("tablas", medio + Vector3.up * h.abajo, new Vector3(h.hasta - h.desde + 0.24f, 0.09f, grueso + 0.16f), giro, 0.01f, -0.2f, Madera, choca: false, conBase: true);
            }
        }

        // Puntas de las vigas del techo, que asoman por la fachada.
        static void Vigas(Obra obra, Vector3 a, Vector3 b, float altura)
        {
            var largo = Vector3.Distance(a, b);
            var eje = (b - a) / largo;
            var giro = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up));
            var cuantas = Mathf.RoundToInt(largo / 0.95f);
            for (var k = 0; k < cuantas; k++)
                obra.Bloque("tablas", a + eje * ((k + 0.5f) * largo / cuantas) + Vector3.up * altura, new Vector3(0.15f, 0.15f, 0.86f), giro * Quaternion.Euler(0f, 0f, obra.Azar(-9f, 9f)), 0.02f, -0.4f, Madera * 0.75f, choca: false, conBase: true);
        }

        /// <summary>Pretil de azotea, con el remate redondeado.</summary>
        static void Pretil(Obra obra, Vector3 a, Vector3 b, float alto, (string material, Color tono) pared)
        {
            var largo = Vector3.Distance(a, b);
            var giro = Quaternion.LookRotation(Vector3.Cross((b - a) / largo, Vector3.up));
            obra.Bloque(pared.material, (a + b) / 2f + Vector3.up * (alto / 2f), new Vector3(largo, alto, 0.3f), giro, 0.09f, 0.05f, pared.tono, corrida: false);
        }

        /// <summary>Escalera maciza, pegada a una pared. Por encima lleva una rampa lisa.</summary>
        /// <param name="pie">Centro del borde de abajo.</param>
        static void Escalera(Obra obra, Vector3 pie, Vector3 sube, float ancho, float alto, float fondo, (string material, Color tono) pared)
        {
            var giro = Quaternion.LookRotation(sube);
            var peldanos = Mathf.RoundToInt(alto / 0.24f);
            var (contra, huella) = (alto / peldanos, fondo / peldanos);
            for (var i = 0; i < peldanos; i++)
            {
                var h = (i + 1) * contra;
                obra.Bloque(pared.material, pie + giro * new Vector3(0f, h / 2f, (i + 0.5f) * huella), new Vector3(ancho, h, huella + 0.01f), giro, 0.025f, 0.02f, pared.tono, choca: false, corrida: false);
            }
            obra.Relleno(pie, giro, ancho, alto, fondo, peldanos);
            var rampa = giro * Quaternion.Euler(-Mathf.Atan2(alto, fondo) * Mathf.Rad2Deg, 0f, 0f);
            obra.Choque(pie + giro * new Vector3(0f, alto / 2f, fondo / 2f) - rampa * Vector3.up * 0.3f + Vector3.up * contra * 0.35f, new Vector3(ancho, 0.6f, Mathf.Sqrt(alto * alto + fondo * fondo) + 0.1f), rampa);
        }

        /// <summary>Tela tendida entre dos puntos, que hace panza.</summary>
        static void Lona(Obra obra, Vector3 a, Vector3 b, float ancho, float panza, Color color, int tramos)
        {
            var lado = Vector3.Cross(Vector3.up, b - a).normalized;
            Vector3 Punto(int i)
            {
                var t = i / (float)tramos;
                return Vector3.Lerp(a, b, t) - Vector3.up * (panza * 4f * t * (1f - t));
            }
            for (var i = 0; i < tramos; i++)
            {
                var (p, q) = (Punto(i), Punto(i + 1));
                var giro = Quaternion.LookRotation(q - p, Vector3.Cross(q - p, lado));
                obra.Bloque("pintura", (p + q) / 2f, new Vector3(ancho, 0.025f, Vector3.Distance(p, q) + 0.02f), giro, 0f, -0.35f, color * (i % 2 == 0 ? 1f : 0.96f), choca: false, conBase: true, corrida: false);
            }
        }

        /// <summary>Alfombra con cenefa y rombos. Vale colgada o en el suelo.</summary>
        static void Alfombra(Obra obra, Vector3 centro, Vector3 mira, Vector3 arriba, float ancho, float alto, Color fondo, Color dibujo)
        {
            var lado = Vector3.Cross(mira, arriba);
            void Pieza(float x, float y, float a, float b, Color color, float sale, float gira = 0f)
            {
                var (u, v) = (Quaternion.AngleAxis(gira, mira) * lado, Quaternion.AngleAxis(gira, mira) * arriba);
                obra.Lamina("pintura", centro + lado * x + arriba * y + mira * sale, u * a, v * b, color, -0.45f);
            }
            Pieza(0f, 0f, ancho, alto, dibujo, 0.012f);
            Pieza(0f, 0f, ancho * 0.88f, alto * 0.92f, fondo * 0.55f, 0.017f);
            Pieza(0f, 0f, ancho * 0.8f, alto * 0.87f, fondo, 0.022f);
            var cuantos = Mathf.Max(1, Mathf.RoundToInt(alto / ancho * 1.6f));
            for (var k = 0; k < cuantos; k++)
            {
                var y = ((k + 0.5f) / cuantos - 0.5f) * alto * 0.8f;
                Pieza(0f, y, ancho * 0.36f, ancho * 0.36f, dibujo, 0.027f, 45f);
                Pieza(0f, y, ancho * 0.2f, ancho * 0.2f, fondo * 0.5f, 0.032f, 45f);
            }
        }

        static void Farol(Obra obra, Vector3 lugar, float fuerza, float alcance)
        {
            obra.Bloque("pintura", lugar + Vector3.up * 0.42f, new Vector3(0.02f, 0.5f, 0.02f), Quaternion.identity, 0f, -0.5f, Oro * 0.4f, choca: false, conBase: true);
            obra.Tambor(lugar + Vector3.up * 0.1f, Quaternion.identity, 0.12f, 0.08f, -0.6f, true, "pintura", "pintura", Oro * 0.6f);
            obra.Tambor(lugar - Vector3.up * 0.17f, Quaternion.identity, 0.1f, 0.06f, -0.6f, true, "pintura", "pintura", Oro * 0.6f);
            obra.Tambor(lugar - Vector3.up * 0.11f, Quaternion.identity, 0.07f, 0.21f, -0.6f, false, "pintura", "pintura", Crema);
            obra.Antorcha(lugar, Lumbre * fuerza, alcance);
            brillos.Add((lugar, Lumbre, 0.75f));
        }

        static void Poner(Obra obra, Obra.Molde molde, Vector3 pie, float tamano, Color tono, bool choca = true) =>
            obra.Poner(molde, "adobe", pie, Quaternion.Euler(0f, obra.Azar(0f, 360f), 0f), tamano, -0.12f, choca, tono: tono);

        static void Sacos(Obra obra, Vector3 pie, Quaternion g, int cuantos)
        {
            for (var k = 0; k < cuantos; k++)
                obra.Poner(saco, "adobe", pie + g * new Vector3(k % 2 * 0.62f - 0.3f + obra.Azar(-0.05f, 0.05f), k / 2 * 0.3f, obra.Azar(-0.06f, 0.06f)), g * Quaternion.Euler(0f, obra.Azar(-14f, 14f), obra.Azar(-4f, 4f)), 1f, -0.1f, true, tono: new Color(1.5f, 1.25f, 0.92f));
        }

        // --- Suelo ------------------------------------------------------------------

        static void Suelo(Obra obra)
        {
            float Losas(Vector3 p)
            {
                // La plaza, la calle del mercado y los pasos hacia las puertas, medio tapados por la arena.
                var plaza = new Vector2(p.x, p.z).magnitude - 6.4f;
                var calle = Mathf.Max(Mathf.Abs(p.z) - 2.2f, Mathf.Abs(p.x) - 32f);
                // La calle que da la vuelta por fuera del barrio viejo.
                var vuelta = Mathf.Abs(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) - 22.2f) - 0.6f;
                var cruce = Mathf.Max(Mathf.Abs(p.x + Mathf.Sign(p.z) * 1.2f) - 1.6f, Mathf.Abs(p.z) - 15f);
                var d = Mathf.Min(Mathf.Min(plaza, vuelta), Mathf.Min(calle, cruce));
                var roto = (Ruido(p * 0.38f + Vector3.one * 5f) - 0.5f) * 1.9f + (Ruido(p * 1.2f) - 0.5f) * 0.6f + (Ruido(p * 3.7f) - 0.5f) * 0.3f;
                return Mathf.Clamp01(0.5f - d * 0.5f + roto);
            }
            obra.Lamina("arena", Vector3.zero, Vector3.right * 86f, Vector3.forward * 86f, Color.white, nu: 30, nv: 30, capa: Losas);
            obra.Choque(new Vector3(0f, -0.5f, 0f), new Vector3(86f, 1f, 86f), Quaternion.identity);
        }

        // --- Plaza ------------------------------------------------------------------

        static void Fuente(Obra obra)
        {
            const int lados = 10;
            const float radio = 2.15f;
            var piedra = new Color(1.12f, 1.02f, 0.88f);
            for (var k = 0; k < lados; k++)
            {
                var g = Quaternion.Euler(0f, k * 360f / lados, 0f);
                var ancho = 2f * (radio + 0.2f) * Mathf.Tan(Mathf.PI / lados);
                obra.Bloque("arenisca", g * new Vector3(0f, 0.28f, radio), new Vector3(ancho, 0.56f, 0.4f), g, 0.04f, 0.02f, piedra);
                obra.Bloque("cal", g * new Vector3(0f, 0.6f, radio), new Vector3(ancho + 0.06f, 0.1f, 0.56f), g, 0.03f, -0.1f, Turquesa * 0.9f, choca: false, conBase: true);
            }
            obra.Tambor(Vector3.zero, Quaternion.identity, radio, 0.06f, -0.4f, true, "cal", "cal", Turquesa * 0.8f);
            aguas.Add((Vector3.up * 0.42f, radio - 0.12f));

            obra.Tambor(Vector3.zero, Quaternion.identity, 0.62f, 1.05f, -0.1f, true, "arenisca", "arenisca", piedra);
            obra.Tambor(Vector3.up * 1.05f, Quaternion.identity, 1.06f, 0.24f, 0f, true, "arenisca", "arenisca", piedra);
            aguas.Add((Vector3.up * 1.31f, 0.94f));
            obra.Tambor(Vector3.up * 1.29f, Quaternion.identity, 0.32f, 1f, -0.1f, true, "arenisca", "arenisca", piedra);
            obra.Tambor(Vector3.up * 2.29f, Quaternion.identity, 0.58f, 0.18f, 0f, true, "arenisca", "arenisca", piedra);
            obra.Poner(cupula, "cal", Vector3.up * 2.45f, Quaternion.identity, 0.26f, -0.5f, false, tono: Turquesa);
            obra.Choque(Vector3.up * 0.52f, new Vector3(1.1f, 1.05f, 1.1f), Quaternion.identity);
            obra.Choque(Vector3.up * 1.17f, new Vector3(1.9f, 0.26f, 1.9f), Quaternion.identity);
            obra.Choque(Vector3.up * 1.9f, new Vector3(0.62f, 1.4f, 0.62f), Quaternion.identity);
        }

        static void Mercado(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var alSur = g * Quaternion.Euler(0f, 180f, 0f);
            Puesto(obra, P(10.9f, 0f, 3.6f), alSur, Granate, Crema);
            Puesto(obra, P(-9.3f, 0f, 4.5f), alSur * Quaternion.Euler(0f, 3f, 0f), Ocre, Indigo);
            Puesto(obra, P(17.6f, 0f, 3.4f), alSur * Quaternion.Euler(0f, -5f, 0f), Turquesa, Crema);
            Puesto(obra, P(-4.9f, 0f, 1.1f), g * Quaternion.Euler(0f, 78f, 0f), Crema, Granate);

            // Telas de casa a casa, que dan sombra a la calle.
            var colores = new[] { Granate, Crema * 0.9f, Ocre };
            for (var k = 0; k < 3; k++)
                Lona(obra, P(9.1f + k * 1.75f, 4.35f, 5f), P(9.3f + k * 1.7f, 4.3f, -5.9f), 1.35f, 0.85f + k * 0.12f, colores[k], 7);

            // Carro volcado, cajas y tinajas para cubrirse.
            Carro(obra, P(5.6f, 0f, 0.7f), g * Quaternion.Euler(0f, 24f, 0f));
            foreach (var (x, y, z, lado, giro) in new[]
            {
                (-12.7f, 0f, 1.4f, 1.1f, 12f), (-13.8f, 0f, 1.9f, 1.1f, -7f), (-13.2f, 1.1f, 1.6f, 0.8f, 33f), (3.4f, 0f, 5.6f, 0.9f, 20f), (14.2f, 0f, 0.4f, 1.1f, -14f)
            })
                Puerto.Caja(obra, P(x, y, z), lado, g * Quaternion.Euler(0f, giro, 0f), Madera * 1.2f);
            foreach (var (x, z, t) in new[] { (4.1f, 4.6f, 1f), (4.6f, 5.4f, 0.85f), (-6.4f, 5.2f, 1f), (15.3f, 0.9f, 1.05f), (15.6f, 0f, 0.85f) })
                Poner(obra, tinaja, P(x, 0f, z), t, Barro);
        }

        static void Puesto(Obra obra, Vector3 pie, Quaternion g, Color a, Color b)
        {
            void Palo(float x, float y, float z, float mx, float my, float mz) =>
                obra.Bloque("tablas", pie + g * new Vector3(x, y, z), new Vector3(mx, my, mz), g, 0.012f, -0.4f, Madera, choca: false, conBase: true);
            foreach (var x in new[] { -1.3f, 1.3f })
            {
                Palo(x, 1.24f, 0.5f, 0.09f, 2.48f, 0.09f);
                Palo(x, 1.02f, -0.95f, 0.09f, 2.04f, 0.09f);
                obra.Choque(pie + g * new Vector3(x, 1.24f, 0.5f), new Vector3(0.12f, 2.48f, 0.12f), g);
                obra.Choque(pie + g * new Vector3(x, 1.02f, -0.95f), new Vector3(0.12f, 2.04f, 0.12f), g);
            }
            // Mostrador.
            Palo(0f, 0.92f, 0f, 2.6f, 0.07f, 0.86f);
            obra.Bloque("tablas", pie + g * new Vector3(0f, 0.45f, -0.34f), new Vector3(2.5f, 0.88f, 0.05f), g, 0f, -0.3f, Madera * 0.9f, choca: false, conBase: true);
            obra.Choque(pie + Vector3.up * 0.48f, new Vector3(2.6f, 0.96f, 0.86f), g);
            // Toldo a rayas, con el faldón colgando por delante.
            var caida = g * Quaternion.Euler(-14f, 0f, 0f);
            for (var k = 0; k < 7; k++)
            {
                var x = -1.32f + k * 0.44f;
                var color = k % 2 == 0 ? a : b;
                obra.Bloque("pintura", pie + g * new Vector3(x, 2.3f, -0.32f), new Vector3(0.44f, 0.025f, 1.95f), caida, 0f, -0.3f, color, choca: false, conBase: true, corrida: false);
                obra.Bloque("pintura", pie + g * new Vector3(x, 1.93f, -1.27f), new Vector3(0.44f, 0.24f, 0.02f), g, 0f, -0.5f, color, choca: false, conBase: true, corrida: false);
            }
            // Mercancía: cestas de fruta y jarrones.
            var frutas = new[] { new Color(1.7f, 0.5f, 0.12f), new Color(1.5f, 0.2f, 0.14f), new Color(0.6f, 0.85f, 0.2f), Oro };
            for (var k = 0; k < 3; k++)
            {
                var cesta = pie + g * new Vector3(-0.9f + k * 0.72f, 0.96f, 0.05f);
                obra.Tambor(cesta, Quaternion.identity, 0.27f, 0.16f, -0.4f, false, "tablas", "tablas", Madera * 1.3f);
                for (var n = 0; n < 7; n++)
                {
                    var r = n == 0 ? 0f : 0.15f;
                    obra.Poner(fruta, "pintura", cesta + new Vector3(Mathf.Cos(n * 1.05f) * r, n == 0 ? 0.2f : 0.13f, Mathf.Sin(n * 1.05f) * r), Quaternion.identity, 0.085f, -0.6f, false, tono: frutas[(k + (a == Granate ? 1 : 0)) % 4] * obra.Azar(0.85f, 1.1f));
                }
            }
            Poner(obra, jarron, pie + g * new Vector3(1.05f, 0.95f, 0.12f), 0.8f, Turquesa * 0.9f, false);
            Alfombra(obra, pie + g * new Vector3(0.3f, 0.5f, -0.37f), g * Vector3.back, Vector3.up, 0.9f, 0.62f, b, a);
        }

        static void Carro(Obra obra, Vector3 pie, Quaternion g)
        {
            void Pieza(float x, float y, float z, float a, float b, float c) =>
                obra.Bloque("tablas", pie + g * new Vector3(x, y, z), new Vector3(a, b, c), g, 0.012f, -0.3f, Madera, choca: false, conBase: true);
            Pieza(0f, 0.72f, 0f, 2.3f, 0.08f, 1.2f);
            foreach (var z in new[] { -0.58f, 0.58f })
            {
                Pieza(0f, 0.95f, z, 2.3f, 0.42f, 0.05f);
                Pieza(1.75f, 0.7f, z * 0.75f, 1.5f, 0.08f, 0.08f);
                // Rueda con sus radios.
                obra.Tambor(pie + g * new Vector3(-0.2f, 0.52f, z * 1.16f - 0.04f), g * Quaternion.Euler(90f, 0f, 0f), 0.52f, 0.08f, -0.5f, true, "tablas", "tablas", Madera * 0.8f);
            }
            Pieza(-1.13f, 0.95f, 0f, 0.05f, 0.42f, 1.2f);
            Sacos(obra, pie + g * new Vector3(-0.35f, 0.76f, 0f), g, 3);
            obra.Choque(pie + Vector3.up * 0.58f, new Vector3(2.35f, 1.16f, 1.5f), g);
            // Las varas.
            obra.Choque(pie + g * new Vector3(1.8f, 0.45f, 0f), new Vector3(1.4f, 0.6f, 1f), g);
        }

        // --- Casas ------------------------------------------------------------------

        // Dos cuartos, escalera por fuera y otro cuarto con cúpula en la azotea.
        static void CasaGrande(Obra obra, Quaternion g)
        {
            const float muro = Azotea - Losa;
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var pared = Pared(g);
            var marco = g == Quaternion.identity ? Turquesa * 0.75f : Indigo * 0.8f;
            Muro(obra, P(4.5f, 0f, 5f), P(13.5f, 0f, 5f), muro, pared, marco, true, (1.6f, 3.1f, 0f, 2.3f), (5.4f, 6.9f, 1.05f, 2.15f));
            Muro(obra, P(13.5f, 0f, 13.5f), P(4.5f, 0f, 13.5f), muro, pared, marco, true, (1.2f, 3f, 0f, Agachado), (5.7f, 7f, 1.05f, 2.15f));
            Muro(obra, P(4.5f, 0f, 13.33f), P(4.5f, 0f, 5.17f), muro, pared, marco, false, (3.4f, 4.9f, 0f, 2.3f), (6.2f, 7.3f, 1.05f, 2.15f));
            Muro(obra, P(13.5f, 0f, 5.17f), P(13.5f, 0f, 13.33f), muro, pared, marco, false);
            Muro(obra, P(9.2f, 0f, 8.43f), P(9.2f, 0f, 13.33f), muro, pared, marco, false, (1.27f, 2.67f, 0f, 2.3f));
            Muro(obra, P(9.37f, 0f, 8.6f), P(13.33f, 0f, 8.6f), muro, pared, marco, false, (1.23f, 2.53f, 0f, 2.3f));
            obra.Bloque(pared.material, P(9f, Azotea - Losa / 2f, 9.25f), new Vector3(9.3f, Losa, 8.8f), g, 0.04f, 0.1f, pared.tono, conBase: true, corrida: false);
            Vigas(obra, P(4.6f, 0f, 5f), P(13.4f, 0f, 5f), muro - 0.18f);
            Vigas(obra, P(4.5f, 0f, 13.2f), P(4.5f, 0f, 5.2f), muro - 0.18f);
            foreach (var z in new[] { 6.1f, 7.2f })
                obra.Bloque("tablas", P(9f, muro - 0.09f, z), new Vector3(8.7f, 0.16f, 0.16f), g, 0.02f, -0.5f, Madera * 0.7f, choca: false, conBase: true);

            // Azotea: pretiles con huecos para la escalera y el puente.
            Pretil(obra, P(4.5f, Azotea, 5.15f), P(9f, Azotea, 5.15f), 0.74f, pared);
            Pretil(obra, P(4.65f, Azotea, 5.3f), P(4.65f, Azotea, 9.35f), 0.74f, pared);
            Pretil(obra, P(4.65f, Azotea, 11.45f), P(4.65f, Azotea, 13.5f), 0.74f, pared);
            Pretil(obra, P(4.8f, Azotea, 13.35f), P(7.6f, Azotea, 13.35f), 0.74f, pared);
            Pretil(obra, P(9.4f, Azotea, 13.35f), P(13.5f, Azotea, 13.35f), 0.74f, pared);
            Pretil(obra, P(13.35f, Azotea, 9f), P(13.35f, Azotea, 10.6f), 0.74f, pared);
            Pretil(obra, P(13.35f, Azotea, 12.4f), P(13.35f, Azotea, 13.2f), 0.74f, pared);
            Escalera(obra, P(14.4f, 0f, 5.2f), g * Vector3.forward, 1.5f, Azotea, 5.5f, pared);
            obra.Bloque(pared.material, P(14.4f, Azotea / 2f, 11.55f), new Vector3(1.5f, Azotea, 1.7f), g, 0.04f, 0.05f, pared.tono, corrida: false);
            // Quien sube corriendo no se cae por el otro lado.
            Pretil(obra, P(13.65f, Azotea, 12.25f), P(15.15f, Azotea, 12.25f), 0.74f, pared);
            Pretil(obra, P(15f, Azotea, 10.7f), P(15f, Azotea, 12.1f), 0.74f, pared);

            // Cuarto de arriba.
            const float alto = 2.5f;
            Muro(obra, P(9f, Azotea, 5.17f), P(13.5f, Azotea, 5.17f), alto, pared, marco, false, (1.4f, 2.9f, 0.95f, 1.95f));
            Muro(obra, P(13.5f, Azotea, 8.9f), P(9f, Azotea, 8.9f), alto, pared, marco, false, (0.97f, 2.27f, 0f, 2.1f));
            Muro(obra, P(9.17f, Azotea, 8.73f), P(9.17f, Azotea, 5.34f), alto, pared, marco, false, (1.1f, 2.4f, 0f, 2.1f));
            Muro(obra, P(13.33f, Azotea, 5.34f), P(13.33f, Azotea, 8.73f), alto, pared, marco, false, (1.1f, 2.3f, 0.95f, 1.95f));
            obra.Bloque(pared.material, P(11.17f, Azotea + alto + 0.12f, 7.03f), new Vector3(4.66f, 0.24f, 4.06f), g, 0.05f, 0.08f, pared.tono, conBase: true, corrida: false);
            obra.Tambor(P(11.17f, Azotea + alto + 0.22f, 7.03f), Quaternion.identity, 1.62f, 0.34f, -0.1f, false, pared.material, pared.material, pared.tono);
            obra.Poner(cupula, "cal", P(11.17f, Azotea + alto + 0.54f, 7.03f), Quaternion.identity, 1.56f, -0.55f, false, tono: g == Quaternion.identity ? Turquesa : Indigo * 1.2f);
            obra.Tambor(P(11.17f, Azotea + alto + 2.05f, 7.03f), Quaternion.identity, 0.07f, 0.5f, -0.6f, true, "pintura", "pintura", Oro);
            obra.Choque(P(11.17f, Azotea + alto + 1f, 7.03f), new Vector3(2.4f, 1.6f, 2.4f), g);
            Farol(obra, P(11.2f, Azotea + 2f, 7f), 6f, 6f);
            Alfombra(obra, P(11.2f, Azotea + 0.005f, 7f), Vector3.up, g * Vector3.forward, 1.5f, 2.3f, Granate, Oro * 0.8f);
            Puerto.Caja(obra, P(12.7f, Azotea, 5.9f), 0.8f, g * Quaternion.Euler(0f, 8f, 0f), Madera * 1.2f);

            // Azotea abierta: algo con que cubrirse y ropa tendida.
            Sacos(obra, P(7.2f, Azotea, 8.4f), g * Quaternion.Euler(0f, 20f, 0f), 6);
            Puerto.Caja(obra, P(6f, Azotea, 12.4f), 1f, g * Quaternion.Euler(0f, 9f, 0f), Madera * 1.2f);
            Poner(obra, tinaja, P(12.5f, Azotea, 12.6f), 1f, Barro);
            Poner(obra, tinaja, P(11.7f, Azotea, 12.7f), 0.8f, Barro * 1.1f);

            // Por dentro.
            Farol(obra, P(7f, 2.35f, 9.4f), 13f, 9f);
            Farol(obra, P(11.4f, 2.3f, 11f), 11f, 8f);
            Farol(obra, P(11.6f, 2.3f, 6.8f), 11f, 8f);
            Alfombra(obra, P(6.9f, 0.01f, 9.4f), Vector3.up, g * Vector3.forward, 1.9f, 3.2f, g == Quaternion.identity ? Granate : Indigo, Crema * 0.8f);
            Alfombra(obra, P(9f, 1.75f, 12.1f), g * Vector3.left, Vector3.up, 1.3f, 1.9f, Indigo, Oro * 0.7f);
            Puerto.Caja(obra, P(5.4f, 0f, 12.5f), 1f, g * Quaternion.Euler(0f, 4f, 0f), Madera * 1.2f);
            Puerto.Caja(obra, P(6.5f, 0f, 12.7f), 0.8f, g * Quaternion.Euler(0f, -11f, 0f), Madera * 1.2f);
            Puerto.Caja(obra, P(12.6f, 0f, 9.5f), 1.1f, g * Quaternion.Euler(0f, 6f, 0f), Madera * 1.2f);
            Sacos(obra, P(12.4f, 0f, 6f), g * Quaternion.Euler(0f, 84f, 0f), 4);
            foreach (var (x, z, t) in new[] { (8.6f, 12.7f, 1f), (8.3f, 11.9f, 0.8f), (5.2f, 5.8f, 0.9f) })
                Poner(obra, tinaja, P(x, 0f, z), t, Barro);
            // Alfombras a la venta en la fachada.
            Alfombra(obra, P(4.31f, 1.5f, 12.2f), g * Vector3.left, Vector3.up, 1.2f, 1.9f, Granate, Crema * 0.8f);
            Alfombra(obra, P(12.75f, 1.6f, 4.81f), g * Vector3.back, Vector3.up, 1.1f, 1.8f, Ocre, Granate * 0.8f);
        }

        /// <param name="corrida">Cuánto se aparta de su sitio, para poner otra igual.</param>
        static void CasaChica(Obra obra, Quaternion g, Vector3 corrida = default)
        {
            const float muro = Azotea - Losa;
            Vector3 P(float x, float y, float z) => g * (corrida + new Vector3(x, y, z));
            // Al revés que la grande, para que cada calle tenga de las dos.
            var pared = Pared(g == Quaternion.identity ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
            var marco = g == Quaternion.identity ? Indigo * 0.8f : Turquesa * 0.75f;
            Muro(obra, P(-14.5f, 0f, 6f), P(-7f, 0f, 6f), muro, pared, marco, true, (1.2f, 2.7f, 0f, 2.3f), (4.4f, 5.9f, 1.05f, 2.15f));
            Muro(obra, P(-7f, 0f, 6.17f), P(-7f, 0f, 12.33f), muro, pared, marco, false, (1f, 2.5f, 0f, 2.3f));
            Muro(obra, P(-7f, 0f, 12.5f), P(-14.5f, 0f, 12.5f), muro, pared, marco, true);
            Muro(obra, P(-14.5f, 0f, 12.33f), P(-14.5f, 0f, 6.17f), muro, pared, marco, false, (0.9f, 2.7f, 0f, Agachado), (3.9f, 5.1f, 1.05f, 2.15f));
            obra.Bloque(pared.material, P(-10.75f, Azotea - Losa / 2f, 9.25f), new Vector3(7.8f, Losa, 6.8f), g, 0.04f, 0.1f, pared.tono, conBase: true, corrida: false);
            Vigas(obra, P(-14.4f, 0f, 6f), P(-7.1f, 0f, 6f), muro - 0.18f);
            foreach (var x in new[] { -12.6f, -10.8f, -9f })
                obra.Bloque("tablas", P(x, muro - 0.09f, 9.25f), new Vector3(0.16f, 0.16f, 6.2f), g, 0.02f, -0.5f, Madera * 0.7f, choca: false, conBase: true);

            Pretil(obra, P(-14.5f, Azotea, 6.15f), P(-11.4f, Azotea, 6.15f), 0.74f, pared);
            Pretil(obra, P(-10f, Azotea, 6.15f), P(-7f, Azotea, 6.15f), 0.74f, pared);
            Pretil(obra, P(-7.15f, Azotea, 6.3f), P(-7.15f, Azotea, 9.35f), 0.74f, pared);
            Pretil(obra, P(-7.15f, Azotea, 11.45f), P(-7.15f, Azotea, 12.5f), 0.74f, pared);
            Pretil(obra, P(-14.35f, Azotea, 6.3f), P(-14.35f, Azotea, 12.5f), 0.74f, pared);
            Pretil(obra, P(-14.2f, Azotea, 12.35f), P(-9.3f, Azotea, 12.35f), 0.74f, pared);
            Escalera(obra, P(-14.7f, 0f, 13.4f), g * Vector3.right, 1.5f, Azotea, 5.5f, pared);
            obra.Bloque(pared.material, P(-8.35f, Azotea / 2f, 13.4f), new Vector3(1.7f, Azotea, 1.5f), g, 0.04f, 0.05f, pared.tono, corrida: false);
            Pretil(obra, P(-7.65f, Azotea, 12.65f), P(-7.65f, Azotea, 14.15f), 0.74f, pared);
            Pretil(obra, P(-9.2f, Azotea, 14f), P(-7.8f, Azotea, 14f), 0.74f, pared);

            // Toldo en la azotea y torre de viento.
            var (lonaA, lonaB) = g == Quaternion.identity ? (Ocre, Crema) : (Turquesa, Crema);
            foreach (var x in new[] { -13.6f, -10.6f })
            foreach (var z in new[] { 7f, 9.6f })
            {
                obra.Bloque("tablas", P(x, Azotea + 1.15f, z), new Vector3(0.09f, 2.3f, 0.09f), g, 0.01f, -0.4f, Madera, choca: false);
                obra.Choque(P(x, Azotea + 1.15f, z), new Vector3(0.12f, 2.3f, 0.12f), g);
            }
            for (var k = 0; k < 4; k++)
                Lona(obra, P(-13.7f, Azotea + 2.3f, 7.1f + k * 0.8f), P(-10.5f, Azotea + 2.3f, 7.1f + k * 0.8f), 0.8f, 0.24f, k % 2 == 0 ? lonaA : lonaB, 4);
            Alfombra(obra, P(-12.1f, Azotea + 0.005f, 8.3f), Vector3.up, g * Vector3.right, 1.6f, 2.5f, Indigo, Crema * 0.8f);
            TorreDeViento(obra, P(-12.9f, Azotea, 11.3f), g, 1.7f, 3.6f, pared);
            Puerto.Caja(obra, P(-9.3f, Azotea, 7.6f), 1f, g * Quaternion.Euler(0f, -9f, 0f), Madera * 1.2f);
            Sacos(obra, P(-9.7f, Azotea, 11.2f), g * Quaternion.Euler(0f, 70f, 0f), 4);

            Farol(obra, P(-10.7f, 2.3f, 9.2f), 14f, 9f);
            Alfombra(obra, P(-10.4f, 0.01f, 9.2f), Vector3.up, g * Vector3.right, 1.8f, 3f, g == Quaternion.identity ? Ocre * 0.8f : Granate, Crema * 0.7f);
            Puerto.Caja(obra, P(-8f, 0f, 11.4f), 1.1f, g * Quaternion.Euler(0f, 5f, 0f), Madera * 1.2f);
            Puerto.Caja(obra, P(-9.2f, 0f, 11.6f), 0.9f, g * Quaternion.Euler(0f, -13f, 0f), Madera * 1.2f);
            Puerto.Caja(obra, P(-8.1f, 1.1f, 11.4f), 0.8f, g * Quaternion.Euler(0f, 21f, 0f), Madera * 1.2f);
            Sacos(obra, P(-13.4f, 0f, 7.2f), g * Quaternion.Euler(0f, 90f, 0f), 6);
            foreach (var (x, z, t) in new[] { (-13.7f, 11.8f, 1f), (-12.9f, 11.9f, 0.8f), (-7.7f, 6.7f, 0.85f) })
                Poner(obra, tinaja, P(x, 0f, z), t, Barro);
            Alfombra(obra, P(-6.81f, 1.55f, 11.6f), g * Vector3.right, Vector3.up, 1.1f, 1.8f, Indigo, Oro * 0.7f);
            Alfombra(obra, P(-9.4f, Azotea + 0.35f, 5.98f), g * Vector3.back, Vector3.up, 1.2f, 1f, Granate, Crema * 0.8f);
        }

        // Torre con rendijas arriba, que mete el aire fresco en las casas.
        static void TorreDeViento(Obra obra, Vector3 pie, Quaternion g, float lado, float alto, (string material, Color tono) pared)
        {
            obra.Bloque(pared.material, pie + Vector3.up * (alto * 0.32f), new Vector3(lado, alto * 0.64f, lado), g, 0.05f, -0.05f, pared.tono, corrida: false);
            obra.Bloque(pared.material, pie + Vector3.up * (alto * 0.65f), new Vector3(lado + 0.2f, 0.16f, lado + 0.2f), g, 0.04f, 0f, pared.tono, choca: false, conBase: true);
            obra.Bloque("adobe", pie + Vector3.up * (alto * 0.8f), new Vector3(lado - 0.34f, alto * 0.3f, lado - 0.34f), g, 0f, -0.6f, new Color(0.2f, 0.15f, 0.11f), choca: false);
            obra.Choque(pie + Vector3.up * (alto * 0.82f), new Vector3(lado, alto * 0.36f, lado), g);
            for (var cara = 0; cara < 4; cara++)
            for (var k = 0; k < 4; k++)
                obra.Bloque(pared.material, pie + g * Quaternion.Euler(0f, cara * 90f, 0f) * new Vector3((k / 3f - 0.5f) * (lado - 0.18f), alto * 0.8f, lado / 2f - 0.09f), new Vector3(0.17f, alto * 0.3f, 0.17f), g, 0f, -0.2f, pared.tono, choca: false);
            obra.Bloque(pared.material, pie + Vector3.up * (alto * 0.97f), new Vector3(lado + 0.24f, alto * 0.06f + 0.06f, lado + 0.24f), g, 0.05f, 0.05f, pared.tono, choca: false, conBase: true);
        }

        // Une las dos azoteas por encima de la calle, sobre tres arcos.
        static void Puente(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var piedra = ("arenisca", new Color(1.1f, 1f, 0.86f));
            const float z = 10.4f;
            obra.Bloque("arenisca", P(-1.25f, Azotea - 0.2f, z), new Vector3(11.4f, 0.4f, 2.1f), g, 0.03f, 0.1f, piedra.Item2, conBase: true, corrida: false);
            foreach (var x in new[] { -4.4f, 1.9f })
            {
                obra.Bloque("arenisca", P(x, 1.55f, z), new Vector3(0.9f, 3.1f, 1.9f), g, 0.05f, -0.05f, piedra.Item2, corrida: false);
                obra.Bloque("arenisca", P(x, 0.22f, z), new Vector3(1.16f, 0.44f, 2.16f), g, 0.05f, 0.1f, piedra.Item2);
            }
            foreach (var (desde, hasta, arranca) in new[] { (-6.83f, -4.85f, 2.25f), (-3.95f, 1.45f, 1.95f), (2.35f, 4.33f, 2.25f) })
            {
                // Dovelas del arco, y relleno hasta el tablero.
                const int piezas = 11;
                var (centro, a, b) = ((desde + hasta) / 2f, (hasta - desde) / 2f, Azotea - 0.42f - arranca - 0.18f);
                for (var k = 0; k < piezas; k++)
                {
                    Vector2 En(float t) => new(centro - a * Mathf.Cos(t * Mathf.PI), arranca + b * Mathf.Sin(t * Mathf.PI));
                    var (p, q) = (En(k / (float)piezas), En((k + 1f) / piezas));
                    var medio = (p + q) / 2f;
                    var angulo = Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg;
                    obra.Bloque("arenisca", P(medio.x, medio.y + 0.1f, z), new Vector3(Vector2.Distance(p, q) + 0.05f, 0.24f, 1.86f), g * Quaternion.Euler(0f, 0f, angulo), 0.02f, -0.1f, piedra.Item2 * obra.Azar(0.94f, 1.08f), choca: false, conBase: true);
                    var hueco = Azotea - 0.38f - medio.y;
                    if (hueco > 0.25f)
                        obra.Bloque("adobe", P(medio.x, medio.y + hueco / 2f + 0.04f, z), new Vector3(q.x - p.x + 0.01f, hueco, 1.76f), g, 0f, -0.15f, new Color(1.12f, 1f, 0.86f), choca: false, conBase: true, corrida: false);
                }
            }
            foreach (var lado in new[] { -0.92f, 0.92f })
            foreach (var (desde, hasta) in new[] { (-7f, -4.7f), (-3.3f, 0.6f), (2f, 4.5f) })
                Pretil(obra, P(desde, Azotea, z + lado), P(hasta, Azotea, z + lado), 0.7f, piedra);
            Puerto.Caja(obra, P(-2f, Azotea, z - 0.42f), 0.8f, g * Quaternion.Euler(0f, 11f, 0f), Madera * 1.2f);
        }

        // --- Afueras ----------------------------------------------------------------

        static void Oasis(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var centro = P(17.7f, 0f, 17.6f);
            const int piedras = 15;
            for (var k = 0; k < piedras; k++)
            {
                var giro = Quaternion.Euler(0f, k * 360f / piedras + obra.Azar(-5f, 5f), 0f);
                var h = obra.Azar(0.2f, 0.42f);
                obra.Bloque("arenisca", centro + giro * new Vector3(0f, h / 2f - 0.03f, 2.35f + obra.Azar(-0.08f, 0.12f)), new Vector3(obra.Azar(0.8f, 1.1f), h, obra.Azar(0.45f, 0.65f)), giro * Quaternion.Euler(obra.Azar(-4f, 4f), 0f, 0f), 0.08f, 0.12f, new Color(1.05f, 0.98f, 0.86f));
            }
            aguas.Add((centro + Vector3.up * 0.13f, 2.3f));

            foreach (var (x, z, alto, cae) in new[] { (15.1f, 19.4f, 5.6f, 14f), (20.6f, 16.2f, 6.4f, 200f), (18.9f, 20.9f, 5.1f, 250f), (15.6f, 15.3f, 6.9f, 95f), (21.4f, 12.6f, 5.4f, 300f) })
                Palmera(obra, P(x, 0f, z), alto, g * Quaternion.Euler(0f, cae, 0f));
            // Lo verde crece junto al agua.
            for (var k = 0; k < 26; k++)
            {
                var giro = Quaternion.Euler(0f, k * 137.5f, 0f);
                var lugar = centro + giro * new Vector3(0f, -0.03f, obra.Azar(2.7f, 3.9f));
                if (obra.Ocupado(lugar.x, lugar.z, 0.1f))
                    continue;
                var tono = new Color(obra.Azar(0.95f, 1.2f), obra.Azar(0.95f, 1.1f), 0.72f);
                if (k % 5 == 0)
                    for (var n = 0; n < 7; n++)
                        obra.Hoja(TexturasMapa.Helecho, lugar, giro * Quaternion.Euler(0f, n * 51f, 0f) * Quaternion.Euler(18f, 0f, 0f), 0.3f, obra.Azar(0.8f, 1.15f), 3, 80f, tono);
                else
                    for (var n = 0; n < 2; n++)
                        obra.Hoja(TexturasMapa.Hierba, lugar, giro * Quaternion.Euler(0f, n * 90f, 0f), obra.Azar(0.7f, 1.1f), obra.Azar(0.45f, 0.9f), 1, 0f, tono);
            }
        }

        static void Palmera(Obra obra, Vector3 pie, float alto, Quaternion hacia)
        {
            var tramos = Mathf.RoundToInt(alto / 0.42f);
            Vector3 Eje(float t) => pie + hacia * new Vector3(0f, alto * t, alto * 0.16f * t * t);
            for (var k = 0; k < tramos; k++)
            {
                var (a, b) = (Eje(k / (float)tramos), Eje((k + 1f) / tramos));
                var radio = Mathf.Lerp(0.23f, 0.14f, k / (float)tramos) * (k == 0 ? 1.25f : 1f);
                obra.Tambor(a, Quaternion.FromToRotation(Vector3.up, b - a) * Quaternion.Euler(0f, k * 37f, 0f), radio, Vector3.Distance(a, b) + 0.03f, -0.9f, false, "corteza", "corteza", new Color(1.35f, 1.15f, 0.9f));
            }
            // Se va torciendo al subir: por trozos, para que las balas no se paren en el aire.
            for (var k = 0; k < 5; k++)
                obra.ChoqueDeTronco(Eje((k + 0.5f) / 5f), Mathf.Lerp(0.25f, 0.15f, k / 5f), alto / 5f + 0.4f, 0.27f);

            var copa = Eje(1f);
            palmas.Add((copa, 2.7f));
            const int hojas = 17;
            for (var k = 0; k < hojas; k++)
            {
                // Las de fuera cuelgan y están más secas.
                var t = k / (hojas - 1f);
                var largo = obra.Azar(2.3f, 2.9f);
                var tono = Color.Lerp(new Color(0.95f, 1.08f, 0.62f), new Color(1.35f, 1.12f, 0.6f), t * t) * obra.Azar(0.88f, 1.1f);
                obra.Hoja(TexturasMapa.Helecho, copa, Quaternion.Euler(0f, k * 137.5f, 0f) * Quaternion.Euler(Mathf.Lerp(12f, 82f, t), 0f, 0f), 0.95f, largo, 5, Mathf.Lerp(62f, 88f, t), tono);
            }
            for (var k = 0; k < 5; k++)
                obra.Poner(fruta, "pintura", copa + Quaternion.Euler(0f, k * 72f, 0f) * new Vector3(0f, -0.2f, 0.17f), Quaternion.identity, 0.1f, -0.6f, false, tono: new Color(0.95f, 0.4f, 0.12f));
        }

        // Sombra a rayas debajo de las palmeras.
        static float PasaElSol(Vector3 p)
        {
            var pasa = 1f;
            foreach (var (centro, radio) in palmas)
            {
                if (centro.y < p.y + 0.4f)
                    continue;
                var q = p + Sol * ((centro.y - p.y) / Sol.y);
                var d = new Vector2(q.x - centro.x, q.z - centro.z);
                var r = d.magnitude / radio;
                if (r > 1f)
                    continue;
                var hoja = Mathf.Cos(Mathf.Atan2(d.y, d.x) * 11f + Ruido(centro) * 9f) * 0.5f + 0.5f;
                var denso = Mathf.Clamp01(1.3f - r * 1.15f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.75f * r, 0.3f + 0.7f * r, hoja) + (0.35f - r) * 2f);
                pasa *= 1f - 0.86f * Mathf.Clamp01(denso);
            }
            return pasa;
        }

        static void Afueras(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var pared = Pared(g);
            var otra = Pared(g == Quaternion.identity ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);

            // Pozo con su techo, delante de uno de los sitios donde se empieza.
            var pozo = P(-1.6f, 0f, 16.6f);
            for (var k = 0; k < 8; k++)
            {
                var giro = Quaternion.Euler(0f, k * 45f, 0f);
                obra.Bloque("arenisca", pozo + giro * new Vector3(0f, 0.46f, 0.82f), new Vector3(0.78f, 0.92f, 0.32f), giro, 0.04f, 0.02f, new Color(1.1f, 1f, 0.86f));
            }
            obra.Tambor(pozo, Quaternion.identity, 0.7f, 0.5f, -0.8f, true, "adobe", "adobe", new Color(0.1f, 0.1f, 0.1f));
            foreach (var x in new[] { -0.95f, 0.95f })
                obra.Bloque("tablas", pozo + g * new Vector3(x, 1.25f, 0f), new Vector3(0.14f, 2.5f, 0.14f), g, 0.015f, -0.3f, Madera);
            obra.Bloque("tablas", pozo + Vector3.up * 1.9f, new Vector3(2f, 0.12f, 0.12f), g, 0.02f, -0.4f, Madera, choca: false, conBase: true);
            foreach (var lado in new[] { -1f, 1f })
                obra.Bloque("tablas", pozo + g * new Vector3(0f, 2.62f, lado * 0.42f), new Vector3(2.5f, 0.07f, 1.05f), g * Quaternion.Euler(lado * 32f, 0f, 0f), 0.01f, 0f, Madera * 1.1f, choca: false, conBase: true);

            // Casilla baja: se entra de pie por un lado y agachado por el otro, y se sube por las cajas.
            const float alto = 2.5f;
            Muro(obra, P(-21.6f, 0f, 8f), P(-17.6f, 0f, 8f), alto, pared, Granate * 0.7f, true, (1.3f, 2.7f, 0f, 2.1f));
            Muro(obra, P(-17.6f, 0f, 12.4f), P(-21.6f, 0f, 12.4f), alto, pared, Granate * 0.7f, true, (1.2f, 2.9f, 0f, Agachado));
            Muro(obra, P(-17.6f, 0f, 8.17f), P(-17.6f, 0f, 12.23f), alto, pared, Granate * 0.7f, false, (1.4f, 2.6f, 1.05f, 1.95f));
            Muro(obra, P(-21.6f, 0f, 12.23f), P(-21.6f, 0f, 8.17f), alto, pared, Granate * 0.7f, false);
            obra.Bloque(pared.material, P(-19.6f, alto + 0.1f, 10.2f), new Vector3(4.5f, 0.2f, 4.9f), g, 0.04f, 0.1f, pared.tono, conBase: true, corrida: false);
            Vigas(obra, P(-21.5f, 0f, 8f), P(-17.7f, 0f, 8f), alto - 0.12f);
            Pretil(obra, P(-21.6f, alto + 0.2f, 8.1f), P(-19.4f, alto + 0.2f, 8.1f), 0.6f, pared);
            Farol(obra, P(-19.6f, 2f, 10.2f), 9f, 7f);
            Puerto.Caja(obra, P(-16.5f, 0f, 9.4f), 1.2f, g * Quaternion.Euler(0f, 6f, 0f), Madera * 1.2f);
            Puerto.Caja(obra, P(-16.6f, 0f, 10.7f), 1.1f, g * Quaternion.Euler(0f, -8f, 0f), Madera * 1.2f);
            Puerto.Caja(obra, P(-16.7f, 1.2f, 9.5f), 0.9f, g * Quaternion.Euler(0f, 17f, 0f), Madera * 1.2f);
            Sacos(obra, P(-20.8f, 0f, 9f), g * Quaternion.Euler(0f, 90f, 0f), 4);

            // Torre de viento grande y muretes entre las casas y la muralla.
            TorreDeViento(obra, P(19.6f, 0f, 8.6f), g, 2.6f, 7.6f, otra);
            Murete(obra, P(16.6f, 0f, 14.1f), P(20f, 0f, 13.3f), 1.15f, pared);
            Murete(obra, P(6f, 0f, 16.6f), P(10.4f, 0f, 17.2f), 1.2f, otra);
            Murete(obra, P(-8.4f, 0f, 17.6f), P(-11.6f, 0f, 18.8f), 1.2f, pared);
            // Más alto que una persona: sin él, dos de los sitios donde se empieza se ven de punta a punta de la calle.
            Murete(obra, P(-16.4f, 0f, 15.6f), P(-16.6f, 0f, 19f), 2.1f, otra);
            Murete(obra, P(-19.2f, 0f, 4.2f), P(-16.4f, 0f, 4.8f), 1.2f, otra);
            Carro(obra, P(11.9f, 0f, 19.4f), g * Quaternion.Euler(0f, 160f, 0f));
            Carro(obra, P(-6.2f, 0f, 20.6f), g * Quaternion.Euler(0f, 12f, 0f));
            foreach (var (x, z, lado, giro) in new[] { (4.9f, 20.9f, 1.2f, 6f), (5.2f, 19.6f, 1f, -18f), (-13.4f, 20.9f, 1.1f, 9f), (18.4f, 5.9f, 1.1f, 14f), (2.6f, 14.2f, 1f, 30f) })
                Puerto.Caja(obra, P(x, 0f, z), lado, g * Quaternion.Euler(0f, giro, 0f), Madera * 1.2f);
            foreach (var (x, z, t) in new[] { (-14.6f, 20.4f, 1f), (-15.1f, 21.2f, 0.85f), (20.9f, 6.3f, 1f), (21.4f, 5.5f, 0.8f), (7.3f, 14.4f, 0.95f), (-15.6f, 7.3f, 0.95f) })
                Poner(obra, tinaja, P(x, 0f, z), t, Barro);
            foreach (var (x, z, alta, cae) in new[] { (-21.2f, 20.9f, 5.8f, 150f), (-3.7f, 15f, 5.9f, 60f), (-20.6f, 5.2f, 5.2f, 100f) })
                Palmera(obra, P(x, 0f, z), alta, g * Quaternion.Euler(0f, cae, 0f));
        }

        // Las calles nuevas entre las casas y la muralla: soportales, puestos, telas y muretes.
        static void Barrio(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var pared = Pared(g);
            var otra = Pared(g == Quaternion.identity ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity);
            var piedra = new Color(1.12f, 1.02f, 0.88f);

            // Soportal de cuatro arcos, con azotea a la que se llega por unas cajas.
            foreach (var x in new[] { 6f, 9.4f, 12.8f, 16.2f, 19.6f })
            {
                obra.Bloque("arenisca", P(x, 1.35f, 25.4f), new Vector3(0.62f, 2.7f, 0.62f), g, 0.06f, 0f, piedra, corrida: false);
                obra.Bloque("arenisca", P(x, 2.52f, 25.4f), new Vector3(0.95f, 0.26f, 0.95f), g, 0.05f, 0.05f, piedra, choca: false, conBase: true);
            }
            obra.Bloque(pared.material, P(12.8f, 2.98f, 25.4f), new Vector3(14.6f, 0.66f, 0.7f), g, 0.05f, 0.05f, pared.tono, conBase: true, corrida: false);
            Muro(obra, P(19.6f, 0f, 30.2f), P(6f, 0f, 30.2f), Azotea - Losa, pared, Turquesa * 0.75f, false, (2.4f, 3.9f, 0f, 2.3f), (6f, 7.4f, 1.05f, 2.1f), (9.6f, 11.1f, 0f, 2.3f));
            obra.Bloque(pared.material, P(12.8f, Azotea - Losa / 2f, 27.8f), new Vector3(14.6f, Losa, 5.5f), g, 0.04f, 0.1f, pared.tono, conBase: true, corrida: false);
            Vigas(obra, P(6f, 0f, 25.1f), P(19.6f, 0f, 25.1f), Azotea - 0.5f);
            Pretil(obra, P(5.6f, Azotea, 25.2f), P(11f, Azotea, 25.2f), 0.74f, pared);
            Pretil(obra, P(13.4f, Azotea, 25.2f), P(20f, Azotea, 25.2f), 0.74f, pared);
            Pretil(obra, P(20f, Azotea, 30.4f), P(5.6f, Azotea, 30.4f), 0.74f, pared);
            Escalera(obra, P(-0.4f, 0f, 27.6f), g * Vector3.right, 1.6f, Azotea, 5.9f, pared);
            Puerto.Caja(obra, P(12.2f, Azotea, 28.4f), 1f, g * Quaternion.Euler(0f, 11f, 0f), Madera * 1.2f);
            Sacos(obra, P(16.8f, Azotea, 26.4f), g, 6);
            foreach (var x in new[] { 7.7f, 14.5f })
                Farol(obra, P(x, 2.35f, 27.6f), 12f, 8f);
            Puesto(obra, P(11.1f, 0f, 28.8f), g, Ocre, Crema);
            Alfombra(obra, P(16.4f, 0.01f, 27.8f), Vector3.up, g * Vector3.right, 1.8f, 3f, Granate, Crema * 0.7f);
            foreach (var (x, z, t) in new[] { (18.9f, 29.4f, 1f), (18.1f, 29.6f, 0.8f), (6.7f, 29.4f, 0.9f), (21.2f, 25.6f, 1f) })
                Poner(obra, tinaja, P(x, 0f, z), t, Barro);

            // Muretes y torre entre la calle de fuera y la muralla.
            TorreDeViento(obra, P(-26.4f, 0f, 25.6f), g, 2.6f, 7.8f, otra);
            Murete(obra, P(-26.6f, 0f, 30.2f), P(-23.6f, 0f, 31f), 1.2f, pared);
            Murete(obra, P(-31.4f, 0f, 24.4f), P(-28.8f, 0f, 23.8f), 2.1f, pared);
            Murete(obra, P(-23.6f, 0f, 24.2f), P(-23.6f, 0f, 27f), 1.2f, otra);
            Murete(obra, P(23.6f, 0f, 30.4f), P(26.4f, 0f, 29.4f), 1.2f, otra);
            Murete(obra, P(28.8f, 0f, 27f), P(31.6f, 0f, 27.6f), 2.1f, otra);
            Murete(obra, P(24.4f, 0f, 21.6f), P(24.4f, 0f, 24.4f), 1.2f, pared);
            Carro(obra, P(25.6f, 0f, 26.4f), g * Quaternion.Euler(0f, 208f, 0f));
            // Telas de lado a lado de la calle de la puerta.
            var telas = new[] { Turquesa, Crema * 0.9f, Granate, Ocre };
            for (var k = 0; k < 4; k++)
                Lona(obra, P(23.9f + k * 1.9f, 4.1f, 5.4f), P(24f + k * 1.85f, 4.05f, -5.8f), 1.4f, 0.8f + k % 2 * 0.15f, telas[k], 7);
            foreach (var x in new[] { 23.4f, 31.4f })
                obra.Bloque("tablas", P(x, 2.05f, 5.5f), new Vector3(0.16f, 4.1f, 0.16f), g, 0.02f, -0.3f, Madera);
            foreach (var x in new[] { 23.4f, 31.4f })
                obra.Bloque("tablas", P(x, 2.05f, -5.9f), new Vector3(0.16f, 4.1f, 0.16f), g, 0.02f, -0.3f, Madera);
            foreach (var z in new[] { 5.5f, -5.9f })
                obra.Bloque("tablas", P(27.4f, 4.12f, z), new Vector3(8.4f, 0.12f, 0.12f), g, 0.02f, -0.3f, Madera, choca: false, conBase: true);
            Puesto(obra, P(27.6f, 0f, 4f), g * Quaternion.Euler(0f, 180f, 0f), Granate, Crema);
            foreach (var (x, y, z, lado, giro) in new[] { (24.4f, 0f, -1.6f, 1.2f, 14f), (25.6f, 0f, -1.9f, 1f, -8f), (24.6f, 1.2f, -1.7f, 0.8f, 30f), (3f, 0f, 24.2f, 1.1f, 7f), (22.4f, 0f, 32.4f, 1.2f, -5f), (-10.4f, 0f, 31.2f, 1.1f, 12f), (-3.4f, 0f, 24.6f, 1.1f, -11f) })
                Puerto.Caja(obra, P(x, y, z), lado, g * Quaternion.Euler(0f, giro, 0f), Madera * 1.2f);
            foreach (var (x, z, alta, cae) in new[] { (-24.4f, 32.4f, 6.2f, 170f), (-3f, 32.6f, 5.8f, 190f), (32.4f, 24.6f, 6.4f, 230f), (22.4f, 18.8f, 5.6f, 80f) })
                Palmera(obra, P(x, 0f, z), alta, g * Quaternion.Euler(0f, cae, 0f));
        }

        // Tiendas de una caravana al abrigo de la muralla, con su hoguera.
        static void Campamento(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var pared = Pared(g);
            foreach (var (x, z, gira, tela, raya) in new[] { (28.4f, -10.6f, 4f, Granate, Crema * 0.95f), (27.8f, -17.4f, -10f, Indigo, Ocre), (28.6f, -24.4f, 7f, Ocre, Granate) })
            {
                var giro = g * Quaternion.Euler(0f, gira, 0f);
                Vector3 T(float a, float b, float c) => P(x, 0f, z) + giro * new Vector3(a, b, c);
                foreach (var a in new[] { -1.9f, 1.9f })
                {
                    obra.Bloque("tablas", T(a, 1.35f, 0f), new Vector3(0.12f, 2.7f, 0.12f), giro, 0.015f, -0.3f, Madera);
                    foreach (var c in new[] { -2f, 2f })
                    {
                        obra.Bloque("tablas", T(a, 0.75f, c), new Vector3(0.09f, 1.5f, 0.09f), giro, 0.01f, -0.3f, Madera, choca: false);
                        obra.Choque(T(a, 0.75f, c), new Vector3(0.12f, 1.5f, 0.12f), giro);
                    }
                }
                // Nadie atraviesa la tela: hacia los lados, donde baja, hay que agacharse.
                foreach (var lado in new[] { -1f, 1f })
                {
                    var (cumbre, alero) = (T(0f, 2.72f, 0f), T(0f, 1.46f, lado * 2.15f));
                    obra.Choque((cumbre + alero) / 2f, new Vector3(4.4f, 0.05f, Vector3.Distance(cumbre, alero)), Quaternion.LookRotation(alero - cumbre));
                }
                for (var k = 0; k < 5; k++)
                foreach (var lado in new[] { -1f, 1f })
                    Lona(obra, T(-1.76f + k * 0.88f, 2.72f, 0f), T(-1.76f + k * 0.88f, 1.46f, lado * 2.15f), 0.89f, 0.1f, k % 2 == 0 ? tela : raya, 3);
                // La parte de atrás, cerrada: para las balas.
                obra.Bloque("pintura", T(1.95f, 1.05f, 0f), new Vector3(0.05f, 2.1f, 3.4f), giro, 0f, -0.35f, tela * 0.9f, corrida: false);
                Alfombra(obra, T(0f, 0.01f, 0f), Vector3.up, giro * Vector3.right, 2.4f, 3.2f, raya * 0.8f, tela * 0.7f);
                Sacos(obra, T(1.2f, 0f, -1.1f), giro, 4);
                Farol(obra, T(-0.4f, 2.16f, 0f), 9f, 7f);
            }
            // Hoguera entre las tiendas.
            var fuego = P(24.4f, 0f, -14f);
            for (var k = 0; k < 9; k++)
            {
                var giro = Quaternion.Euler(0f, k * 40f, 0f);
                obra.Bloque("arenisca", fuego + giro * new Vector3(0f, 0.12f, 0.62f), new Vector3(0.36f, 0.26f, 0.26f), giro, 0.06f, 0f, new Color(0.8f, 0.72f, 0.62f), choca: false);
            }
            for (var k = 0; k < 4; k++)
                obra.Bloque("tablas", fuego + Vector3.up * 0.2f, new Vector3(0.13f, 0.13f, 0.95f), Quaternion.Euler(14f, k * 47f, 0f), 0.02f, -0.3f, new Color(0.4f, 0.28f, 0.2f), choca: false, conBase: true);
            obra.Choque(fuego + Vector3.up * 0.14f, new Vector3(1.25f, 0.28f, 1.25f), Quaternion.identity);
            llamas.Add(fuego + Vector3.up * 0.24f);
            obra.Antorcha(fuego + Vector3.up * 0.8f, new Color(2.6f, 1.15f, 0.36f), 9f);

            Murete(obra, P(23.4f, 0f, -20.6f), P(23.4f, 0f, -23.6f), 1.2f, pared);
            Murete(obra, P(23.2f, 0f, -8.2f), P(25.2f, 0f, -7.4f), 1.2f, pared);
            Murete(obra, P(31f, 0f, -14.2f), P(32.8f, 0f, -14.2f), 1.9f, pared);
            // Arrimado a la muralla: entre la torre y el murete, cierra el paso de una de las salidas.
            Carro(obra, P(31.5f, 0f, -28.9f), g * Quaternion.Euler(0f, 95f, 0f));
            foreach (var (x, y, z, lado, giro) in new[] { (31.6f, 0f, -20.6f, 1.2f, 8f), (31.4f, 1.2f, -20.7f, 0.9f, -16f), (30.4f, 0f, -20.8f, 1f, 24f), (24.6f, 0f, -11f, 1f, 33f), (31.8f, 0f, -7f, 1.1f, 4f) })
                Puerto.Caja(obra, P(x, y, z), lado, g * Quaternion.Euler(0f, giro, 0f), Madera * 1.2f);
            foreach (var (x, z, t) in new[] { (25.4f, -19.6f, 1f), (26f, -20.4f, 0.8f), (32.2f, -27.4f, 1f) })
                Poner(obra, tinaja, P(x, 0f, z), t, Barro);
            foreach (var (x, z, alta, cae) in new[] { (32.2f, -17.6f, 6.4f, 270f), (23.05f, -26.2f, 5.7f, 40f) })
                Palmera(obra, P(x, 0f, z), alta, g * Quaternion.Euler(0f, cae, 0f));
        }

        static readonly List<Vector3> llamas = new();

        static void Murete(Obra obra, Vector3 a, Vector3 b, float alto, (string material, Color tono) pared)
        {
            var largo = Vector3.Distance(a, b);
            var giro = Quaternion.LookRotation(Vector3.Cross((b - a) / largo, Vector3.up));
            obra.Bloque(pared.material, (a + b) / 2f + Vector3.up * (alto / 2f), new Vector3(largo, alto, 0.42f), giro, 0.05f, 0f, pared.tono, corrida: false);
            obra.Bloque("arenisca", (a + b) / 2f + Vector3.up * (alto + 0.04f), new Vector3(largo + 0.12f, 0.12f, 0.56f), giro, 0.03f, 0.05f, new Color(1.1f, 1f, 0.86f), choca: false, conBase: true);
        }

        // --- Muralla y lo que se ve detrás --------------------------------------------

        static void Muralla(Obra obra)
        {
            const float alto = 4.6f;
            var tono = new Color(1.06f, 0.94f, 0.8f);
            for (var lado = 0; lado < 4; lado++)
            {
                var g = Quaternion.Euler(0f, lado * 90f, 0f);
                Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
                obra.Bloque("adobe", P(0f, alto / 2f, Mitad), new Vector3(Mitad * 2f + 1f, alto, 1f), g, 0.04f, -0.08f, tono, corrida: false);
                obra.Bloque("arenisca", P(0f, 0.45f, Mitad), new Vector3(Mitad * 2f + 1f, 0.9f, 1.2f), g, 0.05f, 0.08f, new Color(1.05f, 0.96f, 0.84f), corrida: false);
                obra.Bloque("adobe", P(0f, alto - 0.35f, Mitad), new Vector3(Mitad * 2f + 1f, 0.2f, 1.16f), g, 0.03f, 0f, tono * 1.05f, choca: false, conBase: true, corrida: false);
                for (var x = 1.4f - Mitad; x < Mitad - 1f; x += 1.446f)
                    obra.Bloque("adobe", P(x, alto + 0.34f, Mitad), new Vector3(0.8f, 0.7f, 0.6f), g, 0.09f, 0.05f, tono, choca: false);
                for (var k = 0; k < 12; k++)
                    if (Mathf.Abs(-31.9f + k * 5.8f) > 3f || lado % 2 == 0)
                        obra.Bloque("adobe", P(-31.9f + k * 5.8f, alto / 2f, Mitad - 0.58f), new Vector3(1f, alto, 0.36f), g, 0.07f, -0.05f, tono * 0.97f, corrida: false);
                obra.Limite(P(0f, 9f, Mitad), new Vector3(Mitad * 2f + 2f, 9f, 1f));
                if (lado % 2 == 0)
                    continue;

                // Puerta de la ciudad, cerrada, al final de la calle del mercado.
                foreach (var x in new[] { -2.35f, 2.35f })
                    obra.Bloque("arenisca", P(x, 2.9f, Mitad - 0.7f), new Vector3(1.3f, 5.8f, 0.9f), g, 0.06f, 0f, new Color(1.12f, 1.02f, 0.88f), corrida: false);
                obra.Bloque("arenisca", P(0f, 5.35f, Mitad - 0.7f), new Vector3(3.5f, 1f, 0.9f), g, 0.05f, 0.05f, new Color(1.12f, 1.02f, 0.88f), conBase: true, corrida: false);
                obra.Bloque("arenisca", P(0f, 6.05f, Mitad - 0.7f), new Vector3(6.4f, 0.36f, 1.2f), g, 0.06f, 0.1f, new Color(1.12f, 1.02f, 0.88f), choca: false, conBase: true, corrida: false);
                Pegada(obra, "cal", P(0f, 5.35f, Mitad - 1.165f), g * Vector3.back, 3f, 0.6f, Turquesa, -0.4f);
                foreach (var x in new[] { -0.86f, 0.86f })
                {
                    obra.Bloque("tablas", P(x, 2.42f, Mitad - 0.58f), new Vector3(1.7f, 4.84f, 0.14f), g, 0f, -0.35f, Madera * 0.85f, corrida: false);
                    foreach (var y in new[] { 0.7f, 2.3f, 3.9f })
                        obra.Bloque("pintura", P(x, y, Mitad - 0.67f), new Vector3(1.6f, 0.14f, 0.05f), g, 0f, -0.4f, Oro * 0.45f, choca: false, conBase: true);
                }
            }
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
            {
                var pie = new Vector3(x * (Mitad - 0.4f), 0f, z * (Mitad - 0.4f));
                obra.Bloque("adobe", pie + Vector3.up * 3.3f, new Vector3(2.6f, 6.6f, 2.6f), Quaternion.identity, 0.08f, -0.05f, tono * 1.03f, corrida: false);
                obra.Bloque("adobe", pie + Vector3.up * 6.7f, new Vector3(3f, 0.3f, 3f), Quaternion.identity, 0.05f, 0.05f, tono * 1.05f, choca: false, conBase: true);
                for (var k = 0; k < 8; k++)
                    if (k != 4)
                        obra.Bloque("adobe", pie + new Vector3((k % 3 - 1) * 1.15f, 7.15f, (k / 3 - 1) * 1.15f), new Vector3(0.6f, 0.6f, 0.6f), Quaternion.identity, 0.07f, 0.05f, tono, choca: false);
            }
        }

        // Azoteas, cúpulas y torres que asoman por encima de la muralla.
        static void Horizonte(Obra obra)
        {
            for (var lado = 0; lado < 4; lado++)
            {
                var g = Quaternion.Euler(0f, lado * 90f, 0f);
                for (var x = -Mitad; x < Mitad;)
                {
                    var ancho = obra.Azar(3.6f, 6.4f);
                    var (alto, z) = (obra.Azar(5.4f, 8.8f), Mitad + obra.Azar(3.2f, 5.4f));
                    var centro = g * new Vector3(x + ancho / 2f, 0f, z);
                    var pared = obra.Azar(0f, 1f) < 0.62f ? ("adobe", new Color(1.1f, 0.98f, 0.84f) * obra.Azar(0.88f, 1.1f)) : ("cal", new Color(1.12f, 1.06f, 0.96f));
                    obra.Bloque(pared.Item1, centro + Vector3.up * (alto / 2f), new Vector3(ancho - 0.1f, alto, 3.4f), g, 0.06f, -0.05f, pared.Item2, choca: false, corrida: false);
                    obra.Bloque(pared.Item1, centro + Vector3.up * (alto + 0.06f), new Vector3(ancho + 0.1f, 0.24f, 3.6f), g, 0.05f, 0.1f, pared.Item2, choca: false, conBase: true);
                    for (var k = 0; k < Mathf.FloorToInt(ancho / 1.5f); k++)
                        Pegada(obra, "adobe", g * new Vector3(x + 0.95f + k * 1.5f, alto - 1.15f, z - 1.712f), g * Vector3.back, 0.5f, 0.85f, new Color(0.22f, 0.17f, 0.14f), -0.7f);
                    var adorno = obra.Azar(0f, 1f);
                    if (adorno < 0.34f)
                    {
                        var r = Mathf.Min(ancho, 3.4f) * 0.36f;
                        obra.Tambor(centro + Vector3.up * (alto + 0.12f), Quaternion.identity, r * 1.04f, 0.5f, -0.1f, false, pared.Item1, pared.Item1, pared.Item2);
                        obra.Poner(cupula, "cal", centro + Vector3.up * (alto + 0.6f), Quaternion.identity, r, -0.5f, false, tono: obra.Azar(0f, 1f) < 0.65f ? Turquesa : Oro);
                    }
                    else if (adorno < 0.62f)
                        TorreDeViento(obra, centro + Vector3.up * alto, g, 1.7f, obra.Azar(3f, 4.6f), pared);
                    x += ancho + obra.Azar(-0.1f, 0.9f);
                }
            }
        }

        // --- Formas -----------------------------------------------------------------

        // Vasija de barro torneada, con el cuello estrecho y el labio hacia fuera.
        static Obra.Molde Vasija(float ancho, float medio, float cuello)
        {
            float Forma(Vector3 p)
            {
                var r = new Vector2(p.x, p.z).magnitude;
                var alto = medio * 2f;
                var d = Bola(p - new Vector3(0f, medio * 0.98f, 0f), new Vector3(ancho, medio, ancho));
                d = Unir(d, Tubo(p, new Vector3(0f, alto * 0.86f, 0f), new Vector3(0f, alto * 1.14f, 0f), cuello, cuello * 1.02f), ancho * 0.22f);
                d = Unir(d, Aro(p - new Vector3(0f, alto * 1.17f, 0f), cuello * 1.12f, cuello * 0.24f), 0.012f);
                d = Quitar(d, Mathf.Max(r - cuello * 0.8f, alto * 0.95f - p.y), 0.01f);
                // Pie plano y dos surcos del torno.
                d = Mathf.Max(d, 0.02f - p.y);
                return d + Mathf.Clamp01(1f - Mathf.Abs(p.y - alto * 0.66f) / 0.018f) * 0.008f + Mathf.Clamp01(1f - Mathf.Abs(p.y - alto * 0.58f) / 0.018f) * 0.008f;
            }
            var lado = ancho * 1.12f;
            return Obra.Esculpir(Forma, new Vector3(-lado, -0.01f, -lado), new Vector3(lado, medio * 2.5f, lado), ancho / 15f, 340);
        }

        static Obra.Molde Saco()
        {
            float Forma(Vector3 p)
            {
                var d = Caja(p - new Vector3(0f, 0.16f, 0f), new Vector3(0.32f, 0.15f, 0.21f), 0.12f);
                d = Unir(d, Bola(p - new Vector3(0.36f, 0.17f, 0f), new Vector3(0.05f, 0.07f, 0.1f)), 0.05f);
                return d + (Ruido(p * 6f) - 0.5f) * 0.045f + (Ruido(p * 15f) - 0.5f) * 0.014f;
            }
            return Obra.Esculpir(Forma, new Vector3(-0.42f, -0.04f, -0.3f), new Vector3(0.48f, 0.4f, 0.3f), 0.02f, 150);
        }

        // Media naranja de un metro de radio, con la punta un poco levantada.
        static Obra.Molde Cupula()
        {
            float Forma(Vector3 p)
            {
                var r = new Vector2(p.x, p.z).magnitude;
                var d = new Vector2(r, p.y * (p.y > 0f ? 0.94f : 1f)).magnitude - 1f;
                d = Unir(d, Tubo(p, new Vector3(0f, 0.7f, 0f), new Vector3(0f, 1.2f, 0f), 0.34f, 0.02f), 0.3f);
                return Mathf.Max(d, -0.04f - p.y);
            }
            return Obra.Esculpir(Forma, new Vector3(-1.1f, -0.1f, -1.1f), new Vector3(1.1f, 1.35f, 1.1f), 0.05f, 220);
        }

        static Mesh Agua()
        {
            const int lados = 20;
            var (puntos, triangulos) = (new List<Vector3>(), new List<int>());
            foreach (var (centro, radio) in aguas)
            {
                var medio = puntos.Count;
                puntos.Add(centro);
                for (var k = 0; k < lados; k++)
                {
                    puntos.Add(centro + Quaternion.Euler(0f, k * 360f / lados, 0f) * Vector3.forward * radio);
                    triangulos.AddRange(new[] { medio, medio + 1 + k, medio + 1 + (k + 1) % lados });
                }
            }
            var malla = new Mesh { name = "agua", vertices = puntos.ToArray(), triangles = triangulos.ToArray() };
            malla.RecalculateBounds();
            return malla;
        }

        /// <summary>Vistas del mapa para revisarlo sin abrir el juego, y la foto de su tarjeta.</summary>
        public static void Fotos() => Obra.Fotos("desierto", new[]
        {
            ("1_inicio", new Vector3(1.6f, 1.6f, 20.9f), new Vector3(0f, 1.8f, 0f)),
            ("2_mercado", new Vector3(21.1f, 1.6f, 0.9f), new Vector3(0f, 1.8f, 0f)),
            ("3_esquina", new Vector3(-20.2f, 1.6f, 17.4f), new Vector3(-4f, 1.8f, 4f)),
            ("4_azotea", new Vector3(5.4f, 5.05f, 8.6f), new Vector3(-12f, 3f, 9f)),
            ("5_casa", new Vector3(5.2f, 1.6f, 6.6f), new Vector3(9f, 1.4f, 12.5f)),
            ("6_plaza", new Vector3(-6.2f, 1.6f, -3.4f), new Vector3(6f, 2.4f, 6f)),
            ("7_oasis", new Vector3(12.6f, 1.6f, 14.8f), new Vector3(19f, 1.8f, 18.6f)),
            ("8_puente", new Vector3(-1f, 1.6f, 4.6f), new Vector3(-1.4f, 2.4f, 12f)),
            ("9_arriba", new Vector3(36f, 36f, -36f), new Vector3(0f, 0f, 0f)),
            ("a_soportal", new Vector3(3.4f, 1.6f, 23.2f), new Vector3(13f, 1.8f, 28f)),
            ("b_puerta", new Vector3(21f, 1.6f, 0.6f), new Vector3(33f, 2.6f, 0f)),
            ("c_campamento", new Vector3(22.4f, 1.6f, -18.4f), new Vector3(28f, 1.3f, -12f)),
            ("d_barrio", new Vector3(-22.4f, 1.6f, 22.2f), new Vector3(-16f, 2f, 27f)),
            ("e_azotea", new Vector3(18.6f, 5.05f, 27f), new Vector3(-8f, 3f, 8f)),
            ("f_salida", new Vector3(31.4f, 1.6f, 31.6f), new Vector3(20f, 1.6f, 22f))
        }, new Vector3(1.2f, 2.3f, -7.2f), new Vector3(5.6f, 2.9f, 5f), 62f);
    }
}
