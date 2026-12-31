using System;
using System.Collections.Generic;
using System.Linq;
using LightWars.Mapas;
using UnityEditor;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Mapa "Puerto de noche": un muelle entre dos barcos, con un patio de contenedores bajo la grúa, dos almacenes y cajas a las
    /// que subirse. Hay huecos por los que solo se pasa agachado. Es igual girado media vuelta, para que nadie salga ganando por
    /// el sitio donde empieza.
    /// </summary>
    public static class Puerto
    {
        const float Mitad = 35f;
        // Donde acaba el muelle y empieza el agua, a los dos lados.
        const float Orilla = 26.8f;
        // Lo que se apartó la orilla, con sus barcos, al agrandar el puerto.
        const float Corrida = Orilla - 19.6f;
        const float NivelDelAgua = -1.25f;
        const float Alto = 2.59f;
        const float Ancho = 2.44f;
        const float Corto = 6.06f;
        const float Largo = 12.2f;
        // Agachado se cabe por aquí; de pie, no.
        const float Agachado = 1.42f;

        static readonly Vector3 Luna = new Vector3(-0.42f, 0.62f, 0.36f).normalized;

        static readonly Color Rojo = new(1.5f, 0.26f, 0.18f), Azul = new(0.24f, 0.56f, 1.3f), Verde = new(0.3f, 0.92f, 0.56f);
        static readonly Color Amarillo = new(1.75f, 1.02f, 0.14f), Naranja = new(1.75f, 0.62f, 0.16f), Turquesa = new(0.24f, 1f, 1.05f);
        static readonly Color Blanco = new(1.6f, 1.6f, 1.55f), Acero = new(0.5f, 0.54f, 0.6f), Oscuro = new(0.2f, 0.22f, 0.26f);
        static readonly Color Calida = new(1f, 0.64f, 0.3f), Fria = new(0.72f, 0.88f, 1f);

        static readonly List<(Vector3 lugar, Color color, float radio)> brillos = new();
        static readonly List<(Vector3 centro, Vector3 ancho, Vector3 alto, Color color)> encendidas = new();

        [MenuItem("LightWars/Mapas/Construir el puerto")]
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
            var obra = new Obra(11)
            {
                sol = Luna, colorSol = new Color(0.5f, 0.64f, 0.95f), cieloAlto = new Color(0.34f, 0.43f, 0.66f),
                cieloBajo = new Color(0.27f, 0.27f, 0.34f), suelo = new Color(0.34f, 0.33f, 0.32f), limite = Mitad, encima = Encima, tinteEncima = false,
                // Acaba de llover: el suelo refleja las farolas.
                acabado = material => material switch { "asfalto" => (0.9f, 0.7f, 1f), "hormigon" => (1f, 0.35f, 0.35f), "chapa" => (0.8f, 0.9f, 0f), "ladrillo" => (1.1f, 0.25f, 0f), _ => (1f, 0.35f, 0f) },
                aire = new AireDelMapa { cuantas = 520, color = new Color(0.62f, 0.74f, 1f, 0.2f), caja = new Vector3(15f, 9f, 15f), viento = new Vector3(-0.9f, -8.5f, 0.5f), forma = new Vector4(0.0035f, 0.17f, 0f, 0f), bajoTecho = 0f }
            };
            brillos.Clear();
            encendidas.Clear();
            Muelle(obra);
            Obra.DosVeces(g =>
            {
                Centro(obra, g);
                Almacen(obra, g);
                Explanada(obra, g);
                Almacen(obra, g, new Vector3(-25.2f, 0f, 12.9f));
                Patio(obra, g);
                Ribera(obra, g);
                Borde(obra, g);
                Barco(obra, g);
                Fachada(obra, g);
            });
            Grua(obra);
            Brillos(obra);
            obra.reflejos = brillos.Where(b => b.lugar.y > 0.5f && b.radio > 0f).Select(b => (b.lugar, b.color * 1.5f)).ToList();
            obra.Terminar("puerto", Plantilla, calidad);
        }

        static (string, float) Encima(string material) => material switch
        {
            "asfalto" => ("hormigon", 1.3f),
            "chapa" => ("oxido", 1.4f),
            "ladrillo" => ("hormigon", 0.7f),
            "hormigon" => ("asfalto", 1f),
            _ => ("oxido", 1.2f)
        };

        static Mapa Plantilla()
        {
            var mapa = new GameObject("plantilla").AddComponent<Mapa>();
            // Dónde empieza cada uno y hacia dónde mira. Los que van seguidos salen en lados contrarios.
            var sitios = new[] { (23.6f, 23.4f, 210f), (-24.6f, 22.9f, 165f), (24.8f, -5.2f, 270f), (-2.6f, 28.4f, 200f), (13.2f, 21.2f, 90f) };
            mapa.Configurar(sitios.SelectMany(s => new[] { 0f, 180f }.Select(vuelta =>
                {
                    var inicio = new GameObject("Inicio").transform;
                    inicio.SetParent(mapa.transform, false);
                    inicio.SetPositionAndRotation(Quaternion.Euler(0f, vuelta, 0f) * new Vector3(s.Item1, 0f, s.Item2), Quaternion.Euler(0f, s.Item3 + vuelta, 0f));
                    return inicio;
                })).ToArray(), Luna, new Color(0.95f, 1.05f, 1.3f), new Color(0.5f, 0.56f, 0.72f), new Color(0.42f, 0.36f, 0.3f),
                new Color(0.17f, 0.2f, 0.31f), new Color(0.3f, 0.35f, 0.5f), 0.0095f, Mitad);
            return mapa;
        }

        // --- Piezas -----------------------------------------------------------------

        // Lámina pegada a una pared que mira hacia "mira".
        static void Pegada(Obra obra, string material, Vector3 centro, Vector3 mira, float ancho, float alto, Color tono, float oxido = -0.6f) =>
            obra.Lamina(material, centro, Vector3.Cross(mira, Vector3.up) * ancho, Vector3.up * alto, tono, oxido);

        static void Ventana(Obra obra, Vector3 centro, Vector3 mira, float ancho, float alto, Color? luz)
        {
            Pegada(obra, "pintura", centro, mira, ancho, alto, new Color(0.13f, 0.17f, 0.25f), -0.8f);
            if (luz is { } color)
                encendidas.Add((centro + mira * 0.015f, Vector3.Cross(mira, Vector3.up) * ancho, Vector3.up * alto, color));
            var giro = Quaternion.LookRotation(mira);
            foreach (var (medida, corre) in new[]
                { (new Vector3(0.05f, alto, 0.05f), Vector3.zero), (new Vector3(ancho, 0.05f, 0.05f), Vector3.zero), (new Vector3(ancho + 0.16f, 0.09f, 0.14f), Vector3.down * alto / 2f) })
                obra.Bloque("pintura", centro + corre + mira * 0.03f, medida, giro, 0f, -0.5f, Oscuro, choca: false, conBase: true);
        }

        static void Lampara(Obra obra, Vector3 lugar, Color color, float fuerza, float alcance, float brillo)
        {
            obra.Antorcha(lugar, color * fuerza, alcance);
            brillos.Add((lugar, color, brillo));
        }

        // Foco con visera en una pared.
        static void Aplique(Obra obra, Vector3 pared, Vector3 mira, Color color, float fuerza, float alcance)
        {
            var giro = Quaternion.LookRotation(mira);
            obra.Bloque("pintura", pared + mira * 0.25f + Vector3.up * 0.16f, new Vector3(0.07f, 0.07f, 0.5f), giro, 0f, -0.4f, Oscuro, choca: false, conBase: true);
            obra.Bloque("pintura", pared + mira * 0.5f + Vector3.up * 0.1f, new Vector3(0.5f, 0.1f, 0.34f), giro, 0.02f, -0.4f, Oscuro, choca: false, conBase: true);
            Lampara(obra, pared + mira * 0.5f - Vector3.up * 0.06f, color, fuerza, alcance, 1.1f);
        }

        static void Farola(Obra obra, Vector3 pie, Vector3 hacia, Color color)
        {
            var giro = Quaternion.LookRotation(hacia);
            obra.Bloque("hormigon", pie + Vector3.up * 0.3f, new Vector3(0.5f, 0.6f, 0.5f), giro, 0.04f, -0.2f);
            obra.Bloque("pintura", pie + Vector3.up * 2.9f, new Vector3(0.13f, 5.4f, 0.13f), giro, 0.02f, -0.3f, Oscuro);
            obra.Bloque("pintura", pie + Vector3.up * 5.55f + hacia * 0.5f, new Vector3(0.09f, 0.09f, 1.2f), giro, 0.02f, -0.3f, Oscuro, choca: false, conBase: true);
            obra.Bloque("pintura", pie + Vector3.up * 5.5f + hacia * 1.05f, new Vector3(0.32f, 0.13f, 0.66f), giro, 0.03f, -0.3f, Oscuro, choca: false, conBase: true);
            Lampara(obra, pie + Vector3.up * 5.36f + hacia * 1.05f, color, 95f, 15f, 1.5f);
        }

        enum Puertas { Cerradas, Abiertas }

        /// <param name="pie">Centro de la base.</param>
        static void Contenedor(Obra obra, Vector3 pie, float grados, float largo, Color color, Puertas puertas = Puertas.Cerradas, Quaternion? vuelta = null, bool enAlto = false)
        {
            var g = (vuelta ?? Quaternion.identity) * Quaternion.Euler(0f, grados, 0f);
            void Pieza(string material, float x, float y, float z, float a, float b, float c, float oxido, Color tono, bool choca = false) =>
                obra.Bloque(material, pie + g * new Vector3(x, y, z), new Vector3(a, b, c), g, 0f, oxido, tono, choca, conBase: true, corrida: false);

            var marco = color * 0.85f;
            foreach (var z in new[] { -1f, 1f })
            {
                foreach (var y in new[] { 0.07f, Alto - 0.07f })
                    Pieza("pintura", 0f, y, z * (Ancho / 2f - 0.05f), largo, 0.14f, 0.1f, -0.05f, marco);
                foreach (var x in new[] { -1f, 1f })
                    Pieza("pintura", x * (largo / 2f - 0.07f), Alto / 2f, z * (Ancho / 2f - 0.07f), 0.14f, Alto, 0.14f, -0.05f, marco);
            }
            foreach (var x in new[] { -1f, 1f })
            foreach (var y in new[] { 0.07f, Alto - 0.07f })
                Pieza("pintura", x * (largo / 2f - 0.05f), y, 0f, 0.1f, 0.14f, Ancho, -0.05f, marco);

            // Franja pintada en los costados.
            foreach (var z in new[] { -1f, 1f })
                Pegada(obra, "pintura", pie + g * new Vector3(largo * 0.28f * z, Alto * 0.72f, z * (Ancho / 2f - 0.017f)), g * Vector3.forward * z, 1.7f, 0.42f, Blanco, -0.35f);

            if (puertas == Puertas.Cerradas)
            {
                Pieza("chapa", 0f, Alto / 2f, 0f, largo - 0.06f, Alto - 0.05f, Ancho - 0.06f, enAlto ? -0.2f : -0.1f, color);
                obra.Choque(pie + Vector3.up * (Alto / 2f), new Vector3(largo, Alto, Ancho), g);
                // Barras y juntas de las puertas.
                foreach (var z in new[] { -0.85f, -0.35f, 0.35f, 0.85f })
                    Pieza("pintura", largo / 2f, Alto / 2f, z, 0.05f, Alto - 0.3f, 0.05f, -0.3f, Acero);
                foreach (var z in new[] { -0.6f, 0.6f })
                    Pieza("pintura", largo / 2f + 0.02f, 1.1f, z, 0.05f, 0.06f, 0.5f, -0.3f, Acero);
                return;
            }

            foreach (var z in new[] { -1f, 1f })
                Pieza("chapa", 0f, Alto / 2f, z * (Ancho / 2f - 0.06f), largo - 0.1f, Alto - 0.1f, 0.07f, -0.08f, color, true);
            Pieza("chapa", 0f, Alto - 0.05f, 0f, largo - 0.06f, 0.08f, Ancho - 0.06f, 0.02f, color, true);
            Pieza("tablas", 0f, 0.06f, 0f, largo - 0.1f, 0.1f, Ancho - 0.16f, -0.5f, Color.white, true);
            // Las hojas quedan abiertas hacia fuera, una más que otra.
            foreach (var x in new[] { -1f, 1f })
            foreach (var z in new[] { -1f, 1f })
            {
                var abre = Quaternion.Euler(0f, x * z * obra.Azar(18f, 42f), 0f);
                obra.Bloque("chapa", pie + g * (new Vector3(x * largo / 2f, Alto / 2f, z * (Ancho / 2f - 0.03f)) + abre * new Vector3(x * 0.6f, 0f, 0f)),
                    new Vector3(1.16f, Alto - 0.2f, 0.07f), g * abre, 0.015f, 0f, color, conBase: true, corrida: false);
            }
        }

        internal static void Caja(Obra obra, Vector3 pie, float lado, Quaternion g, Color? tono = null)
        {
            var color = tono ?? new Color(1.1f, 1f, 0.85f);
            obra.Bloque("tablas", pie + Vector3.up * (lado / 2f), Vector3.one * (lado - 0.07f), g, 0f, -0.6f, color, choca: false, conBase: true);
            var (medio, grosor) = (lado / 2f - 0.045f, 0.09f);
            foreach (var a in new[] { -1f, 1f })
            foreach (var b in new[] { -1f, 1f })
            foreach (var (centro, medida) in new[]
            {
                (new Vector3(a * medio, 0f, b * medio), new Vector3(grosor, lado, grosor)),
                (new Vector3(0f, a * medio, b * medio), new Vector3(lado - grosor * 2f, grosor, grosor)),
                (new Vector3(a * medio, b * medio, 0f), new Vector3(grosor, grosor, lado - grosor * 2f))
            })
                obra.Bloque("tablas", pie + Vector3.up * (lado / 2f) + g * centro, medida, g, 0f, -0.6f, color * 1.3f, choca: false, conBase: true);
            obra.Choque(pie + Vector3.up * (lado / 2f), Vector3.one * lado, g);
        }

        internal static void Barril(Obra obra, Vector3 pie, Color color)
        {
            for (var k = 0; k < 3; k++)
                obra.Tambor(pie + Vector3.up * (k * 0.29f), Quaternion.Euler(0f, obra.Azar(0f, 360f), 0f), 0.29f, 0.29f, -0.12f, k == 2, "pintura", "pintura", color);
            obra.ChoqueRedondo(pie + Vector3.up * 0.435f, 0.29f, 0.87f, Quaternion.identity);
        }

        static void Barrera(Obra obra, Vector3 pie, Quaternion g, float largo)
        {
            obra.Bloque("hormigon", pie + Vector3.up * 0.17f, new Vector3(largo, 0.34f, 0.62f), g, 0.05f, -0.15f, new Color(0.95f, 0.95f, 0.95f));
            obra.Bloque("hormigon", pie + Vector3.up * 0.64f, new Vector3(largo - 0.02f, 0.62f, 0.3f), g, 0.05f, -0.2f, new Color(0.95f, 0.95f, 0.95f));
            for (var x = -largo / 2f + 0.3f; x < largo / 2f - 0.2f; x += 0.7f)
            foreach (var z in new[] { -1f, 1f })
                Pegada(obra, "pintura", pie + g * new Vector3(x, 0.72f, z * 0.155f), g * Vector3.forward * z, 0.34f, 0.26f, Amarillo, -0.4f);
        }

        /// <summary>Escalera de chapa con pasamanos. Por debajo lleva una rampa lisa.</summary>
        static void EscaleraMetal(Obra obra, Vector3 pie, Vector3 sube, float ancho, float alto, float fondo)
        {
            var giro = Quaternion.LookRotation(sube);
            var peldanos = Mathf.RoundToInt(alto / 0.22f);
            var (contra, huella) = (alto / peldanos, fondo / peldanos);
            for (var i = 0; i < peldanos; i++)
                obra.Bloque("pintura", pie + giro * new Vector3(0f, (i + 1) * contra - 0.03f, (i + 0.5f) * huella), new Vector3(ancho, 0.06f, huella + 0.05f), giro, 0f, -0.25f, Acero, choca: false, conBase: true);
            var rampa = giro * Quaternion.Euler(-Mathf.Atan2(alto, fondo) * Mathf.Rad2Deg, 0f, 0f);
            var largo = Mathf.Sqrt(alto * alto + fondo * fondo);
            var medio = pie + giro * new Vector3(0f, alto / 2f, fondo / 2f);
            foreach (var lado in new[] { -1f, 1f })
            {
                var costado = giro * Vector3.right * (lado * (ancho / 2f + 0.03f));
                obra.Bloque("pintura", medio + costado, new Vector3(0.07f, 0.3f, largo), rampa, 0f, -0.2f, Amarillo, choca: false, conBase: true);
                obra.Bloque("pintura", medio + costado + Vector3.up * 1f, new Vector3(0.05f, 0.05f, largo), rampa, 0f, -0.3f, Amarillo, choca: false, conBase: true);
                for (var k = 0; k < 4; k++)
                    obra.Bloque("pintura", pie + costado + giro * new Vector3(0f, alto * (k + 0.3f) / 4f + 0.5f, fondo * (k + 0.3f) / 4f), new Vector3(0.05f, 1f, 0.05f), giro, 0f, -0.3f, Amarillo, choca: false);
                // Por fuera, para no estrechar el paso. Nadie se cae, pero entre los barrotes pasan las balas.
                obra.Limite(medio + costado + giro * Vector3.right * (lado * 0.11f) + Vector3.up * 0.45f, new Vector3(0.06f, 1.2f, largo), rampa);
                // Cerrada con chapa hasta el suelo: detrás no hay donde esconderse.
                for (var i = 1; i < peldanos; i++)
                    obra.Lamina("chapa", pie + giro * new Vector3(lado * ancho / 2f, i * contra / 2f, (i + 0.5f) * huella), giro * Vector3.forward * (lado * huella), Vector3.up * (i * contra), Acero * 1.1f, -0.1f);
            }
            for (var i = 0; i < peldanos; i++)
                obra.Lamina("pintura", pie + giro * new Vector3(0f, (i + 0.5f) * contra - 0.03f, i * huella + 0.02f), giro * Vector3.right * ancho, Vector3.up * contra, Acero * 0.8f, -0.25f);
            obra.Lamina("chapa", pie + giro * new Vector3(0f, alto / 2f, fondo), giro * Vector3.left * ancho, Vector3.up * alto, Acero * 1.1f, -0.1f);
            obra.Choque(medio - rampa * Vector3.up * 0.3f + Vector3.up * contra * 0.35f, new Vector3(ancho, 0.6f, largo + 0.1f), rampa);
            obra.Relleno(pie, giro, ancho, alto, fondo, peldanos);
        }

        static void Baranda(Obra obra, Vector3 a, Vector3 b, Color color, bool choca)
        {
            var largo = Vector3.Distance(a, b);
            var giro = Quaternion.LookRotation((b - a) / largo);
            var postes = Mathf.Max(1, Mathf.RoundToInt(largo / 2.3f));
            for (var k = 0; k <= postes; k++)
                obra.Bloque("pintura", Vector3.Lerp(a, b, k / (float)postes) + Vector3.up * 0.52f, new Vector3(0.07f, 1.04f, 0.07f), giro, 0f, -0.3f, color, choca: false);
            foreach (var y in new[] { 0.55f, 1.02f })
                obra.Bloque("pintura", (a + b) / 2f + Vector3.up * y, new Vector3(0.05f, 0.05f, largo), giro, 0f, -0.3f, color, choca: false, conBase: true);
            if (choca)
                obra.Limite((a + b) / 2f + Vector3.up * 0.53f, new Vector3(0.08f, 1.06f, largo), giro);
        }

        /// <summary>Pared con zócalo de ladrillo y chapa por encima.</summary>
        static void Pared(Obra obra, Vector3 a, Vector3 b, float alto, Color color, params (float desde, float hasta, float abajo, float arriba)[] huecos)
        {
            const float zocalo = 1f;
            var largo = Vector3.Distance(a, b);
            var eje = (b - a) / largo;
            var giro = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up));
            var cortes = huecos.SelectMany(h => new[] { h.desde, h.hasta }).Append(0f).Append(largo).OrderBy(c => c).ToList();
            void Trozo(float desde, float hasta, float abajo, float arriba)
            {
                if (arriba - abajo < 0.02f)
                    return;
                var bajo = arriba <= zocalo;
                obra.Bloque(bajo ? "ladrillo" : "chapa", a + eje * ((desde + hasta) / 2f) + Vector3.up * ((abajo + arriba) / 2f),
                    new Vector3(hasta - desde, arriba - abajo, bajo ? 0.3f : 0.18f), giro, 0f, bajo ? -0.2f : -0.08f, bajo ? Color.white : color, conBase: abajo > 0f, corrida: false);
            }
            for (var i = 0; i + 1 < cortes.Count; i++)
            {
                var (desde, hasta) = (cortes[i], cortes[i + 1]);
                var hueco = huecos.FirstOrDefault(h => (desde + hasta) / 2f > h.desde && (desde + hasta) / 2f < h.hasta);
                foreach (var (abajo, arriba) in hueco.arriba > 0f ? new[] { (0f, hueco.abajo), (hueco.arriba, alto) } : new[] { (0f, alto) })
                {
                    Trozo(desde, hasta, abajo, Mathf.Min(arriba, zocalo));
                    Trozo(desde, hasta, Mathf.Max(abajo, zocalo), arriba);
                }
            }
            // Marcos de puertas y ventanas.
            foreach (var h in huecos)
            {
                foreach (var x in new[] { h.desde, h.hasta })
                    obra.Bloque("pintura", a + eje * x + Vector3.up * ((h.abajo + h.arriba) / 2f), new Vector3(0.12f, h.arriba - h.abajo + 0.1f, 0.38f), giro, 0f, -0.2f, Oscuro, choca: false, conBase: true);
                foreach (var y in h.abajo > 0f ? new[] { h.abajo, h.arriba } : new[] { h.arriba })
                    obra.Bloque("pintura", a + eje * ((h.desde + h.hasta) / 2f) + Vector3.up * y, new Vector3(h.hasta - h.desde + 0.2f, 0.12f, 0.38f), giro, 0f, -0.2f, Oscuro, choca: false, conBase: true);
            }
        }

        // --- Suelo ------------------------------------------------------------------

        static void Muelle(Obra obra)
        {
            float Hormigon(Vector3 p)
            {
                // Hormigón al borde del agua y remiendos en el asfalto.
                var borde = Mathf.Clamp01((Mathf.Abs(p.x) - 15.4f - Corrida) * 3f);
                var remiendo = Mathf.Clamp01((Escultor.Ruido(p * 0.3f + Vector3.one * 9f) - 0.66f) * 14f) * 0.75f;
                return Mathf.Clamp01(Mathf.Max(borde, remiendo) + (Escultor.Ruido(p * 2.7f) - 0.5f) * 0.18f);
            }
            obra.Lamina("asfalto", Vector3.zero, Vector3.right * (Orilla * 2f), Vector3.forward * 72f, Color.white, nu: 22, nv: 30, capa: Hormigon);
            obra.Choque(new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), Quaternion.identity);

            void Raya(float x, float z, float ancho, float largo, Color color) =>
                obra.Lamina("pintura", new Vector3(x, 0.012f, z), Vector3.right * ancho, Vector3.forward * largo, color, -0.9f, 1, Mathf.Max(1, Mathf.RoundToInt(largo / 3f)));
            foreach (var s in new[] { -1f, 1f })
            {
                // Vías de la grúa, paso de peatones y aparcamiento de carga.
                foreach (var ancho in new[] { -0.32f, 0.32f })
                    Raya(s * 11f + ancho, 0f, 0.08f, 18.6f, Acero);
                Raya(s * 15.2f, -s * 5.9f, 0.14f, 32.2f, Amarillo);
                Raya(s * (Orilla - 4.4f), 0f, 0.14f, 66f, Amarillo);
                for (var k = 0; k < 6; k++)
                    Raya(s * (-1.4f + k * 0.95f), s * 23.3f, 0.5f, 2.2f, Blanco * 0.8f);
                for (var k = 0; k < 5; k++)
                    Raya(s * (Orilla - 3.4f), s * (-20f + k * 3.1f), 2.6f, 0.1f, Blanco * 0.8f);
                for (var k = 0; k < 5; k++)
                    Raya(s * (-2.6f + k * 0.95f), s * 9.6f, 0.5f, 2.2f, Blanco * 0.8f);
                for (var k = 0; k < 4; k++)
                    Raya(-s * (8.4f + k * 2.1f), s * 13.2f, 0.1f, 3.4f, Blanco * 0.8f);
            }
        }

        // --- Centro: contenedores y grúa ----------------------------------------------

        static void Centro(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            Contenedor(obra, P(-1.5f, 0f, 2.62f), 180f, Largo, g == Quaternion.identity ? Azul : Rojo, vuelta: g);
            Contenedor(obra, P(-4.57f, Alto, 2.62f), 180f, Corto, g == Quaternion.identity ? Naranja : Verde, vuelta: g, enAlto: true);
            EscaleraMetal(obra, P(8.7f, 0f, 2.62f), g * Vector3.left, 1.5f, Alto, 4.05f);
            // Subir también se puede saltando de caja en caja.
            Caja(obra, P(0.5f, 0f, 4.5f), 1.1f, g * Quaternion.Euler(0f, 4f, 0f));
            Caja(obra, P(1.75f, 0f, 4.46f), 1.1f, g * Quaternion.Euler(0f, -3f, 0f));
            Caja(obra, P(1.75f, 1.1f, 4.46f), 0.8f, g * Quaternion.Euler(0f, 11f, 0f));
            // Algo con que cubrirse arriba, sin estorbar a quien llega por la escalera ni a quien sube saltando.
            Caja(obra, P(3f, Alto, 1.95f), 0.9f, g * Quaternion.Euler(0f, 8f, 0f));

            // Mitad del puente entre los dos contenedores.
            obra.Bloque("tablas", P(0f, Alto - 0.05f, 0.74f), new Vector3(3f, 0.14f, 1.48f), g, 0f, -0.5f, conBase: true, corrida: false);
            obra.Bloque("pintura", P(0f, Alto - 0.2f, 0.7f), new Vector3(0.16f, 0.2f, 1.5f), g, 0f, -0.1f, Acero, choca: false, conBase: true);
            Baranda(obra, P(1.47f, Alto, 1.4f), P(1.47f, Alto, -1.4f), Amarillo, true);

            foreach (var (x, z, lado, giro) in new[] { (12.3f, 0.3f, 1.2f, 14f), (13.5f, 0.8f, 0.9f, -9f), (9.2f, 6.9f, 1.1f, 22f) })
                Caja(obra, P(x, 0f, z), lado, g * Quaternion.Euler(0f, giro, 0f));
            Caja(obra, P(12.25f, 1.2f, 0.35f), 0.8f, g * Quaternion.Euler(0f, -12f, 0f));
        }

        static void Grua(Obra obra)
        {
            const float alto = 10.4f;
            var recto = Quaternion.identity;
            void Viga(Vector3 centro, Vector3 medida, Color color, bool choca = false) => obra.Bloque("pintura", centro, medida, recto, 0.03f, -0.12f, color, choca, conBase: true);
            foreach (var x in new[] { -11f, 11f })
            {
                foreach (var z in new[] { -5.2f, 5.2f })
                {
                    Viga(new Vector3(x, 0.45f, z), new Vector3(1f, 0.9f, 1.5f), Oscuro, true);
                    Viga(new Vector3(x, alto / 2f, z), new Vector3(0.62f, alto, 0.62f), Amarillo, true);
                    // Aviso a rayas en la pata.
                    for (var k = 0; k < 3; k++)
                        Viga(new Vector3(x, 1.15f + k * 0.5f, z), new Vector3(0.65f, 0.25f, 0.65f), Oscuro);
                }
                Viga(new Vector3(x, alto - 1.6f, 0f), new Vector3(0.4f, 0.5f, 10.4f), Amarillo);
                Viga(new Vector3(x, 3.4f, 0f), new Vector3(0.3f, 0.34f, 10.4f), Amarillo);
            }
            foreach (var z in new[] { -5.2f, 5.2f })
                Viga(new Vector3(0f, alto + 0.3f, z), new Vector3(24f, 0.9f, 0.6f), Amarillo);

            // Carro con el contenedor colgando.
            var carro = new Vector3(2.6f, alto + 1f, 0f);
            foreach (var x in new[] { -0.9f, 0.9f })
                Viga(carro + Vector3.right * x, new Vector3(0.4f, 0.5f, 11.2f), Amarillo);
            Viga(carro + Vector3.up * 0.55f, new Vector3(2.2f, 0.7f, 2f), Oscuro);
            var gancho = Quaternion.Euler(0f, 24f, 0f);
            var colgado = new Vector3(2.6f, 6.1f, 0f);
            foreach (var x in new[] { -1.4f, 1.4f })
            foreach (var z in new[] { -0.8f, 0.8f })
                obra.Bloque("pintura", colgado + Vector3.up * 3.9f + gancho * new Vector3(x, 0f, z), new Vector3(0.05f, 2.4f, 0.05f), gancho, 0f, -0.4f, Oscuro, choca: false, conBase: true);
            obra.Bloque("pintura", colgado + Vector3.up * (Alto + 0.12f), new Vector3(Corto, 0.2f, 0.7f), gancho, 0.03f, -0.2f, Amarillo, choca: false, conBase: true);
            Contenedor(obra, colgado, 24f, Corto, Turquesa, enAlto: true);

            // Cabina encendida.
            Viga(new Vector3(-6.4f, alto - 0.95f, 4.4f), new Vector3(1.8f, 1.6f, 1.5f), Blanco);
            Ventana(obra, new Vector3(-6.4f, alto - 0.85f, 3.64f), Vector3.back, 1.5f, 0.8f, Calida * 0.55f);

            foreach (var x in new[] { -7f, 7f })
            foreach (var z in new[] { -5.2f, 5.2f })
            {
                Viga(new Vector3(x, alto - 0.28f, z), new Vector3(0.7f, 0.24f, 0.5f), Oscuro);
                Lampara(obra, new Vector3(x, alto - 0.5f, z), Fria, 300f, 20f, 1.9f);
            }
        }

        // --- Almacén ------------------------------------------------------------------

        /// <param name="corrida">Cuánto se aparta de su sitio, para poner otro igual.</param>
        static void Almacen(Obra obra, Quaternion g, Vector3 corrida = default)
        {
            const float alto = 4.6f;
            Vector3 P(float x, float y, float z) => g * (corrida + new Vector3(x, y, z));
            var color = g == Quaternion.identity == (corrida == default) ? new Color(0.55f, 0.9f, 0.95f) : new Color(1.05f, 0.72f, 0.45f);

            Pared(obra, P(7f, 0f, 10.5f), P(18f, 0f, 10.5f), alto, color, (1.6f, 4.6f, 0f, 3f), (6.6f, 9.6f, 1.15f, 2.3f));
            Pared(obra, P(7f, 0f, 20f), P(18f, 0f, 20f), alto, color, (4.4f, 5.8f, 0f, 2.3f));
            Pared(obra, P(7f, 0f, 10.6f), P(7f, 0f, 19.9f), alto, color, (4f, 6f, 0f, 2.5f));
            Pared(obra, P(18f, 0f, 10.6f), P(18f, 0f, 19.9f), alto, color, (1.8f, 4.8f, 0f, 3.2f), (6.4f, 8f, 1.15f, 2.3f));
            foreach (var (x, z) in new[] { (7f, 10.5f), (18f, 10.5f), (7f, 20f), (18f, 20f) })
                obra.Bloque("pintura", P(x, alto / 2f, z), new Vector3(0.4f, alto, 0.4f), g, 0.03f, -0.2f, Acero);

            // Persiana a medio bajar: solo se pasa agachado.
            obra.Bloque("chapa", P(10.1f, (3f + Agachado) / 2f, 10.5f), new Vector3(2.9f, 3f - Agachado, 0.08f), g, 0f, 0f, Blanco * 0.8f, conBase: true);
            obra.Bloque("pintura", P(10.1f, Agachado + 0.04f, 10.5f), new Vector3(2.9f, 0.1f, 0.14f), g, 0f, -0.3f, Amarillo, choca: false, conBase: true);
            obra.Bloque("pintura", P(10.1f, 3.2f, 10.32f), new Vector3(3.3f, 0.42f, 0.42f), g, 0.04f, -0.2f, Acero, choca: false, conBase: true);

            // Techo con vigas.
            obra.Bloque("chapa", P(12.5f, alto + 0.09f, 15.25f), new Vector3(11.7f, 0.18f, 10.2f), g, 0.02f, 0.05f, color * 0.8f, conBase: true, corrida: false);
            foreach (var x in new[] { 9.8f, 12.5f, 15.2f })
                obra.Bloque("pintura", P(x, alto - 0.14f, 15.25f), new Vector3(0.18f, 0.28f, 9.4f), g, 0.02f, -0.1f, Acero, choca: false, conBase: true);
            obra.Bloque("pintura", P(14.6f, alto + 0.5f, 17f), new Vector3(1.3f, 0.7f, 1.3f), g, 0.04f, -0.1f, Acero, choca: false);

            // Estanterías llenas.
            foreach (var (x, z) in new[] { (12.6f, 13.9f), (12f, 17f) })
            {
                foreach (var a in new[] { -1.75f, 0f, 1.75f })
                foreach (var b in new[] { -0.4f, 0.4f })
                    obra.Bloque("pintura", P(x + a, 1.35f, z + b), new Vector3(0.08f, 2.7f, 0.08f), g, 0f, -0.2f, Naranja, choca: false);
                foreach (var y in new[] { 0.2f, 1.2f, 2.2f })
                {
                    obra.Bloque("tablas", P(x, y, z), new Vector3(3.6f, 0.07f, 0.9f), g, 0f, -0.6f, choca: false, conBase: true);
                    for (var k = 0; k < 4; k++)
                    {
                        var lado = obra.Azar(0.5f, 0.74f);
                        if (obra.Azar(0f, 1f) < 0.85f)
                            obra.Bloque(k % 2 == 0 ? "tablas" : "pintura", P(x - 1.32f + k * 0.88f, y + 0.035f + lado / 2f, z), new Vector3(lado, lado, lado), g * Quaternion.Euler(0f, obra.Azar(-9f, 9f), 0f), 0.02f, -0.6f,
                                new[] { new Color(1.2f, 1.05f, 0.85f), Azul, new Color(1.4f, 1.2f, 0.95f), Rojo }[k], choca: false);
                    }
                }
                obra.Choque(P(x, 1.35f, z), new Vector3(3.6f, 2.7f, 0.9f), g);
            }
            Caja(obra, P(16.8f, 0f, 18.8f), 1.2f, g * Quaternion.Euler(0f, 5f, 0f));
            Caja(obra, P(16.75f, 1.2f, 18.8f), 0.9f, g * Quaternion.Euler(0f, -14f, 0f));
            Caja(obra, P(15.4f, 0f, 19f), 1f, g * Quaternion.Euler(0f, -6f, 0f));
            foreach (var (x, z, tono) in new[] { (7.7f, 12.3f, Azul), (8.35f, 12f, Azul), (7.75f, 11.5f, Rojo) })
                Barril(obra, P(x, 0f, z), tono);

            foreach (var (x, z) in new[] { (9.9f, 15.4f), (15.4f, 15.4f) })
            {
                obra.Bloque("pintura", P(x, alto - 0.42f, z), new Vector3(1.3f, 0.1f, 0.3f), g, 0.02f, -0.4f, Blanco, choca: false, conBase: true);
                Lampara(obra, P(x, alto - 0.55f, z), Fria, 42f, 11f, 1.2f);
            }
            Aplique(obra, P(10.1f, 3.75f, 10.4f), g * Vector3.back, Calida, 46f, 12f);
            Aplique(obra, P(18.1f, 3.8f, 13.9f), g * Vector3.right, Calida, 46f, 12f);
            Aplique(obra, P(6.9f, 3.1f, 15.6f), g * Vector3.left, Calida, 40f, 11f);
        }

        // --- Explanada, orilla y barcos -------------------------------------------------

        static void Explanada(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            // Contenedor abierto por los dos lados y otro levantado, para cruzar por debajo.
            Contenedor(obra, P(-12.2f, 0f, 16.4f), 12f, Corto, Turquesa, Puertas.Abiertas, g);
            foreach (var x in new[] { -17f, -12.2f })
                obra.Bloque("hormigon", P(x, Agachado / 2f, 9f), new Vector3(1f, Agachado, 2.2f), g, 0.04f, -0.1f);
            Contenedor(obra, P(-14.6f, Agachado, 9f), 0f, Corto, Amarillo, vuelta: g, enAlto: true);
            // Dos en alto, que separan los sitios donde se empieza.
            Contenedor(obra, P(-5.4f, 0f, 19.1f), 90f, Corto, Rojo, vuelta: g);
            Contenedor(obra, P(-5.4f, Alto, 19f), 92f, Corto, Azul, vuelta: g, enAlto: true);
            Contenedor(obra, P(17f, 0f, 4f), 90f, Corto, Verde, vuelta: g);

            foreach (var (x, y, z, lado, giro) in new[]
            {
                (6.1f, 0f, 20.75f, 1.2f, 0f), (6.1f, 1.2f, 20.75f, 1.2f, 2f), (6.05f, 0f, 21.95f, 1.2f, 0f), (6.1f, 1.2f, 21.9f, 1.1f, -3f),
                (2.2f, 0f, 16f, 1.1f, 12f), (3.3f, 0f, 15.6f, 0.9f, -20f), (-8.6f, 0f, 20.4f, 1.1f, 9f), (-8.5f, 1.1f, 20.4f, 0.8f, 30f), (-9.9f, 0f, 21.2f, 1.1f, -5f),
                (-17.7f, 0f, 17.6f, 1.2f, 6f), (-9f, 0f, 10.4f, 1.1f, 28f), (-13.6f, 0f, 3.4f, 1.2f, -8f), (-13.4f, 0f, 2.1f, 0.9f, 16f)
            })
                Caja(obra, P(x, y, z), lado, g * Quaternion.Euler(0f, giro, 0f));
            foreach (var (x, z, tono) in new[]
                { (3.9f, 17.3f, Azul), (4.4f, 16.8f, Naranja), (-15.8f, 19.9f, Verde), (-16.4f, 20.3f, Verde), (-15.9f, 20.6f, Rojo), (-10f, 5.4f, Naranja), (15f, 8.6f, Azul), (14.5f, 9.1f, Azul) })
                Barril(obra, P(x, 0f, z), tono);
            Barrera(obra, P(-1.2f, 0f, 12.9f), g * Quaternion.Euler(0f, 6f, 0f), 2.8f);
            Barrera(obra, P(-6.4f, 0f, 13.4f), g * Quaternion.Euler(0f, 78f, 0f), 2.4f);
            Barrera(obra, P(12.6f, 0f, 7.3f), g * Quaternion.Euler(0f, -9f, 0f), 2.8f);
            Montacargas(obra, P(-7.2f, 0f, 8f), g * Quaternion.Euler(0f, 142f, 0f));
            Farola(obra, P(-9.4f, 0f, 12.9f), g * new Vector3(-0.5f, 0f, 0.86f), Calida);
            Farola(obra, P(4.9f, 0f, 12.2f), g * new Vector3(-0.8f, 0f, 0.6f), Calida);
        }

        static void Montacargas(Obra obra, Vector3 pie, Quaternion g)
        {
            void Pieza(float x, float y, float z, float a, float b, float c, Color color) =>
                obra.Bloque("pintura", pie + g * new Vector3(x, y, z), new Vector3(a, b, c), g, 0.03f, -0.3f, color, choca: false, conBase: true);
            Pieza(0f, 0.6f, -0.05f, 1.08f, 0.5f, 1.7f, Amarillo);
            Pieza(0f, 0.92f, -0.68f, 1.06f, 0.5f, 0.55f, Oscuro);
            Pieza(0f, 0.98f, -0.12f, 0.5f, 0.22f, 0.5f, Oscuro);
            Pieza(0f, 1.3f, -0.36f, 0.5f, 0.5f, 0.1f, Oscuro);
            Pieza(0f, 1.05f, 0.62f, 0.9f, 0.5f, 0.16f, Amarillo);
            foreach (var x in new[] { -0.46f, 0.46f })
            {
                Pieza(x, 1.45f, -0.75f, 0.06f, 1.2f, 0.06f, Oscuro);
                Pieza(x, 1.45f, 0.55f, 0.06f, 1.2f, 0.06f, Oscuro);
                Pieza(x * 0.75f, 1.2f, 0.95f, 0.1f, 2.3f, 0.12f, Acero);
                Pieza(x * 0.7f, 0.14f, 1.55f, 0.13f, 0.05f, 1.15f, Acero);
                foreach (var z in new[] { -0.6f, 0.55f })
                    obra.Tambor(pie + g * new Vector3(x + (x > 0f ? 0f : -0.2f), 0.3f, z), g * Quaternion.Euler(0f, 0f, -90f), 0.3f, 0.2f, -0.8f, true, "pintura", "pintura", Oscuro * 0.7f);
            }
            Pieza(0f, 2.06f, -0.1f, 1.06f, 0.06f, 1.45f, Amarillo);
            Pieza(0f, 0.5f, 1.02f, 0.9f, 0.5f, 0.06f, Acero);
            // Las balas pasan por donde se ve; los jugadores no se meten en la cabina.
            obra.Limite(pie + Vector3.up * 1.05f, new Vector3(1.15f, 2.1f, 2.1f), g);
            obra.Choque(pie + g * new Vector3(0f, 0.44f, -0.05f), new Vector3(1.14f, 0.86f, 1.78f), g);
            obra.Choque(pie + g * new Vector3(0f, 1f, -0.68f), new Vector3(1.06f, 0.36f, 0.55f), g);
            obra.Choque(pie + g * new Vector3(0f, 1.05f, 0.62f), new Vector3(0.9f, 0.5f, 0.16f), g);
            obra.Choque(pie + g * new Vector3(0f, 2.06f, -0.1f), new Vector3(1.06f, 0.06f, 1.45f), g);
        }

        static void Borde(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            obra.Bloque("hormigon", P(Orilla - 0.12f, 0.08f, 0f), new Vector3(0.5f, 0.2f, 71f), g, 0.03f, 0f, corrida: false);
            for (var z = -34f; z < 34f; z += 2f)
                obra.Lamina("pintura", P(Orilla - 0.12f, 0.187f, z), g * Vector3.right * 0.4f, g * Vector3.forward * 1f, Amarillo, -0.5f);
            Baranda(obra, P(Orilla - 0.22f, 0.1f, -34.4f), P(Orilla - 0.22f, 0.1f, 34.4f), Blanco * 0.8f, false);
            // Aquí se para quien juega, pero las balas siguen hasta el barco.
            obra.Limite(P(Orilla + 2.4f, 5f, 0f), new Vector3(5.2f, 12f, 72f));

            // Bolardos con sus amarras hasta el barco.
            foreach (var (z, corre) in new[] { (-28.6f, 2.4f), (-17.4f, 2.2f), (-8.2f, -2.2f), (8.4f, 2.4f), (17.8f, -2.4f), (29.2f, -2.2f) })
            {
                var pie = P(Orilla - 0.8f, 0f, z);
                obra.Tambor(pie, Quaternion.identity, 0.2f, 0.42f, -0.2f, false, "pintura", "pintura", Oscuro);
                obra.Tambor(pie + Vector3.up * 0.42f, Quaternion.identity, 0.29f, 0.14f, -0.2f, true, "pintura", "pintura", Oscuro);
                obra.Choque(pie + Vector3.up * 0.28f, new Vector3(0.5f, 0.56f, 0.5f), Quaternion.identity);
                var (a, b) = (pie + Vector3.up * 0.36f, P(22.05f + Corrida, 3.3f, z + corre));
                obra.Bloque("tablas", (a + b) / 2f, new Vector3(0.055f, 0.055f, Vector3.Distance(a, b)), Quaternion.LookRotation(b - a), 0f, -0.8f, new Color(1.7f, 1.5f, 1.1f), choca: false, conBase: true);
            }
        }

        static void Barco(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x + Corrida, y, z);
            var casco = g == Quaternion.identity ? new Color(0.12f, 0.26f, 0.55f) : new Color(0.14f, 0.36f, 0.3f);
            void Pieza(float x, float y, float z, float a, float b, float c, Color color, float oxido = -0.3f, bool choca = true) =>
                obra.Bloque("pintura", P(x, y, z), new Vector3(a, b, c), g, 0.05f, oxido, color, choca, conBase: true, corrida: false);
            // El casco sigue por detrás de las fachadas: no se le ven las puntas.
            Pieza(25f, -0.75f, 0f, 6f, 1.7f, 78f, new Color(0.85f, 0.14f, 0.1f), 0.1f);
            Pieza(25f, 1.75f, 0f, 6.1f, 3.3f, 78f, casco, -0.02f);
            Pieza(25f, 3.48f, 0f, 6.2f, 0.18f, 78f, Blanco);
            Baranda(obra, P(22.1f, 3.57f, -34f), P(22.1f, 3.57f, 34f), Blanco * 0.8f, false);
            var mira = g * Vector3.left;
            for (var z = -32f; z < 33f; z += 2.7f)
            {
                Pegada(obra, "pintura", P(21.945f, 2.3f, z), mira, 0.46f, 0.46f, Blanco * 0.7f);
                Pegada(obra, "pintura", P(21.94f, 2.3f, z), mira, 0.32f, 0.32f, Oscuro);
                if (obra.Azar(0f, 1f) < 0.55f)
                    encendidas.Add((P(21.93f, 2.3f, z), Vector3.Cross(mira, Vector3.up) * 0.3f, Vector3.up * 0.3f, Calida * 0.7f));
            }

            // Torre del puente, con las ventanas encendidas.
            foreach (var (piso, fondo, largo) in new[] { (0, 4f, 7.4f), (1, 3.7f, 6.6f), (2, 3.4f, 7.8f) })
            {
                var y = 3.57f + piso * 2.5f;
                Pieza(27.4f - fondo / 2f, y + 1.2f, 10f, fondo, 2.4f, largo, Blanco, -0.25f);
                Pieza(27.4f - fondo / 2f, y + 2.45f, 10f, fondo + 0.3f, 0.12f, largo + 0.3f, Acero, -0.3f, false);
                for (var z = -largo / 2f + 0.7f; z < largo / 2f - 0.4f; z += 1.1f)
                    Ventana(obra, P(27.4f - fondo - 0.01f, y + 1.45f, 10f + z), mira, piso == 2 ? 0.95f : 0.6f, piso == 2 ? 0.8f : 0.6f, piso == 2 ? Fria * 0.5f : obra.Azar(0f, 1f) < 0.6f ? Calida * 0.65f : null);
            }
            Pieza(26f, 12.6f, 11.6f, 1.5f, 2.6f, 1.8f, Rojo, -0.1f, false);
            Pieza(26f, 13f, 11.6f, 1.54f, 0.5f, 1.84f, Blanco, -0.3f, false);
            Pieza(25f, 13.2f, 8.4f, 0.14f, 4f, 0.14f, Blanco, -0.3f, false);
            brillos.Add((P(25f, 15.3f, 8.4f), new Color(1f, 0.12f, 0.08f), 1.3f));

            // Carga en cubierta.
            var colores = new[] { Rojo, Verde, Azul, Naranja, Blanco, Turquesa, Amarillo };
            for (var k = 0; k < 8; k++)
            for (var piso = 0; piso < (k % 3 == 1 ? 3 : k == 5 ? 0 : 2); piso++)
                obra.Bloque("chapa", P(24.6f, 3.6f + Alto * (piso + 0.5f), (k < 5 ? -29.6f : -13f) + k * 6.3f), new Vector3(Ancho, Alto - 0.05f, Corto), g, 0.04f, -0.1f, colores[(k * 3 + piso * 2 + (g == Quaternion.identity ? 0 : 1)) % colores.Length], conBase: true, corrida: false);
            foreach (var z in new[] { -25.6f, -0.2f, 16.6f })
            {
                Pieza(22.9f, 5.1f, z, 0.12f, 3f, 0.12f, Oscuro, -0.3f, false);
                Lampara(obra, P(22.6f, 6.5f, z), Calida, 80f, 14f, 1.6f);
            }
        }

        // Patio de contenedores delante de las naves, con pasillos, un puente y una pila a la que se sube.
        static void Patio(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var suyo = g == Quaternion.identity;
            Contenedor(obra, P(8.6f, 0f, 25.4f), 0f, Largo, suyo ? Naranja : Azul, Puertas.Abiertas, g);
            Contenedor(obra, P(10.8f, Alto, 25.4f), 3f, Corto, suyo ? Azul : Verde, vuelta: g, enAlto: true);
            Contenedor(obra, P(18.6f, 0f, 28.6f), 90f, Largo, suyo ? Verde : Rojo, vuelta: g);
            Contenedor(obra, P(18.6f, Alto, 30.6f), 88f, Corto, suyo ? Amarillo : Turquesa, vuelta: g, enAlto: true);
            Contenedor(obra, P(9.6f, 0f, 31f), 0f, Corto, suyo ? Rojo : Naranja, vuelta: g);
            Contenedor(obra, P(24.2f, 0f, 28.2f), 84f, Corto, suyo ? Turquesa : Amarillo, Puertas.Abiertas, g);
            // Se sube por la escalera y se cruza por el tablón de una pila a la otra.
            EscaleraMetal(obra, P(2.5f, 0f, 31f), g * Vector3.right, 1.5f, Alto, 4.05f);
            obra.Bloque("tablas", P(15f, Alto - 0.05f, 31.1f), new Vector3(5.2f, 0.14f, 1.2f), g, 0f, -0.5f, conBase: true, corrida: false);
            Baranda(obra, P(12.7f, Alto, 31.75f), P(17.3f, Alto, 31.75f), Amarillo, true);
            Caja(obra, P(8f, Alto, 30.6f), 0.9f, g * Quaternion.Euler(0f, 12f, 0f));
            Caja(obra, P(18.4f, Alto, 25.2f), 0.9f, g * Quaternion.Euler(0f, -9f, 0f));

            foreach (var (x, y, z, lado, giro) in new[]
            {
                (0.4f, 0f, 27.6f, 1.2f, 8f), (-0.9f, 0f, 27.4f, 1f, -14f), (0.3f, 1.2f, 27.6f, 0.8f, 30f), (-4.4f, 0f, 31.6f, 1.2f, 4f), (-4.5f, 1.2f, 31.6f, 0.9f, -10f),
                (15f, 0f, 27.2f, 1.1f, 20f), (13.8f, 0f, 28.4f, 1.1f, -6f), (22.2f, 0f, 32.6f, 1.1f, 11f), (-20.6f, 0f, 31.8f, 1.2f, -7f), (-21.9f, 0f, 31.4f, 1f, 18f), (-21.4f, 0f, 24.4f, 1.2f, 9f)
            })
                Caja(obra, P(x, y, z), lado, g * Quaternion.Euler(0f, giro, 0f));
            foreach (var (x, z, tono) in new[] { (5f, 28.2f, Rojo), (5.6f, 28.6f, Azul), (14.6f, 33.2f, Verde), (-19.4f, 25.6f, Naranja), (-19.9f, 26.2f, Azul), (21.6f, 25f, Azul) })
                Barril(obra, P(x, 0f, z), tono);
            Barrera(obra, P(-3.4f, 0f, 24.2f), g * Quaternion.Euler(0f, 82f, 0f), 2.6f);
            Barrera(obra, P(2.6f, 0f, 24.4f), g * Quaternion.Euler(0f, 4f, 0f), 2.6f);
            Barrera(obra, P(-23.6f, 0f, 27.6f), g * Quaternion.Euler(0f, 12f, 0f), 2.6f);
            Montacargas(obra, P(-1.4f, 0f, 30.6f), g * Quaternion.Euler(0f, 215f, 0f));
            Farola(obra, P(1.6f, 0f, 26.2f), g * new Vector3(-0.6f, 0f, 0.8f), Calida);
            Farola(obra, P(21.8f, 0f, 30.4f), g * new Vector3(0.7f, 0f, -0.7f), Calida);
            Farola(obra, P(-22.6f, 0f, 29.6f), g * new Vector3(0.4f, 0f, -0.9f), Fria);
        }

        // La franja junto al agua: depósitos, una grúa de muelle y con qué cubrirse.
        static void Ribera(Obra obra, Quaternion g)
        {
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            void Viga(float x, float y, float z, float a, float b, float c, Color color, bool choca = false) =>
                obra.Bloque("pintura", P(x, y, z), new Vector3(a, b, c), g, 0.03f, -0.12f, color, choca, conBase: true);

            // Dos depósitos con su cerco, que se rodean.
            foreach (var (x, z) in new[] { (21.6f, 14.4f), (21.4f, 9.4f) })
            {
                obra.Tambor(P(x, 0f, z), Quaternion.identity, 2.05f, 0.3f, -0.1f, true, "hormigon", "hormigon", new Color(0.9f, 0.9f, 0.9f));
                obra.Tambor(P(x, 0.3f, z), Quaternion.identity, 1.8f, 3.5f, -0.15f, true, "pintura", "pintura", Blanco * 0.75f);
                obra.Tambor(P(x, 2.5f, z), Quaternion.identity, 1.83f, 0.42f, -0.2f, false, "pintura", "pintura", g == Quaternion.identity ? Rojo : Azul);
                obra.Tambor(P(x, 3.8f, z), Quaternion.identity, 0.5f, 0.3f, -0.2f, true, "pintura", "pintura", Acero);
                foreach (var gira in new[] { 0f, 30f, 60f })
                    obra.Choque(P(x, 1.95f, z), new Vector3(3.3f, 3.9f, 3.3f) * 0.94f, g * Quaternion.Euler(0f, gira, 0f));
            }
            Viga(21.5f, 0.55f, 11.9f, 0.24f, 0.24f, 1.6f, Acero, true);

            // Grúa de muelle: cuatro patas y una pluma por encima del barco.
            const float alto = 11.5f;
            foreach (var x in new[] { 20.6f, 25f })
            foreach (var z in new[] { -13.2f, -7.8f })
            {
                Viga(x, 0.4f, z, 0.9f, 0.8f, 1.3f, Oscuro, true);
                Viga(x, alto / 2f, z, 0.5f, alto, 0.5f, Naranja, true);
                for (var k = 0; k < 2; k++)
                    Viga(x, 1.1f + k * 0.5f, z, 0.53f, 0.25f, 0.53f, Oscuro);
            }
            foreach (var z in new[] { -13.2f, -7.8f })
            {
                Viga(22.8f, 4.2f, z, 4.4f, 0.4f, 0.3f, Naranja);
                Viga(24.6f, alto + 0.2f, z + (z < -10f ? 1.4f : -1.4f), 24f, 0.6f, 0.4f, Naranja);
            }
            foreach (var x in new[] { 20.6f, 25f })
                Viga(x, alto - 0.4f, -10.5f, 0.4f, 0.5f, 5.6f, Naranja);
            Viga(16.8f, alto + 0.9f, -10.5f, 3f, 1.6f, 3f, Oscuro);
            Viga(23.4f, alto - 1.4f, -10.5f, 1.6f, 1.5f, 1.6f, Blanco);
            Ventana(obra, P(23.4f, alto - 1.3f, -9.69f), g * Vector3.forward, 1.2f, 0.8f, Fria * 0.5f);
            foreach (var x in new[] { 21.4f, 28.4f })
                Lampara(obra, P(x, alto - 0.2f, -10.5f), Fria, 260f, 21f, 1.8f);
            brillos.Add((P(36f, alto + 0.8f, -10.5f), new Color(1f, 0.12f, 0.08f), 1.1f));

            Contenedor(obra, P(21.4f, 0f, 1.4f), 90f, Corto, g == Quaternion.identity ? Azul : Verde, Puertas.Abiertas, g);
            Contenedor(obra, P(21.2f, 0f, -19.4f), 90f, Corto, g == Quaternion.identity ? Rojo : Naranja, vuelta: g);
            foreach (var (x, y, z, lado, giro) in new[]
            {
                (24.6f, 0f, 4.6f, 1.2f, 6f), (24.5f, 1.2f, 4.7f, 0.9f, 22f), (24.2f, 0f, -2.8f, 1.1f, -12f), (19.4f, 0f, -4.6f, 1.2f, 9f), (24.8f, 0f, 18.4f, 1.2f, -5f),
                (23.6f, 0f, 18.8f, 1f, 16f), (24.4f, 0f, -16.4f, 1.1f, 20f), (22.4f, 0f, -24.2f, 1.2f, 3f)
            })
                Caja(obra, P(x, y, z), lado, g * Quaternion.Euler(0f, giro, 0f));
            foreach (var (x, z, tono) in new[] { (24.9f, 11.6f, Naranja), (24.5f, 12.2f, Rojo), (19f, 18f, Azul), (23.9f, -21.8f, Verde) })
                Barril(obra, P(x, 0f, z), tono);
            Barrera(obra, P(22f, 0f, 21.2f), g * Quaternion.Euler(0f, 8f, 0f), 2.8f);
            Barrera(obra, P(18.6f, 0f, -14.4f), g * Quaternion.Euler(0f, 84f, 0f), 2.8f);
            Farola(obra, P(25.4f, 0f, 7f), g * new Vector3(-0.96f, 0f, -0.28f), Calida);
            Farola(obra, P(25.4f, 0f, 22.6f), g * new Vector3(-0.9f, 0f, -0.44f), Calida);
        }

        // Naves que cierran el puerto por los otros dos lados.
        static void Fachada(Obra obra, Quaternion g)
        {
            const float alto = 6.8f;
            Vector3 P(float x, float y, float z) => g * new Vector3(x, y, z);
            var mira = g * Vector3.back;
            obra.Bloque("ladrillo", P(0f, alto / 2f, Mitad), new Vector3(61f, alto, 1f), g, 0.03f, -0.22f, corrida: false);
            obra.Bloque("hormigon", P(0f, 0.36f, Mitad), new Vector3(61f, 0.72f, 1.16f), g, 0.03f, -0.1f, corrida: false);
            obra.Bloque("hormigon", P(0f, alto + 0.1f, Mitad), new Vector3(61f, 0.36f, 1.4f), g, 0.04f, -0.1f, conBase: true, corrida: false);
            obra.Limite(P(0f, 9.5f, Mitad), new Vector3(62f, 6f, 1f));
            for (var k = 0; k <= 13; k++)
                obra.Bloque("ladrillo", P(-29.9f + k * 4.6f, alto / 2f, Mitad - 0.58f), new Vector3(0.66f, alto, 0.34f), g, 0.03f, -0.2f, new Color(0.85f, 0.85f, 0.85f));
            for (var k = 0; k < 13; k++)
            {
                var x = -27.6f + k * 4.6f;
                if (k % 2 == 0)
                {
                    Pegada(obra, "chapa", P(x, 2.2f, Mitad - 0.6f), mira, 2.9f, 3f, new[] { Azul, Verde, Rojo, Naranja, Rojo, Verde, Azul }[k / 2] * 0.8f, 0f);
                    foreach (var lado in new[] { -1f, 1f })
                        obra.Bloque("pintura", P(x + lado * 1.52f, 1.9f, Mitad - 0.58f), new Vector3(0.16f, 3.8f, 0.2f), g, 0.02f, -0.1f, Acero, choca: false);
                    obra.Bloque("pintura", P(x, 3.86f, Mitad - 0.6f), new Vector3(3.3f, 0.3f, 0.34f), g, 0.03f, -0.1f, Acero, choca: false, conBase: true);
                }
                foreach (var lado in new[] { -0.95f, 0.95f })
                {
                    if (k % 2 == 1)
                        Ventana(obra, P(x + lado, 2.7f, Mitad - 0.515f), mira, 1.2f, 1.7f, obra.Azar(0f, 1f) < 0.45f ? Calida * 0.6f : null);
                    Ventana(obra, P(x + lado, 5.4f, Mitad - 0.515f), mira, 1.3f, 0.95f, obra.Azar(0f, 1f) < 0.5f ? (obra.Azar(0f, 1f) < 0.7f ? Calida * 0.6f : Fria * 0.45f) : null);
                }
            }
            foreach (var x in new[] { -23f, 0f, 9.2f, 23f })
                Aplique(obra, P(x, 4.4f, Mitad - 0.5f), mira, x == 0f ? Fria : Calida, 52f, 13f);
        }

        // --- Luces, agua y cielo --------------------------------------------------------

        static void Brillos(Obra obra)
        {
            obra.Cupula(TexturasMapa.CieloDelPuerto);
            obra.Extra(Agua(), "LightWars/MapaAgua", m =>
            {
                m.SetColor("_Fondo", new Color(0.02f, 0.04f, 0.07f));
                m.SetColor("_Reflejo", new Color(0.3f, 0.38f, 0.56f));
                m.SetColor("_Brillo", new Color(0.8f, 0.92f, 1f));
            });

            obra.Luces(brillos, encendidas);
        }

        // El mar, a los dos lados del muelle.
        static Mesh Agua()
        {
            var (puntos, triangulos) = (new List<Vector3>(), new List<int>());
            const int cuadros = 10;
            foreach (var s in new[] { -1f, 1f })
            {
                var primero = puntos.Count;
                for (var j = 0; j <= cuadros; j++)
                for (var i = 0; i <= cuadros; i++)
                {
                    puntos.Add(new Vector3(s * Mathf.Lerp(Orilla, Orilla + 3f, i / (float)cuadros), NivelDelAgua, s * Mathf.Lerp(-37f, 37f, j / (float)cuadros)));
                    if (i == cuadros || j == cuadros)
                        continue;
                    var a = primero + j * (cuadros + 1) + i;
                    triangulos.AddRange(new[] { a, a + cuadros + 1, a + cuadros + 2, a, a + cuadros + 2, a + 1 });
                }
            }
            var malla = new Mesh { name = "agua", vertices = puntos.ToArray(), triangles = triangulos.ToArray() };
            malla.RecalculateBounds();
            return malla;
        }

        /// <summary>Vistas del mapa para revisarlo sin abrir el juego, y la foto de su tarjeta.</summary>
        public static void Fotos() => Obra.Fotos("puerto", new[]
        {
            ("1_inicio", new Vector3(0.6f, 1.6f, 20.8f), new Vector3(0f, 1.8f, 0f)),
            ("2_lado", new Vector3(-17.4f, 1.6f, 14f), new Vector3(0f, 1.5f, 2f)),
            ("3_arriba_centro", new Vector3(4f, 4.2f, 2.6f), new Vector3(-14f, 0.5f, 12f)),
            ("4_pasillo", new Vector3(-9.6f, 1.6f, 0f), new Vector3(8f, 1.4f, 0f)),
            ("5_almacen", new Vector3(6.4f, 1.6f, 6.6f), new Vector3(13f, 1.6f, 13f)),
            ("6_almacen_dentro", new Vector3(17.2f, 1.6f, 11.4f), new Vector3(8f, 1.3f, 17f)),
            ("7_barco", new Vector3(14.4f, 1.6f, -3f), new Vector3(24f, 4f, 9f)),
            ("8_agachado", new Vector3(-14.6f, 1.05f, 12.6f), new Vector3(-14f, 0.8f, 0f)),
            ("9_arriba", new Vector3(36f, 36f, -36f), new Vector3(0f, 0f, 0f)),
            ("a_patio", new Vector3(0.6f, 1.6f, 23.8f), new Vector3(14f, 1.8f, 30f)),
            ("b_pilas", new Vector3(9.6f, 4.2f, 30.4f), new Vector3(20f, 2.4f, 26f)),
            ("c_ribera", new Vector3(24f, 1.6f, 20f), new Vector3(22f, 2.4f, 0f)),
            ("d_grua", new Vector3(18f, 1.6f, -4f), new Vector3(24f, 5f, -12f)),
            ("e_almacen2", new Vector3(-5.4f, 1.6f, 26f), new Vector3(-12f, 1.8f, 29f)),
            ("f_salida", new Vector3(23.6f, 1.6f, 23.4f), new Vector3(17.6f, 1.6f, 13f))
        }, new Vector3(-3.2f, 2.1f, 17f), new Vector3(1.4f, 3.7f, 0f), 58f);
    }
}
