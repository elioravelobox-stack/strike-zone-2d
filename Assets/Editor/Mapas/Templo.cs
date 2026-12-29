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
    /// Mapa "Templo en la selva": una pirámide baja con túnel y santuario en el centro, casas en ruinas, un jardín de
    /// columnas, estanques y árboles que se comen las piedras. Es igual girado media vuelta, para que nadie salga ganando
    /// por el sitio donde empieza.
    /// </summary>
    public static class Templo
    {
        const float Mitad = 33f;
        // La muralla vieja, ya con brechas, que separa la plaza de las afueras.
        const float Vieja = 23f;

        // Dónde empieza cada uno. Los que van seguidos salen en lados contrarios, y ninguno ve a otro.
        static readonly Vector3[] Sitios = new[] { (-22.4f, 26.4f), (-30.8f, 0f), (18.4f, 31.2f), (-8f, 31.2f), (20.8f, 19.2f) }
            .SelectMany(s => new[] { new Vector3(s.Item1, 0f, s.Item2), new Vector3(-s.Item1, 0f, -s.Item2) }).ToArray();
        // Hacia dónde mira el primero de cada pareja: por donde tiene campo libre, no contra un muro.
        static readonly float[] Miradas = { 60f, 90f, 225f, 225f, 150f };
        static readonly Vector3 Sol = new Vector3(0.52f, 0.6f, 0.42f).normalized;

        [MenuItem("LightWars/Mapas/Construir el templo")]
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

        static readonly List<(Vector3 centro, float radio)> copas = new();

        static void Hacer(float calidad)
        {
            var obra = new Obra(4)
            {
                sol = Sol, colorSol = new Color(2.15f, 1.6f, 0.98f), cieloAlto = new Color(0.46f, 0.6f, 0.72f),
                cieloBajo = new Color(0.62f, 0.5f, 0.34f), suelo = new Color(0.36f, 0.35f, 0.24f), copas = PasaElSol, limite = Mitad,
                acabado = material => material switch { "losa" => (1f, 0.5f, 0f), "suelo" => (1.1f, 0.12f, 0f), "corteza" => (1.2f, 0.12f, 0f), _ => (1.15f, 0.3f, 0f) },
                // Polen al sol.
                aire = new AireDelMapa { cuantas = 260, color = new Color(1f, 0.92f, 0.6f, 0.55f), caja = new Vector3(15f, 7f, 15f), viento = new Vector3(0.12f, 0.05f, 0.08f), forma = new Vector4(0.014f, 0.014f, 0.35f, 0.7f), bajoTecho = 0.35f }
            };
            copas.Clear();
            Arboles(obra);
            Suelo(obra);
            Piramide(obra);
            Obra.DosVeces(giro =>
            {
                Casa(obra, giro);
                Jardin(obra, giro);
                Estanque(obra, giro);
                Resguardos(obra, giro);
                Afueras(obra, giro);
            });
            Muralla(obra);
            Plantas(obra);
            Cielo(obra);
            obra.Terminar("templo", Plantilla, calidad);
        }

        static Mapa Plantilla()
        {
            var mapa = new GameObject("plantilla").AddComponent<Mapa>();
            mapa.Configurar(Sitios.Select((s, i) =>
                {
                    var inicio = new GameObject("Inicio " + (i + 1)).transform;
                    inicio.SetParent(mapa.transform, false);
                    inicio.SetPositionAndRotation(s, Quaternion.Euler(0f, Miradas[i / 2] + i % 2 * 180f, 0f));
                    return inicio;
                }).ToArray(), Sol, new Color(1.5f, 1.12f, 0.7f), new Color(0.42f, 0.5f, 0.56f), new Color(0.27f, 0.25f, 0.16f),
                new Color(0.6f, 0.68f, 0.64f), new Color(1f, 0.86f, 0.62f), 0.0095f, Mitad);
            return mapa;
        }

        // --- Suelo ------------------------------------------------------------------

        static void Suelo(Obra obra)
        {
            float Losas(Vector3 p)
            {
                // La plaza del templo y los caminos hacia cada esquina, comidos por la hierba.
                var plaza = Mathf.Max(Mathf.Abs(p.x) - 11.5f, Mathf.Abs(p.z) - 14f);
                var norte = Mathf.Max(Mathf.Abs(p.x) - 2.2f, 0f);
                var este = Mathf.Max(Mathf.Abs(p.z) - 1.8f, 0f);
                var casas = Mathf.Max(Mathf.Abs(Mathf.Abs(p.x) - 14.75f) - 3.6f, Mathf.Abs(Mathf.Abs(p.z) - 12.75f) - 3.6f);
                if (p.x * p.z < 0f)
                    casas = 9f;
                // El camino que da la vuelta por fuera de la muralla vieja.
                var vuelta = Mathf.Abs(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) - 26.4f) - 0.7f;
                var d = Mathf.Min(Mathf.Min(plaza, vuelta), Mathf.Min(casas, Mathf.Min(norte, este)));
                var roto = (Ruido(p * 0.42f + Vector3.one * 3f) - 0.5f) * 1.5f + (Ruido(p * 1.3f) - 0.5f) * 0.55f + (Ruido(p * 4.1f) - 0.5f) * 0.3f;
                return Mathf.Clamp01(0.62f - d * 0.45f + roto);
            }
            obra.Lamina("suelo", Vector3.zero, Vector3.right * 84f, Vector3.forward * 84f, Color.white, nu: 28, nv: 28, capa: Losas);
            obra.Choque(new Vector3(0f, -0.5f, 0f), new Vector3(84f, 1f, 84f), Quaternion.identity);
        }

        // --- Templo -----------------------------------------------------------------

        static void Piramide(Obra obra)
        {
            const float alto = 3f;
            const float tunel = 1.35f;
            var recto = Quaternion.identity;

            // Dos mitades con un túnel entre medias y una losa que hace de techo.
            foreach (var lado in new[] { -1f, 1f })
                obra.Bloque("muro", new Vector3(0f, alto / 2f, lado * (7f + tunel) / 2f), new Vector3(16f, alto, 7f - tunel), recto, 0.05f, 0.02f, corrida: false);
            for (var x = -8f; x < 7.9f; x += 2f)
                obra.Bloque("roca", new Vector3(x + 1f, 2.68f, 0f), new Vector3(1.98f, 0.62f, tunel * 2f + 0.3f), recto, 0.05f, 0.1f, conBase: true);
            obra.Lamina("losa", new Vector3(0f, alto + 0.012f, 0f), Vector3.right * 15.9f, Vector3.forward * 13.9f, new Color(1.05f, 1f, 0.92f), 0.02f, 4, 4);

            // Zócalo y cornisa de piedras sueltas alrededor.
            Obra.DosVeces(g =>
            {
                Hilera(obra, g * new Vector3(-8f, 0f, 7f), g * new Vector3(-2.9f, 0f, 7f), 0f, 0.5f, 0.3f, 0.12f);
                Hilera(obra, g * new Vector3(2.9f, 0f, 7f), g * new Vector3(8f, 0f, 7f), 0f, 0.5f, 0.3f, 0.12f);
                Hilera(obra, g * new Vector3(8f, 0f, 7f), g * new Vector3(8f, 0f, tunel + 0.1f), 0f, 0.5f, 0.3f, 0.12f);
                Hilera(obra, g * new Vector3(8f, 0f, -tunel - 0.1f), g * new Vector3(8f, 0f, -7f), 0f, 0.5f, 0.3f, 0.12f);
                Hilera(obra, g * new Vector3(-8f, 0f, 7f), g * new Vector3(8f, 0f, 7f), alto - 0.34f, 0.36f, 0.22f, 0.16f);
                Hilera(obra, g * new Vector3(8f, 0f, 7f), g * new Vector3(8f, 0f, -7f), alto - 0.34f, 0.36f, 0.22f, 0.16f);
                // Franja tallada a media altura.
                Hilera(obra, g * new Vector3(-7.6f, 0f, 7f), g * new Vector3(-3.1f, 0f, 7f), 1.55f, 0.34f, 0.07f, 0f, "arenisca");
                Hilera(obra, g * new Vector3(3.1f, 0f, 7f), g * new Vector3(7.6f, 0f, 7f), 1.55f, 0.34f, 0.07f, 0f, "arenisca");
                // Pretil de la terraza, con huecos para asomarse.
                foreach (var (x, largo) in new[] { (3.6f, 1.5f), (6.6f, 2.2f), (-3.7f, 1.3f), (-6.9f, 1.7f) })
                    obra.Bloque("arenisca", g * new Vector3(x, alto + 0.42f, 6.72f), new Vector3(largo, 0.84f, 0.42f), g * Quaternion.Euler(0f, obra.Azar(-1.5f, 1.5f), 0f), 0.05f, 0.1f);
                foreach (var (z, largo) in new[] { (5.4f, 2f), (-5.2f, 2.3f), (2.3f, 1f) })
                    obra.Bloque("arenisca", g * new Vector3(7.72f, alto + 0.42f, z), new Vector3(0.42f, 0.84f, largo), g, 0.05f, 0.1f);
                // Marco de la entrada del túnel.
                foreach (var lado in new[] { -1f, 1f })
                    obra.Bloque("arenisca", g * new Vector3(8.12f, 1.16f, lado * (tunel + 0.24f)), new Vector3(0.62f, 2.32f, 0.56f), g, 0.05f, 0.06f);
                obra.Bloque("arenisca", g * new Vector3(8.14f, 2.62f, 0f), new Vector3(0.7f, 0.6f, 4.2f), g * Quaternion.Euler(0f, 0f, 0f), 0.06f, 0.1f, conBase: true);
            });

            // Escaleras norte y sur, con pretiles y una cabeza de jaguar a cada lado.
            var jaguar = Jaguar();
            Obra.DosVeces(g =>
            {
                obra.Escalera("roca", g * new Vector3(0f, 0f, 12f), g * Vector3.back, 4.4f, alto, 5f, 0.04f);
                foreach (var lado in new[] { -1f, 1f })
                {
                    for (var k = 0; k < 5; k++)
                    {
                        var h = 0.6f * (k + 1) + 0.32f;
                        obra.Bloque("arenisca", g * new Vector3(lado * 2.55f, h / 2f, 11.5f - k), new Vector3(0.7f, h, 1.01f), g, 0.05f, 0.1f);
                    }
                    obra.Bloque("roca", g * new Vector3(lado * 2.62f, 0.28f, 13f), new Vector3(1.5f, 0.56f, 1.5f), g, 0.06f, 0.1f);
                    obra.Poner(jaguar, "roca", g * new Vector3(lado * 2.62f, 0.54f, 12.95f), g, 0.82f, 0.02f, true, tono: new Color(1.12f, 1.02f, 0.86f));
                }
            });

            // Segundo cuerpo y santuario.
            obra.Bloque("muro", new Vector3(0f, alto + 0.8f, 0f), new Vector3(9f, 1.6f, 8f), recto, 0.05f, 0.04f, corrida: false);
            obra.Lamina("losa", new Vector3(0f, alto + 1.612f, 0f), Vector3.right * 8.9f, Vector3.forward * 7.9f, new Color(1.05f, 1f, 0.92f), 0.02f, 2, 2);
            Obra.DosVeces(g =>
            {
                Hilera(obra, g * new Vector3(-4.5f, 0f, 4f), g * new Vector3(4.5f, 0f, 4f), alto + 1.3f, 0.32f, 0.16f, 0.14f);
                Hilera(obra, g * new Vector3(4.5f, 0f, 4f), g * new Vector3(4.5f, 0f, 1.4f), alto + 1.3f, 0.32f, 0.16f, 0.14f);
                Hilera(obra, g * new Vector3(4.5f, 0f, -1.4f), g * new Vector3(4.5f, 0f, -4f), alto + 1.3f, 0.32f, 0.16f, 0.14f);
                obra.Escalera("roca", g * new Vector3(7.1f, alto, 0f), g * Vector3.left, 2.4f, 1.6f, 2.6f, 0.02f);
                foreach (var lado in new[] { -1f, 1f })
                for (var k = 0; k < 2; k++)
                    obra.Bloque("arenisca", g * new Vector3(6.45f - k * 1.3f, alto + 0.45f + k * 0.4f, lado * 1.4f), new Vector3(1.3f, 0.9f + k * 0.8f, 0.4f), g, 0.04f, 0.06f);
            });
            const float piso = alto + 1.6f;
            var pilares = new[] { (-3.3f, -2.9f, 2.9f), (3.3f, -2.9f, 2.9f), (-3.3f, 2.9f, 2.9f), (3.3f, 2.9f, 1.7f), (0f, 2.9f, 2.9f), (0f, -2.9f, 2.9f) };
            foreach (var (x, z, h) in pilares)
            {
                obra.Bloque("arenisca", new Vector3(x, piso + h / 2f, z), new Vector3(0.72f, h, 0.72f), Quaternion.Euler(0f, obra.Azar(-1.5f, 1.5f), 0f), 0.06f, 0f);
                obra.Bloque("roca", new Vector3(x, piso + 0.16f, z), new Vector3(1f, 0.32f, 1f), recto, 0.05f, 0.1f);
            }
            // Techo a medio caer.
            obra.Bloque("roca", new Vector3(-0.1f, piso + 3.1f, -2.9f), new Vector3(7.7f, 0.42f, 1f), recto, 0.06f, 0.2f, conBase: true);
            obra.Bloque("roca", new Vector3(-1.65f, piso + 3.1f, 2.9f), new Vector3(4.3f, 0.42f, 1f), recto, 0.06f, 0.2f, conBase: true);
            foreach (var (x, largo) in new[] { (-3f, 6.9f), (-1.85f, 6.8f), (-0.72f, 6.9f), (0.42f, 4.4f), (3.2f, 2.6f) })
                obra.Bloque("losa", new Vector3(x, piso + 3.42f, -(6.9f - largo) / 2f), new Vector3(1.12f, 0.24f, largo), Quaternion.Euler(0f, obra.Azar(-1f, 1f), 0f), 0.04f, 0.22f, conBase: true);
            obra.Bloque("losa", new Vector3(2.3f, piso + 0.22f, 1.2f), new Vector3(1.1f, 0.22f, 2.2f), Quaternion.Euler(8f, 28f, 14f), 0.04f, 0.14f, conBase: true);

            obra.Bloque("arenisca", new Vector3(0f, piso + 0.48f, -0.4f), new Vector3(2.1f, 0.96f, 1.1f), recto, 0.06f, 0f);
            obra.Bloque("roca", new Vector3(0f, piso + 1.02f, -0.4f), new Vector3(2.4f, 0.16f, 1.35f), recto, 0.04f, 0.06f, conBase: true);
            obra.Poner(jaguar, "roca", new Vector3(0f, piso + 1.08f, -0.45f), Quaternion.identity, 0.6f, -0.2f, false, tono: new Color(1.5f, 1.22f, 0.66f));

            var fuego = new Color(2.6f, 1.15f, 0.36f);
            foreach (var x in new[] { -4.6f, 4.6f })
                Brasero(obra, new Vector3(x, 0f, x > 0f ? 0.95f : -0.95f), fuego, 0.7f);
            Brasero(obra, new Vector3(-2.9f, piso, -1.7f), fuego, 0.75f);
            Brasero(obra, new Vector3(2.9f, piso, -1.7f), fuego, 0.75f);

            // El árbol que abraza la esquina del templo.
            var higuera = Higuera(obra);
            Obra.DosVeces(g => obra.Poner(higuera, "corteza", g * new Vector3(-7f, alto, 6.1f), g, 1f, 0.02f, false, vertical: true, tono: new Color(1.15f, 1.08f, 0.95f)));
            Obra.DosVeces(g => obra.Choque(g * new Vector3(-6.9f, alto + 1.5f, 6f), new Vector3(1.3f, 3f, 1.3f), Quaternion.identity));
        }

        // Fila de piedras pegadas a un muro que mira hacia la izquierda de quien va de "a" a "b".
        static void Hilera(Obra obra, Vector3 a, Vector3 b, float abajo, float alto, float sale, float musgo, string material = "roca")
        {
            var largo = Vector3.Distance(a, b);
            var eje = (b - a) / largo;
            var fuera = Vector3.Cross(eje, Vector3.up);
            var medio = (a + b) / 2f;
            if (Vector3.Dot(fuera, new Vector3(medio.x, 0f, medio.z)) < 0f)
                fuera = -fuera;
            var giro = Quaternion.LookRotation(fuera, Vector3.up);
            for (var x = 0f; x < largo - 0.05f;)
            {
                var w = obra.Azar(0.75f, 1.5f);
                if (x + w > largo - 0.5f)
                    w = largo - x;
                var salida = sale + obra.Azar(-0.025f, 0.025f);
                obra.Bloque(material, a + eje * (x + w / 2f) + fuera * (salida / 2f - 0.15f) + Vector3.up * (abajo + alto / 2f + obra.Azar(-0.012f, 0.012f)),
                    new Vector3(w - 0.015f, alto, salida + 0.3f), giro * Quaternion.Euler(0f, obra.Azar(-0.7f, 0.7f), 0f), 0.035f, musgo, choca: abajo < 0.1f, conBase: abajo > 0.1f);
                x += w;
            }
        }

        static readonly List<Vector3> llamas = new();

        static void Brasero(Obra obra, Vector3 pie, Color color, float alto)
        {
            obra.Bloque("arenisca", pie + Vector3.up * (alto / 2f), new Vector3(0.36f, alto, 0.36f), Quaternion.identity, 0.04f, 0f);
            obra.Bloque("roca", pie + Vector3.up * (alto + 0.09f), new Vector3(0.6f, 0.2f, 0.6f), Quaternion.Euler(0f, 45f, 0f), 0.06f, -0.2f, new Color(0.6f, 0.5f, 0.42f), choca: false, conBase: true);
            llamas.Add(pie + Vector3.up * (alto + 0.14f));
            obra.Antorcha(pie + Vector3.up * (alto + 0.55f), color, 8f);
        }

        // --- Alrededores ------------------------------------------------------------

        static void Casa(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float z) => g * new Vector3(x, 0f, z);
            obra.Muro("muro", P(11f, 9f), P(18.5f, 9f), 3f, 0.55f, 0.45f, 0.04f, (2.6f, 4.3f, 0f, 2.3f));
            obra.Muro("muro", P(11f, 9.27f), P(11f, 16.5f), 3f, 0.55f, 0.35f, 0.04f, (1f, 2.3f, 1f, 2f), (4.4f, 6.1f, 0f, 2.3f));
            obra.Muro("muro", P(11.27f, 16.5f), P(18.23f, 16.5f), 2.7f, 0.55f, 0.75f, 0.06f, (2.6f, 4f, 1f, 2f));
            obra.Muro("muro", P(18.5f, 9.27f), P(18.5f, 16.77f), 2.9f, 0.55f, 0.55f, 0.06f, (2.8f, 4.4f, 1f, 2.1f));
            // Lo que se cayó del techo.
            obra.Bloque("arenisca", P(16.6f, 11.4f) + Vector3.up * 0.42f, new Vector3(1.5f, 0.84f, 0.8f), g * Quaternion.Euler(0f, 24f, 0f), 0.05f, 0.08f);
            obra.Bloque("roca", P(13.6f, 14.4f) + Vector3.up * 0.3f, new Vector3(2.3f, 0.5f, 0.6f), g * Quaternion.Euler(0f, -32f, 9f), 0.05f, 0.16f);
            obra.Bloque("arenisca", P(17.2f, 15.3f) + Vector3.up * 0.55f, new Vector3(1.1f, 1.1f, 1.1f), g * Quaternion.Euler(0f, 8f, 0f), 0.05f, 0.04f);
            Brasero(obra, P(12.2f, 10.3f), new Color(2.4f, 1.05f, 0.34f), 0.7f);
        }

        static void Jardin(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float z) => g * new Vector3(x, 0f, z);
            foreach (var (x, z, h, rota) in new[]
                { (-18f, 10.4f, 4.2f, false), (-14f, 10.4f, 4.2f, false), (-10f, 10.4f, 2.1f, true), (-18f, 15.4f, 1.3f, true), (-14f, 15.4f, 4.2f, false), (-10f, 15.4f, 3.1f, true) })
                obra.Columna(P(x, z), h, 0.4f, rota, 0.04f);
            // Dos columnas siguen unidas por su viga; otra viga descansa en el suelo.
            obra.Bloque("arenisca", P(-16f, 10.4f) + Vector3.up * 4.44f, new Vector3(5.2f, 0.5f, 0.8f), g, 0.06f, 0.16f, conBase: true);
            obra.Bloque("arenisca", P(-15.6f, 13f) + Vector3.up * 0.4f, new Vector3(3.6f, 0.62f, 0.7f), g * Quaternion.Euler(0f, 21f, 5f), 0.06f, 0.14f);
            // Tambores caídos.
            var tumbada = g * Quaternion.Euler(0f, 38f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            for (var k = 0; k < 3; k++)
                obra.Tambor(P(-10.7f, 12.2f) + Vector3.up * 0.4f + tumbada * Vector3.up * (k * 0.82f), tumbada, 0.41f, 0.76f, 0.08f, true);
            obra.Choque(P(-10.7f, 12.2f) + Vector3.up * 0.4f + tumbada * Vector3.up * 1.2f, new Vector3(0.74f, 2.4f, 0.74f), tumbada);
        }

        static void Estanque(Obra obra, Quaternion g)
        {
            var centro = g * new Vector3(-17.2f, 0f, -3.6f);
            foreach (var (x, z, w, d) in new[] { (0f, 2.1f, 5.6f, 0.5f), (0f, -2.1f, 5.6f, 0.5f), (2.55f, 0f, 0.5f, 3.7f), (-2.55f, 0f, 0.5f, 3.7f) })
            {
                var piezas = Mathf.RoundToInt(Mathf.Max(w, d) / 1.25f);
                for (var k = 0; k < piezas; k++)
                {
                    var t = (k + 0.5f) / piezas - 0.5f;
                    var medida = w > d ? new Vector3(w / piezas - 0.015f, 0.55f, d) : new Vector3(w, 0.55f, d / piezas - 0.015f);
                    obra.Bloque("roca", centro + g * new Vector3(x + (w > d ? t * w : 0f), 0.27f + obra.Azar(-0.02f, 0.02f), z + (w > d ? 0f : t * d)), medida,
                        g * Quaternion.Euler(0f, obra.Azar(-1f, 1f), 0f), 0.05f, 0.12f);
                }
            }
            aguas.Add(centro + Vector3.up * 0.36f);
            obra.Choque(centro + Vector3.up * 0.1f, new Vector3(5.2f, 0.7f, 4.2f), Quaternion.identity);

            // Estela tallada delante de la boca del túnel: corta la vista de lado a lado.
            obra.Bloque("roca", g * new Vector3(-12.4f, 0.17f, 0f), new Vector3(1.3f, 0.34f, 2.5f), g, 0.05f, 0.12f);
            obra.Poner(Estela(), "arenisca", g * new Vector3(-12.4f, 0.32f, 0f), g * Quaternion.Euler(0f, -90f, 0f), 1f, -0.02f, true, tono: new Color(1.1f, 1.02f, 0.88f));
        }

        static readonly List<Vector3> aguas = new();

        static void Resguardos(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float z) => g * new Vector3(x, 0f, z);
            // Tapan la vista entre un sitio de inicio y el siguiente.
            obra.Muro("muro", P(9.6f, 22.4f), P(9.6f, 18.4f), 2.7f, 0.6f, 0.4f, 0.06f);
            obra.Muro("muro", P(-9.6f, 22.4f), P(-9.6f, 18.4f), 2.7f, 0.6f, 0.4f, 0.06f);
            // Muretes para cubrirse agachado... o para que te cubran medio cuerpo.
            obra.Muro("arenisca", P(-4.6f, 16.2f), P(-1.4f, 17.4f), 1.2f, 0.5f, 0.25f, 0.06f);
            obra.Muro("arenisca", P(5.2f, 15.4f), P(8f, 14.4f), 1.2f, 0.5f, 0.25f, 0.06f);
            obra.Muro("arenisca", P(-13.2f, 6.4f), P(-10.4f, 6.4f), 1.3f, 0.5f, 0.3f, 0.06f);
            obra.Muro("arenisca", P(12.6f, 4.6f), P(12.6f, 7.4f), 1.4f, 0.5f, 0.35f, 0.06f);
            obra.Muro("muro", P(21.9f, 8.2f), P(20.3f, 8.2f), 2.2f, 0.5f, 0.4f, 0.08f);
            foreach (var (x, y, z, lado, giro) in new[]
                { (-6.4f, 0f, 19.2f, 1.15f, 12f), (-5.4f, 0f, 19.6f, 0.9f, -20f), (6.2f, 0f, 19f, 1.2f, 33f), (15.6f, 0f, 19.6f, 1.15f, 8f),
                  (-19.6f, 0f, 13.2f, 1.1f, 15f), (-21.2f, 0f, 7.4f, 1.2f, -12f), (10.2f, 0f, 1.9f, 1.1f, 25f), (20.6f, 0f, 14.6f, 1.2f, -8f) })
                obra.Bloque("arenisca", P(x, z) + Vector3.up * (y + lado / 2f), Vector3.one * lado, g * Quaternion.Euler(0f, giro, 0f), 0.05f, 0.06f);
        }

        static void Muralla(Obra obra)
        {
            var esquinas = new[] { new Vector3(-Mitad, 0f, -Mitad), new Vector3(-Mitad, 0f, Mitad), new Vector3(Mitad, 0f, Mitad), new Vector3(Mitad, 0f, -Mitad) };
            for (var i = 0; i < 4; i++)
            {
                var (a, b) = (esquinas[i], esquinas[(i + 1) % 4]);
                obra.Muro("muro", a, b, 4.8f, 1f, 0.36f, 0.08f);
                // Por encima de las piedras no se puede salir.
                var medio = (a + b) / 2f;
                obra.Choque(medio + Vector3.up * 5f, Mathf.Abs(a.x - b.x) > 1f ? new Vector3(68f, 12f, 1f) : new Vector3(1f, 12f, 68f), Quaternion.identity);

                // De la muralla vieja quedan tramos: se pasa por las cuatro puertas y por las brechas de las esquinas.
                (a, b) = (a * (Vieja / Mitad), b * (Vieja / Mitad));
                var eje = (b - a).normalized;
                foreach (var (desde, hasta, alto) in new[] { (0.5f, 5.6f, 3.4f), (9.2f, 18.4f, 3.3f), (27.6f, 36.8f, 3.3f), (40.4f, 45.5f, 3.4f) })
                    obra.Muro("muro", a + eje * desde, a + eje * hasta, alto, 0.9f, 0.5f, 0.1f);
                var giro = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up));
                foreach (var x in new[] { 18.9f, 27.1f })
                {
                    obra.Bloque("arenisca", a + eje * x + Vector3.up * 2.1f, new Vector3(1.15f, 4.2f, 1.3f), giro, 0.06f, 0.05f);
                    obra.Bloque("roca", a + eje * x + Vector3.up * 0.2f, new Vector3(1.5f, 0.4f, 1.65f), giro, 0.05f, 0.12f, choca: false);
                }
                // A dos de las puertas les queda el dintel.
                if (i % 2 == 0)
                    continue;
                obra.Bloque("roca", a + eje * 23f + Vector3.up * 4.5f, new Vector3(9.7f, 0.66f, 1.25f), giro, 0.07f, 0.18f, conBase: true);
                obra.Bloque("arenisca", a + eje * 23f + Vector3.up * 5.1f, new Vector3(6.4f, 0.55f, 1f), giro, 0.06f, 0.14f, choca: false, conBase: true);
            }
        }

        // Lo que hay entre la muralla vieja y la selva: un mirador, un círculo de piedras, una ermita, un acueducto y otra casa.
        static void Afueras(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float z) => g * new Vector3(x, 0f, z);

            // Mirador en una esquina, con su escalera y medio techo.
            const float alto = 2.75f;
            var torre = P(28.2f, 28.2f);
            obra.Bloque("muro", torre + Vector3.up * (alto / 2f), new Vector3(5f, alto, 5f), g, 0.05f, 0.04f, corrida: false);
            obra.Lamina("losa", torre + Vector3.up * (alto + 0.012f), g * Vector3.right * 4.9f, g * Vector3.forward * 4.9f, new Color(1.05f, 1f, 0.92f), 0.03f, 2, 2);
            Vector3 T(float x, float y, float z) => torre + g * new Vector3(x, y, z);
            foreach (var (x, z, a, b) in new[] { (0f, 2.52f, 5.3f, 0.3f), (2.52f, 0f, 0.3f, 5.3f), (0f, -2.52f, 5.3f, 0.3f) })
                obra.Bloque("roca", T(x, alto - 0.16f, z), new Vector3(a, 0.36f, b), g, 0.05f, 0.14f, choca: false, conBase: true);
            obra.Escalera("roca", P(21.2f, 28.2f), g * Vector3.right, 2.3f, alto, 4.6f, 0.05f);
            foreach (var (x, z, a, b) in new[] { (0.9f, 2.28f, 2.6f, 0.4f), (-1.7f, 2.28f, 1.1f, 0.4f), (2.28f, 1.1f, 0.4f, 1.8f), (2.28f, -1.5f, 0.4f, 1.4f), (0.4f, -2.28f, 2f, 0.4f), (-1.9f, -2.28f, 0.9f, 0.4f) })
                obra.Bloque("arenisca", T(x, alto + 0.42f, z), new Vector3(a, 0.84f, b), g, 0.05f, 0.1f);
            foreach (var (x, z, h) in new[] { (2.05f, 2.05f, 2.5f), (-2.05f, 2.05f, 2.5f), (2.05f, -2.05f, 1.5f), (-2.05f, -2.05f, 2.5f) })
                obra.Columna(T(x, alto, z), h, 0.24f, h < 2f, 0.05f);
            obra.Bloque("roca", T(0f, alto + 2.66f, 2.05f), new Vector3(5f, 0.34f, 0.8f), g, 0.06f, 0.18f, choca: false, conBase: true);
            obra.Bloque("roca", T(-2.05f, alto + 2.66f, -0.1f), new Vector3(0.8f, 0.34f, 3.5f), g, 0.06f, 0.18f, choca: false, conBase: true);
            foreach (var (x, largo) in new[] { (-1.6f, 4.4f), (-0.4f, 3.1f) })
                obra.Bloque("losa", T(x, alto + 2.93f, 2.2f - largo / 2f), new Vector3(1.14f, 0.2f, largo), g * Quaternion.Euler(0f, obra.Azar(-1.5f, 1.5f), 0f), 0.04f, 0.2f, choca: false, conBase: true);
            Brasero(obra, T(1.2f, alto, 1.3f), new Color(2.5f, 1.1f, 0.35f), 0.6f);

            // Círculo de piedras en la otra, con el jaguar en medio.
            var circulo = P(-27.2f, 27.2f);
            for (var k = 0; k < 9; k++)
            {
                var vuelta = g * Quaternion.Euler(0f, k * 40f + 8f, 0f);
                var h = k % 4 == 1 ? 0.9f : obra.Azar(1.9f, 2.9f);
                obra.Bloque("roca", circulo + vuelta * new Vector3(0f, h / 2f - 0.05f, 3.7f), new Vector3(obra.Azar(0.85f, 1.15f), h, 0.6f), vuelta * Quaternion.Euler(obra.Azar(-5f, 5f), obra.Azar(-9f, 9f), obra.Azar(-4f, 4f)), 0.12f, 0.12f);
            }
            obra.Bloque("arenisca", circulo + Vector3.up * 0.2f, new Vector3(2.4f, 0.4f, 2.4f), g, 0.06f, 0.08f);
            obra.Bloque("arenisca", circulo + Vector3.up * 0.75f, new Vector3(1.4f, 0.8f, 1.4f), g * Quaternion.Euler(0f, 45f, 0f), 0.06f, 0.04f);
            obra.Poner(Jaguar(), "roca", circulo + Vector3.up * 1.12f, g * Quaternion.Euler(0f, 135f, 0f), 0.8f, 0f, true, tono: new Color(1.25f, 1.1f, 0.8f));
            foreach (var (x, z) in new[] { (-23.9f, 26.6f), (-26.6f, 23.9f) })
                Brasero(obra, P(x, z), new Color(2.3f, 1.05f, 0.34f), 0.6f);

            // Ermita en medio, con tres puertas.
            obra.Muro("muro", P(-4f, 26.4f), P(4f, 26.4f), 2.9f, 0.5f, 0.45f, 0.06f, (3.2f, 4.8f, 0f, 2.3f), (0.9f, 2f, 1f, 1.9f));
            obra.Muro("muro", P(4f, 30.4f), P(-4f, 30.4f), 2.8f, 0.5f, 0.6f, 0.08f, (2.2f, 3.6f, 1f, 2f));
            obra.Muro("muro", P(4f, 26.65f), P(4f, 30.15f), 2.9f, 0.5f, 0.4f, 0.06f, (1.1f, 2.5f, 0f, 2.3f));
            obra.Muro("muro", P(-4f, 30.15f), P(-4f, 26.65f), 2.7f, 0.5f, 0.6f, 0.06f, (1f, 2.4f, 0f, 2.3f));
            obra.Bloque("arenisca", P(2.4f, 29.4f) + Vector3.up * 0.45f, new Vector3(1.5f, 0.9f, 0.8f), g * Quaternion.Euler(0f, 14f, 0f), 0.06f, 0.06f);
            Brasero(obra, P(-3.1f, 27.3f), new Color(2.4f, 1.05f, 0.34f), 0.6f);

            // Muretes, estelas y tambores para ir de un sitio a otro a cubierto.
            obra.Muro("arenisca", P(8.4f, 26.2f), P(12.2f, 27.2f), 1.25f, 0.5f, 0.25f, 0.06f);
            obra.Muro("arenisca", P(-15.4f, 29.8f), P(-11.2f, 29.4f), 1.25f, 0.5f, 0.25f, 0.06f);
            obra.Muro("muro", P(14.6f, 32.4f), P(14.6f, 28.8f), 2.5f, 0.55f, 0.4f, 0.06f);
            obra.Muro("muro", P(-19.6f, 24f), P(-19.6f, 27.4f), 2.5f, 0.55f, 0.4f, 0.06f);
            foreach (var (x, z, gira) in new[] { (-9.6f, 26.2f, 20f), (10.6f, 30.6f, 160f) })
            {
                obra.Bloque("roca", P(x, z) + Vector3.up * 0.17f, new Vector3(1.5f, 0.34f, 1.1f), g * Quaternion.Euler(0f, gira, 0f), 0.05f, 0.12f);
                obra.Bloque("arenisca", P(x, z) + Vector3.up * 1.35f, new Vector3(1.1f, 2.3f, 0.5f), g * Quaternion.Euler(0f, gira, 0f), 0.09f, 0.04f);
            }
            var tumbada = g * Quaternion.Euler(0f, 72f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            for (var k = 0; k < 4; k++)
                obra.Tambor(P(-16.4f, 25.6f) + Vector3.up * 0.42f + tumbada * Vector3.up * (k * 0.84f), tumbada, 0.43f, 0.78f, 0.08f, true);
            obra.Choque(P(-16.4f, 25.6f) + Vector3.up * 0.42f + tumbada * Vector3.up * 1.6f, new Vector3(0.78f, 3.3f, 0.78f), tumbada);

            // Acueducto roto a lo largo del costado.
            var pilas = new[] { 3.4f, 7.9f, 12.4f, 16.9f, 21.4f };
            for (var k = 0; k < pilas.Length; k++)
            {
                var pie = P(28.6f, pilas[k]);
                var h = k == 2 ? 2.1f : 3.7f;
                obra.Bloque("roca", pie + Vector3.up * 0.22f, new Vector3(1.9f, 0.44f, 1.7f), g, 0.06f, 0.12f);
                obra.Bloque("muro", pie + Vector3.up * (h / 2f), new Vector3(1.4f, h, 1.2f), g, 0.06f, 0.06f, corrida: false);
                if (k == 2)
                    continue;
                obra.Bloque("roca", pie + Vector3.up * (h + 0.12f), new Vector3(1.75f, 0.28f, 1.6f), g, 0.05f, 0.14f, choca: false, conBase: true);
                if (k is 0 or 3)
                {
                    obra.Bloque("arenisca", P(28.6f, pilas[k] + 2.25f) + Vector3.up * (h + 0.56f), new Vector3(1.5f, 0.62f, 5.7f), g, 0.06f, 0.12f, choca: false, conBase: true);
                    foreach (var lado in new[] { -0.62f, 0.62f })
                        obra.Bloque("roca", P(28.6f + lado, pilas[k] + 2.25f) + Vector3.up * (h + 1.08f), new Vector3(0.28f, 0.44f, 5.5f), g, 0.05f, 0.2f, choca: false, conBase: true);
                }
            }
            obra.Bloque("arenisca", P(27.2f, 10.4f) + Vector3.up * 0.5f, new Vector3(1.4f, 0.7f, 3.4f), g * Quaternion.Euler(9f, 24f, 0f), 0.06f, 0.14f);
            obra.Bloque("arenisca", P(30.4f, 13.6f) + Vector3.up * 0.5f, new Vector3(1.3f, 1f, 1.2f), g * Quaternion.Euler(0f, 40f, 0f), 0.06f, 0.1f);
            obra.Muro("arenisca", P(25.4f, 5.4f), P(25.4f, 8.6f), 1.25f, 0.5f, 0.25f, 0.06f);
            obra.Muro("arenisca", P(31.6f, 6.6f), P(30f, 8.6f), 1.25f, 0.5f, 0.25f, 0.06f);

            // Otra casa al otro lado del costado, y un huerto con su murete.
            obra.Muro("muro", P(24.6f, -18.4f), P(31.6f, -18.4f), 2.9f, 0.55f, 0.45f, 0.05f, (2.6f, 4.3f, 0f, 2.3f));
            obra.Muro("muro", P(31.6f, -11.4f), P(24.6f, -11.4f), 2.9f, 0.55f, 0.55f, 0.05f, (1.2f, 2.6f, 1f, 2f), (4.2f, 5.9f, 0f, 2.3f));
            obra.Muro("muro", P(24.6f, -11.67f), P(24.6f, -18.13f), 2.9f, 0.55f, 0.4f, 0.05f, (2.2f, 3.9f, 0f, 2.3f));
            obra.Muro("muro", P(31.6f, -18.13f), P(31.6f, -11.67f), 2.8f, 0.55f, 0.6f, 0.05f, (2.4f, 4f, 1f, 2f));
            obra.Bloque("arenisca", P(29.9f, -13.2f) + Vector3.up * 0.5f, new Vector3(1.2f, 1f, 1.2f), g * Quaternion.Euler(0f, 18f, 0f), 0.05f, 0.05f);
            obra.Bloque("roca", P(27.4f, -15.6f) + Vector3.up * 0.3f, new Vector3(2.2f, 0.5f, 0.6f), g * Quaternion.Euler(0f, 50f, 8f), 0.05f, 0.16f);
            Brasero(obra, P(30.6f, -17.4f), new Color(2.4f, 1.05f, 0.34f), 0.7f);
            obra.Muro("arenisca", P(25.2f, -7.8f), P(28.6f, -7.2f), 1.25f, 0.5f, 0.25f, 0.06f);
            obra.Muro("arenisca", P(28.8f, -3.6f), P(31.8f, -4.4f), 1.35f, 0.5f, 0.3f, 0.06f);
            obra.Muro("arenisca", P(25.4f, -2.8f), P(25.4f, -5.2f), 1.25f, 0.5f, 0.25f, 0.06f);
            foreach (var (x, z, lado, giro) in new[] { (30.8f, -8.6f, 1.2f, 12f), (24.8f, 1f, 1.1f, -9f), (6.4f, 24.4f, 1.1f, 25f), (-6.6f, 24.6f, 1.2f, -14f), (17f, 25.2f, 1.2f, 8f), (-22.6f, 31.4f, 1.1f, 30f), (19.6f, 26f, 0.9f, 40f) })
                obra.Bloque("arenisca", P(x, z) + Vector3.up * (lado / 2f), Vector3.one * lado, g * Quaternion.Euler(0f, giro, 0f), 0.05f, 0.06f);
        }

        // --- Esculturas -------------------------------------------------------------

        static Obra.Molde Jaguar()
        {
            float Forma(Vector3 p)
            {
                var q = Doblar(p);
                var d = Bola(p - new Vector3(0f, 0.98f, 0f), new Vector3(0.74f, 0.66f, 0.68f));
                d = Unir(d, Caja(p - new Vector3(0f, 0.78f, 0.52f), new Vector3(0.44f, 0.3f, 0.42f), 0.16f), 0.16f);
                d = Unir(d, Bola(q - new Vector3(0.5f, 0.72f, 0.3f), new Vector3(0.3f, 0.3f, 0.36f)), 0.1f);
                // Boca abierta entre el hocico y la quijada.
                d = Unir(d, Caja(p - new Vector3(0f, 0.3f, 0.42f), new Vector3(0.38f, 0.12f, 0.42f), 0.08f), 0.06f);
                d = Quitar(d, Caja(p - new Vector3(0f, 0.5f, 0.86f), new Vector3(0.33f, 0.115f, 0.5f), 0.06f), 0.03f);
                d = Unir(d, Tubo(q, new Vector3(0.25f, 0.68f, 0.84f), new Vector3(0.24f, 0.42f, 0.88f), 0.065f, 0.018f), 0.015f);
                d = Unir(d, Tubo(q, new Vector3(0.18f, 0.36f, 0.76f), new Vector3(0.18f, 0.53f, 0.79f), 0.05f, 0.015f), 0.015f);
                d = Unir(d, Caja(p - new Vector3(0f, 0.41f, 0.62f), new Vector3(0.13f, 0.035f, 0.26f), 0.03f), 0.02f);
                // Nariz, ojos hundidos y cejas en espiral.
                d = Unir(d, Bola(p - new Vector3(0f, 1.02f, 0.93f), new Vector3(0.19f, 0.1f, 0.1f)), 0.04f);
                d = Quitar(d, Bola(q - new Vector3(0.33f, 1.17f, 0.64f), new Vector3(0.17f, 0.125f, 0.16f)), 0.03f);
                d = Unir(d, Bola(q - new Vector3(0.33f, 1.165f, 0.54f), new Vector3(0.105f, 0.1f, 0.09f)), 0.01f);
                d = Unir(d, Curva(q, Suave(8, new Vector3(0.1f, 1.18f, 0.76f), new Vector3(0.2f, 1.42f, 0.72f), new Vector3(0.52f, 1.42f, 0.52f), new Vector3(0.62f, 1.18f, 0.42f)), 0.065f, 0.04f, out _), 0.025f);
                var oreja = Bola(q - new Vector3(0.56f, 1.62f, -0.02f), new Vector3(0.2f, 0.27f, 0.12f));
                oreja = Quitar(oreja, Bola(q - new Vector3(0.56f, 1.62f, 0.12f), new Vector3(0.11f, 0.17f, 0.12f)), 0.02f);
                d = Unir(d, oreja, 0.05f);
                // Tocado con greca.
                var tocado = Caja(p - new Vector3(0f, 1.6f, 0.1f), new Vector3(0.4f, 0.15f, 0.46f), 0.05f);
                tocado = Quitar(tocado, Caja(new Vector3(Mathf.Abs(Mathf.Repeat(p.x + 0.13f, 0.26f) - 0.13f), p.y - 1.6f, p.z - 0.58f), new Vector3(0.055f, 0.075f, 0.06f), 0.01f), 0.01f);
                d = Unir(d, tocado, 0.03f);
                // Discos en las mejillas.
                var mejilla = Girar(q - new Vector3(0.71f, 0.8f, 0.2f), 0f, 0f, 90f);
                d = Unir(d, Aro(mejilla, 0.15f, 0.035f), 0.02f);
                d = Unir(d, Caja(p - new Vector3(0f, 0.12f, 0.02f), new Vector3(0.74f, 0.14f, 0.66f), 0.05f), 0.05f);
                return d + (Ruido(p * 7f) - 0.5f) * 0.022f + (Ruido(p * 19f) - 0.5f) * 0.012f;
            }
            return Obra.Esculpir(Forma, new Vector3(-1.05f, -0.1f, -0.95f), new Vector3(1.05f, 2.1f, 1.25f), 0.022f, 2600);
        }

        static Obra.Molde estela;

        static Obra.Molde Estela()
        {
            float Forma(Vector3 p)
            {
                var q = Doblar(p);
                var alto = 1.35f - Mathf.Max(0f, Mathf.Abs(p.x) - 0.25f) * 0.35f;
                var d = Caja(p - new Vector3(0f, 1.3f, 0f), new Vector3(0.88f, alto, 0.24f), 0.06f);
                // El mismo dibujo por delante y por detrás.
                var z = Mathf.Abs(p.z);
                var cara = new Vector3(q.x, p.y, z);
                var hueco = Caja(cara - new Vector3(0f, 1.42f, 0.27f), new Vector3(0.68f, 0.98f, 0.075f), 0.02f);
                d = Quitar(d, hueco, 0.012f);
                float Talla(float forma2, float sale) => Mathf.Max(forma2, z - sale);
                var disco = new Vector2(cara.x, cara.y - 1.72f).magnitude;
                var rayos = Mathf.Cos(Mathf.Atan2(cara.y - 1.72f, cara.x) * 12f) * 0.045f;
                d = Mathf.Min(d, Talla(disco - 0.54f - rayos, 0.235f));
                d = Mathf.Min(d, Talla(disco - 0.4f, 0.262f));
                d = Quitar(d, Mathf.Max(new Vector2(cara.x - 0.16f, (cara.y - 1.8f) * 1.7f).magnitude - 0.085f, 0.22f - z), 0.01f);
                d = Quitar(d, Mathf.Max(Mathf.Max(cara.x - 0.17f, Mathf.Abs(cara.y - 1.52f) - 0.045f), 0.22f - z), 0.01f);
                d = Mathf.Min(d, Talla(Mathf.Max(cara.x - 0.035f, Mathf.Abs(cara.y - 1.7f) - 0.1f), 0.285f));
                // Greca escalonada debajo.
                var banda = Mathf.Repeat(cara.x + 0.14f, 0.28f) - 0.14f;
                var escalon = Mathf.Floor((cara.y - 0.55f) / 0.09f) * 0.045f;
                d = Mathf.Min(d, Talla(Mathf.Max(Mathf.Abs(banda) - 0.125f + escalon, Mathf.Max(0.55f - cara.y, cara.y - 0.82f)), 0.245f));
                d = Mathf.Min(d, Talla(Mathf.Max(cara.x - 0.66f, Mathf.Abs(cara.y - 1.03f) - 0.03f), 0.245f));
                return d + (Ruido(p * 6f) - 0.5f) * 0.025f + (Ruido(p * 17f) - 0.5f) * 0.01f;
            }
            return estela ??= Obra.Esculpir(Forma, new Vector3(-1f, -0.12f, -0.36f), new Vector3(1f, 2.76f, 0.36f), 0.02f, 2600);
        }

        // Higuera estranguladora: el origen es la esquina de la terraza y las raíces bajan tres metros por sus dos paredes.
        static Obra.Molde Higuera(Obra obra)
        {
            var raices = new List<(Vector3[] puntos, float a, float b)>();
            // Pared de fuera en x = -1 y en z = 0,9.
            for (var i = 0; i < 9; i++)
            {
                var porX = i % 2 == 0;
                var corre = -1.9f + i * 0.42f + obra.Azar(-0.12f, 0.12f);
                var ancho = obra.Azar(0.1f, 0.2f);
                Vector3 L(float fuera, float y, float largo) => porX ? new Vector3(-1f - fuera, y, 0.55f - Mathf.Abs(largo)) : new Vector3(-0.65f + Mathf.Abs(largo), y, 0.9f + fuera);
                raices.Add((Suave(12, new Vector3(0f, 0.9f, 0f), L(-0.5f, 0.55f, corre * 0.3f), L(0.32f, 0.35f, corre * 0.55f), L(0.12f, -0.9f, corre * 0.8f + obra.Azar(-0.3f, 0.3f)),
                    L(0.1f, -1.9f, corre + obra.Azar(-0.3f, 0.3f)), L(0.12f, -2.7f, corre * 1.15f), L(0.75f, -3.12f, corre * 1.35f)), ancho * 1.15f, ancho * 0.5f));
            }
            float Forma(Vector3 p)
            {
                var d = Tubo(p, new Vector3(0f, 0.1f, 0f), new Vector3(0.35f, 5.6f, -0.3f), 0.62f, 0.4f);
                d = Unir(d, Tubo(p, new Vector3(0.25f, 3.6f, -0.2f), new Vector3(-1.5f, 6.1f, 0.9f), 0.3f, 0.16f), 0.25f);
                d = Unir(d, Tubo(p, new Vector3(0.3f, 3.2f, -0.2f), new Vector3(1.9f, 5.8f, 0.5f), 0.27f, 0.15f), 0.25f);
                foreach (var (puntos, a, b) in raices)
                    d = Unir(d, Curva(p, puntos, a, b, out _), 0.14f);
                var vuelta = Mathf.Atan2(p.z, p.x);
                return d + Mathf.Sin(vuelta * 9f + p.y * 1.4f) * 0.02f + (Ruido(p * 4f) - 0.5f) * 0.07f;
            }
            return Obra.Esculpir(Forma, new Vector3(-2.9f, -3.15f, -2.4f), new Vector3(2.4f, 6.2f, 2.6f), 0.05f, 3800);
        }

        static Obra.Molde Ceiba(int semilla)
        {
            float Forma(Vector3 p)
            {
                var d = Tubo(p, Vector3.zero, new Vector3(0.3f, 9f, 0.2f), 0.6f, 0.42f);
                for (var i = 0; i < 7; i++)
                {
                    var g = (i + Mathf.Sin(i * 3.3f + semilla) * 0.25f) * Mathf.PI * 2f / 7f;
                    var (eje, lado) = (new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)), new Vector3(-Mathf.Sin(g), 0f, Mathf.Cos(g)));
                    var (r, t) = (Vector3.Dot(p, eje), Vector3.Dot(p, lado) + Mathf.Sin(Vector3.Dot(p, eje) * 2.2f + i) * 0.1f);
                    var largo = 1.9f + 0.55f * Mathf.Sin(i * 1.7f + semilla);
                    // Aletas que salen del tronco y bajan en curva hasta el suelo.
                    var perfil = r - 0.35f - largo * Mathf.Exp(-Mathf.Max(p.y, 0f) * 1.15f);
                    var aleta = Mathf.Max(Mathf.Abs(t) - 0.075f - 0.05f * Mathf.Exp(-r), Mathf.Max(perfil * 0.55f, -r));
                    d = Unir(d, aleta, 0.2f);
                }
                foreach (var (y, g) in new[] { (6.2f, 0.4f), (6.8f, 2.5f), (7.4f, 4.4f) })
                    d = Unir(d, Tubo(p, new Vector3(0.2f, y, 0.15f), new Vector3(Mathf.Cos(g) * 2.8f, y + 2.3f, Mathf.Sin(g) * 2.8f), 0.26f, 0.12f), 0.2f);
                return d + (Ruido(new Vector3(p.x * 6f, p.y * 1.6f, p.z * 6f)) - 0.5f) * 0.08f;
            }
            return Obra.Esculpir(Forma, new Vector3(-3.1f, -0.15f, -3.1f), new Vector3(3.1f, 9.7f, 3.1f), 0.06f, 2600);
        }

        static Obra.Molde Roca(int semilla)
        {
            var corrido = Vector3.one * semilla * 13.7f;
            float Forma(Vector3 p)
            {
                var d = Bola(p, new Vector3(0.8f, 0.6f, 0.7f));
                // Planos cortados al azar, como piedra partida.
                var dado = new System.Random(semilla);
                for (var i = 0; i < 9; i++)
                {
                    var n = new Vector3((float)dado.NextDouble() - 0.5f, (float)dado.NextDouble() - 0.35f, (float)dado.NextDouble() - 0.5f).normalized;
                    d = Cruzar(d, Vector3.Dot(p, n) - 0.42f - (float)dado.NextDouble() * 0.12f, 0.05f);
                }
                return d + (Ruido(p * 2.6f + corrido) - 0.5f) * 0.16f + (Ruido(p * 7f + corrido) - 0.5f) * 0.05f;
            }
            return Obra.Esculpir(Forma, Vector3.one * -1.05f, Vector3.one * 1.05f, 0.04f, 260);
        }

        // --- Selva ------------------------------------------------------------------

        static void Arboles(Obra obra)
        {
            var ceiba = Ceiba(1);
            Obra.DosVeces(g =>
            {
                var lugar = g * new Vector3(-16.2f, 0f, 3.6f);
                obra.Poner(ceiba, "corteza", lugar, g, 1f, 0.03f, false, vertical: true, tono: new Color(1.1f, 1.05f, 0.95f));
                obra.ChoqueDeTronco(lugar + Vector3.up * 2f, 1f, 6f);
                Copa(obra, lugar + new Vector3(0.3f, 9.9f, 0.2f), 5.6f, 24);
                Copa(obra, g * new Vector3(-6.7f, 9.6f, 5.6f), 3.9f, 18);
                // Otra al borde del acueducto, que da sombra al costado.
                var fuera = g * new Vector3(29.6f, 0f, -22.6f);
                obra.Poner(ceiba, "corteza", fuera, g * Quaternion.Euler(0f, 130f, 0f), 0.9f, 0.03f, false, vertical: true, tono: new Color(1.1f, 1.05f, 0.95f));
                obra.ChoqueDeTronco(fuera + Vector3.up * 2f, 0.9f, 6f);
                Copa(obra, fuera + new Vector3(-0.2f, 9f, 0.3f), 5f, 20);
            });

            // Árboles de fuera, que asoman por encima de la muralla.
            var troncos = new[] { Ceiba(2), Ceiba(5) };
            for (var i = 0; i < 36; i++)
            {
                var (t, lado) = ((i + 0.5f) / 36f * 4f, Mitad + 3.2f + obra.Azar(-1f, 1.6f));
                var borde = (t % 1f - 0.5f) * 72f;
                var lugar = ((int)t % 4) switch
                {
                    0 => new Vector3(borde, 0f, -lado), 1 => new Vector3(lado, 0f, borde), 2 => new Vector3(-borde, 0f, lado), _ => new Vector3(-lado, 0f, -borde)
                };
                if (i % 3 == 0)
                    obra.Poner(troncos[i / 3 % 2], "corteza", lugar, Quaternion.Euler(0f, obra.Azar(0f, 360f), 0f), obra.Azar(0.85f, 1.15f), 0.05f, false, vertical: true);
                Copa(obra, lugar + new Vector3(obra.Azar(-1f, 1f), obra.Azar(7.4f, 11.5f), obra.Azar(-1f, 1f)), obra.Azar(3.4f, 4.8f), 13);
            }
        }

        static void Copa(Obra obra, Vector3 centro, float radio, int ramas)
        {
            copas.Add((centro, radio));
            for (var i = 0; i < ramas; i++)
            {
                // Racimos repartidos como la cáscara de una bola achatada: hay hojas se mire desde donde se mire.
                var (alto, g) = (Mathf.Lerp(-0.62f, 0.95f, (i + 0.5f) / ramas), i * 2.4f + obra.Azar(-0.25f, 0.25f));
                var r = Mathf.Sqrt(1f - alto * alto);
                var fuera = new Vector3(Mathf.Cos(g) * r, alto, Mathf.Sin(g) * r);
                var lugar = centro + Vector3.Scale(fuera, new Vector3(0.62f, 0.4f, 0.62f)) * (radio * obra.Azar(0.88f, 1.1f));
                var lado = radio * obra.Azar(0.95f, 1.2f);
                var giro = Quaternion.LookRotation(-(fuera + new Vector3(obra.Azar(-0.4f, 0.4f), obra.Azar(-0.3f, 0.3f), obra.Azar(-0.4f, 0.4f)))) * Quaternion.Euler(0f, 0f, obra.Azar(0f, 360f));
                // Arriba da el sol; por dentro y por debajo queda en sombra.
                obra.Hoja(i % 2 == 0 ? TexturasMapa.Copa : TexturasMapa.Copa2, lugar - giro * Vector3.up * lado / 2f, giro, lado, lado, 2, obra.Azar(15f, 40f),
                    new Color(1f, 1f, 0.92f) * (Mathf.Lerp(0.62f, 1.3f, Mathf.InverseLerp(-0.6f, 0.9f, alto)) * obra.Azar(0.88f, 1.1f)));
            }
        }

        // Manchas de luz entre las hojas.
        static float PasaElSol(Vector3 p)
        {
            var pasa = 1f;
            foreach (var (centro, radio) in copas)
            {
                if (centro.y < p.y + 0.5f)
                    continue;
                var q = p + Sol * ((centro.y - p.y) / Sol.y);
                var d = new Vector2(q.x - centro.x, q.z - centro.z).magnitude / radio;
                if (d > 1.15f)
                    continue;
                var denso = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.15f, 0.55f, d));
                var claros = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.66f, Ruido(q * 0.95f) * 0.65f + Ruido(q * 2.3f) * 0.35f));
                pasa *= Mathf.Lerp(1f, claros, denso * 0.93f);
            }
            return pasa;
        }

        static void Plantas(Obra obra)
        {
            var rocas = Enumerable.Range(1, 3).Select(Roca).ToArray();
            for (var i = 0; i < 100; i++)
            {
                var (x, z) = (obra.Azar(-32f, 32f), obra.Azar(-32f, 32f));
                var enBorde = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) is > 29.8f or > 19.8f and < 22f;
                if (obra.Ocupado(x, z, 0.5f) || !enBorde && i % 3 != 0 || Mathf.Abs(x) < 3f || Mathf.Abs(z) < 2.4f || EnInicio(x, z, 2.2f))
                    continue;
                var t = enBorde ? obra.Azar(0.5f, 1.35f) : obra.Azar(0.25f, 0.55f);
                obra.Poner(rocas[i % 3], "roca", new Vector3(x, t * 0.18f, z), Quaternion.Euler(obra.Azar(-12f, 12f), obra.Azar(0f, 360f), obra.Azar(-12f, 12f)), t, 0.06f, t > 0.5f);
            }

            // Las plantas crecen junto a las piedras y lejos de los caminos.
            var puestas = 0;
            for (var i = 0; i < 9000 && puestas < 820; i++)
            {
                var (x, z) = (obra.Azar(-32.2f, 32.2f), obra.Azar(-32.2f, 32.2f));
                var enTunel = Mathf.Abs(x) < 9.5f && Mathf.Abs(z) < 1.6f;
                if (obra.Ocupado(x, z, 0.22f) || EnInicio(x, z, 1.4f) || enTunel)
                    continue;
                var junto = obra.Ocupado(x, z, 0.95f);
                var monte = Ruido(new Vector3(x * 0.3f, 4f, z * 0.3f));
                var plaza = Mathf.Abs(x) < 11f && Mathf.Abs(z) < 14f || Mathf.Abs(x) < 2.4f || Mathf.Abs(z) < 1.9f;
                if (!junto && (plaza || monte < 0.52f) && obra.Azar(0f, 1f) > 0.05f)
                    continue;
                puestas++;
                var (pie, giro) = (new Vector3(x, -0.03f, z), Quaternion.Euler(0f, obra.Azar(0f, 360f), 0f));
                var tono = new Color(obra.Azar(0.85f, 1.15f), obra.Azar(0.9f, 1.1f), 0.95f);
                var tipo = obra.Azar(0f, 1f);
                if (tipo < 0.55f)
                    Cruz(obra, TexturasMapa.Hierba, pie, giro, obra.Azar(0.7f, 1.25f), obra.Azar(0.4f, 0.85f), 2, tono);
                else if (tipo < 0.8f)
                {
                    var hojas = 9;
                    var t = obra.Azar(0.65f, 1.15f);
                    for (var k = 0; k < hojas; k++)
                        obra.Hoja(TexturasMapa.Helecho, pie, giro * Quaternion.Euler(0f, k * 360f / hojas + obra.Azar(-14f, 14f), 0f) * Quaternion.Euler(k % 3 * 11f + 12f, 0f, 0f), 0.34f * t, 1.15f * t, 3, obra.Azar(60f, 95f), tono * obra.Azar(0.8f, 1.05f));
                }
                else if (tipo < 0.93f || !junto)
                    Cruz(obra, TexturasMapa.Arbusto, pie, giro, obra.Azar(1.1f, 1.7f), obra.Azar(1.1f, 1.6f), 3, tono);
                else
                    for (var k = 0; k < 7; k++)
                        obra.Hoja(TexturasMapa.Platano, pie, giro * Quaternion.Euler(0f, k * 137f, 0f) * Quaternion.Euler(obra.Azar(8f, 24f), 0f, 0f), 0.62f, obra.Azar(1.9f, 2.8f), 3, obra.Azar(50f, 85f), tono);
            }

            // Lianas en el templo, la muralla y las casas.
            foreach (var (lugar, mira) in Colgadas(obra))
            {
                // Cuelgan del borde de arriba. En un muro roto manda el punto más bajo de todo su ancho, para que no asomen.
                var ancho = obra.Azar(0.9f, 1.5f);
                var alLado = Vector3.Cross(Vector3.up, mira) * (ancho / 2f);
                var cima = Enumerable.Range(-2, 5).Min(k => obra.Cima(lugar - mira * 0.17f + alLado * (k / 2f)));
                if (cima < 1.2f)
                    continue;
                var largo = Mathf.Min(obra.Azar(1.5f, 2.6f), cima * 0.85f);
                obra.Hoja(obra.Azar(0f, 1f) < 0.78f ? TexturasMapa.Liana : TexturasMapa.Raices, new Vector3(lugar.x, cima - largo + 0.03f, lugar.z),
                    Quaternion.LookRotation(-mira) * Quaternion.Euler(-3f, 0f, 0f), ancho, largo, 1, 0f, Color.white * obra.Azar(0.8f, 1.1f));
            }

            // Selva cerrada detrás de la muralla.
            for (var fila = 0; fila < 2; fila++)
            for (var lado = 0; lado < 4; lado++)
            for (var k = 0; k < 7; k++)
            {
                var giro = Quaternion.Euler(0f, lado * 90f, 0f);
                obra.Hoja(TexturasMapa.Selva, giro * new Vector3((k - 3f) * 13f + fila * 6f, 1f, Mitad + 5f + fila * 4f), giro, 13.4f, 8.5f + fila * 3.5f, 1, 0f, Color.white * (0.62f - fila * 0.14f));
            }
        }

        static bool EnInicio(float x, float z, float margen) =>
            Sitios.Any(s => new Vector2(x - s.x, z - s.z).magnitude < margen);

        static void Cruz(Obra obra, Rect sitio, Vector3 pie, Quaternion giro, float ancho, float alto, int laminas, Color tono)
        {
            for (var k = 0; k < laminas; k++)
                obra.Hoja(sitio, pie, giro * Quaternion.Euler(0f, k * 180f / laminas, 0f), ancho, alto, 1, 0f, tono);
        }

        // Un punto a ras de cada pared y hacia dónde mira la pared.
        static IEnumerable<(Vector3 lugar, Vector3 mira)> Colgadas(Obra obra)
        {
            foreach (var signo in new[] { 1f, -1f })
            {
                foreach (var x in new[] { -6.3f, -4.2f, 4.6f, 6.9f })
                    yield return (new Vector3(x * signo + obra.Azar(-0.4f, 0.4f), 0f, 7.27f * signo), Vector3.forward * signo);
                foreach (var z in new[] { 5.4f, 3.2f, -2.6f, -4.9f })
                    yield return (new Vector3(8.27f * signo, 0f, z * signo), Vector3.right * signo);
                foreach (var z in new[] { 3.2f, -3f })
                    yield return (new Vector3(4.72f * signo, 0f, z * signo), Vector3.right * signo);
            }
            for (var i = 0; i < 96; i++)
            {
                // Por dentro de la muralla y por las dos caras de la vieja.
                var (t, giro, cual) = (obra.Azar(-1f, 1f), Quaternion.Euler(0f, i % 4 * 90f, 0f), i / 4 % 4);
                yield return cual switch
                {
                    0 => (giro * new Vector3(t * 21f, 0f, Vieja - 0.51f), giro * Vector3.back),
                    1 => (giro * new Vector3(t * 21f, 0f, Vieja + 0.51f), giro * Vector3.forward),
                    _ => (giro * new Vector3(t * 31f, 0f, Mitad - 0.56f), giro * Vector3.back)
                };
            }
            foreach (var signo in new[] { 1f, -1f })
            foreach (var (x, z, mira) in new[] { (12f, 8.68f, Vector3.back), (17f, 8.68f, Vector3.back), (10.68f, 13f, Vector3.left), (18.82f, 11f, Vector3.right), (15.5f, 16.82f, Vector3.forward) })
                yield return (new Vector3(x, 0f, z) * signo, mira * signo);
        }

        // --- Cielo, agua y fuego --------------------------------------------------------

        static void Cielo(Obra obra)
        {
            obra.Cupula("cielo.jpg");

            obra.Extra(Laminas("agua", aguas, 0f), "LightWars/MapaAgua", m =>
            {
                m.SetColor("_Fondo", new Color(0.07f, 0.19f, 0.16f));
                m.SetColor("_Reflejo", new Color(0.62f, 0.8f, 0.82f));
            });
            obra.Extra(Laminas("fuego", llamas, 1f), "LightWars/MapaFuego", m => m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + "fuego.png")));
            aguas.Clear();
            llamas.Clear();
        }

        // El fuego guarda sus cuatro esquinas en el mismo punto: MapaFuego.shader las separa mirando a la cámara.
        internal static Mesh Laminas(string nombre, List<Vector3> lugares, float juntas)
        {
            var esquinas = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            var malla = new Mesh
            {
                name = nombre,
                vertices = lugares.SelectMany(l => esquinas.Select(e => l + new Vector3((e.x - 0.5f) * 4.7f, 0f, (e.y - 0.5f) * 3.8f) * (1f - juntas))).ToArray(),
                uv = lugares.SelectMany(_ => esquinas).ToArray(),
                triangles = lugares.SelectMany((_, i) => new[] { 0, 3, 2, 0, 2, 1 }.Select(t => i * 4 + t)).ToArray()
            };
            var caja = malla.bounds;
            caja.Expand(2f);
            malla.bounds = caja;
            return malla;
        }

        // --- Fotos de prueba ------------------------------------------------------------

        /// <summary>Vistas del mapa para revisarlo sin abrir el juego, y la foto de su tarjeta.</summary>
        public static void Fotos() => Obra.Fotos("templo", new[]
        {
            ("1_inicio", new Vector3(0f, 1.6f, 20.6f), new Vector3(0f, 2.4f, 0f)),
            ("2_esquina", new Vector3(-20.4f, 1.6f, -19.6f), new Vector3(0f, 2f, 0f)),
            ("3_terraza", new Vector3(5.8f, 4.6f, 5.4f), new Vector3(-20f, 0f, 14f)),
            ("4_tunel", new Vector3(-10.4f, 1.6f, 1.4f), new Vector3(8f, 1.4f, -0.6f)),
            ("5_casa", new Vector3(9f, 1.6f, 6.4f), new Vector3(16f, 1.4f, 14f)),
            ("6_jardin", new Vector3(-21f, 1.6f, 9f), new Vector3(-7f, 2.2f, 8f)),
            ("7_santuario", new Vector3(-0.6f, 6.2f, 5.2f), new Vector3(0.2f, 5.8f, 0f)),
            ("8_estanque", new Vector3(-20.6f, 1.6f, -7f), new Vector3(-10f, 1f, 1f)),
            ("9_arriba", new Vector3(36f, 36f, -36f), new Vector3(0f, 0f, 0f)),
            ("a_mirador", new Vector3(18.6f, 1.6f, 31f), new Vector3(28f, 2.6f, 28f)),
            ("b_circulo", new Vector3(-21f, 1.6f, 30.4f), new Vector3(-28f, 1.2f, 26f)),
            ("c_acueducto", new Vector3(26.4f, 1.6f, -1f), new Vector3(28.6f, 2.6f, 14f)),
            ("d_ermita", new Vector3(9f, 1.6f, 24.6f), new Vector3(0f, 1.6f, 28.4f)),
            ("e_desde_mirador", new Vector3(27.4f, 4.4f, 27f), new Vector3(0f, 2f, 0f)),
            ("f_casa", new Vector3(26.4f, 1.6f, -5.4f), new Vector3(28f, 1.4f, -15f))
        }, new Vector3(6.6f, 2.1f, 19.2f), new Vector3(-0.6f, 3.4f, 0f), 52f);
    }
}
