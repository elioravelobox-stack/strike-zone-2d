using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.EditorTools
{
    // Lo que le sale a cada arma con cada camuflaje, además de la cabeza si la lleva. Ánima está en PrepararRelieves.Epicos.cs.
    public static partial class PrepararRelieves
    {
        static float Al(System.Random azar, float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());

        static Vector3 Hacia(float grados) => Quaternion.Euler(0f, 0f, grados) * Vector3.up;

        /// <summary>Un camino en espiral pegado al cañón, de un sitio a otro.</summary>
        static List<Vector3> Espiral(Medida arma, float de, float a, float vueltas, float empieza, float separa, int trozos)
        {
            var camino = new List<Vector3>();
            for (var i = 0; i <= trozos; i++)
            {
                var t = i / (float)trozos;
                var (centro, d) = (new Vector3(arma.boca.x, arma.boca.y, Mathf.Lerp(de, a, t)), Hacia(empieza + 360f * vueltas * t));
                var lejos = arma.Toca(centro + d * 0.3f, -d) is { } toca ? Mathf.Clamp(Vector3.Dot(toca - centro, d), 0f, arma.Lados(centro.z) + 0.02f) : 0f;
                camino.Add(centro + d * (Mathf.Max(lejos, 0.008f) + separa));
            }
            for (var vez = 0; vez < 3; vez++)
                camino = camino.Select((c, i) => i == 0 || i == camino.Count - 1 ? c : (camino[i - 1] + c * 2f + camino[i + 1]) / 4f).ToList();
            return camino.Select(c => new Vector3(c.x, Mathf.Min(c.y, arma.Techo), c.z)).ToList();
        }

        // --- Jade: el cuerpo de la serpiente se enrosca en el cañón ------------------------------------

        static void Jade(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (jade, luz) = (new Color(0.012f, 0.05f, 0.03f), new Color(0.15f, 1f, 0.4f));
            var cabeza = Morder(arma, p);
            Ojos(halos, cabeza, V(0.07f, 0.014f, 0.036f), 0.07f, luz);
            var (desde, hasta) = (new Punta(arma).desde - 0.02f, cabeza.En(0f, 0f, -0.07f).z);
            if (hasta - desde > 0.03f)
            {
                var cuerpo = Espiral(arma, hasta, desde, Mathf.Clamp((hasta - desde) / 0.07f, 0.8f, 2.6f), 200f, 0.004f, 52);
                (p.patron, p.despierta) = (0.9f, 0f);
                p.VarillaPintada(cuerpo, t => Mathf.Lerp(0.0088f, 0.0015f, t * t) * (1f + 0.07f * Mathf.Abs(Mathf.Sin(t * 70f))), 9, t => p.De(jade * (0.8f + 0.5f * Mathf.Abs(Mathf.Sin(t * 35f))), 0.25f, 0.8f));
                p.patron = 0f;
                halos.Halo(cuerpo[26], 0.05f, luz, 0.14f, -0.6f);
            }
            // Plumas de piedra a lo largo del arma, apretadas hacia la culata.
            void Plantar(Vector3 raiz, Vector3 hacia, Vector3 normal, float largo) => Pluma(p, raiz + normal * 0.001f - hacia * (largo * 0.15f), hacia, normal, largo, largo * 0.2f, 0.06f, jade * Al(azar, 0.6f, 1.2f), luz);
            Sembrar(arma, azar, arma.Corta ? 4 : 7, -0.03f, arma.izquierda.position.z, 1.1f, _ => 5f, Plantar);
            if (!arma.Corta)
                Sembrar(arma, azar, 15, -0.33f, -0.08f, 1.9f, _ => 8f, Plantar);
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 5))
            {
                var hacia = new Vector3(k % 2 == 0 ? 0.15f : -0.15f, -0.7f, -1f).normalized;
                Pluma(p, raiz + Vector3.up * 0.005f, hacia, new Vector3(k % 2 == 0 ? 1f : -1f, 0.2f, 0f), 0.05f + 0.008f * k, 0.01f + 0.0013f * k, 0.1f, jade, luz);
            }
        }

        // --- Obsidiana: una espada de volcán -----------------------------------------------------------

        static void Obsidiana(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, cristal) = (new Color(0.6f, 0.2f, 1f), new Color(0.0065f, 0.005f, 0.012f));
            var (punta, fin) = (new Punta(arma), arma.boca.z);
            // Corona de filos en la boca. El de abajo es una bayoneta.
            foreach (var g in new[] { 180f, 152f, 208f, 122f, 238f, 90f, 270f, 58f, 302f })
            {
                if (arma.Alrededor(g, fin - 0.05f, out var n) is not { } raiz || raiz.y > arma.Techo)
                    continue;
                var abajo = Mathf.Pow(Mathf.InverseLerp(140f, 0f, Mathf.Abs(180f - g)), 2f);
                n = Hacia(g);
                var largo = Mathf.Lerp(0.062f, 0.15f, abajo);
                p.Astilla(raiz - n * 0.004f - Vector3.forward * 0.03f, arma.Bajo(raiz, Vector3.forward + n * Mathf.Lerp(0.5f, 0.16f, abajo), largo), n, largo, largo * 0.15f, largo * 0.06f, azar, cristal, luz);
                largo *= 0.62f;
                p.Astilla(raiz - n * 0.003f, arma.Bajo(raiz, Vector3.back + n * Mathf.Lerp(0.55f, 0.3f, abajo), largo), n, largo, largo * 0.18f, largo * 0.07f, azar, cristal, luz);
            }
            halos.Halo(new Vector3(arma.boca.x, arma.boca.y, fin - 0.05f), 0.06f, luz, 0.3f, -0.5f);

            // Los dientes de una macana: navajas en fila bajo el cañón y bajo la culata.
            var filas = arma.Corta ? 3 : Mathf.Clamp(Mathf.FloorToInt((fin - 0.08f - punta.desde) / 0.021f), 0, 9);
            for (var k = 0; k < filas; k++)
            {
                var z = Mathf.Lerp(punta.desde, fin - 0.085f, filas < 2 ? 0.5f : k / (filas - 1f));
                if (arma.Toca(new Vector3(arma.boca.x, -0.5f, z), Vector3.up) is not { } raiz || !arma.Libre(raiz))
                    continue;
                p.Astilla(raiz + Vector3.up * 0.004f, new Vector3(Al(azar, -0.12f, 0.12f), -1f, 0.45f), Vector3.right, Al(azar, 0.028f, 0.038f), 0.0105f, 0.003f, azar, cristal, luz);
            }
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 0 : 7))
            {
                p.Astilla(raiz + Vector3.up * 0.005f, new Vector3(0f, -1f, -0.75f), Vector3.right, 0.036f + 0.007f * k, 0.0125f + 0.001f * k, 0.0035f, azar, cristal, luz);
                if (k % 2 == 0)
                    halos.Halo(raiz, 0.024f, luz, 0.25f);
            }
            Erizar(arma, p, azar, arma.Corta ? 7 : 12, -0.03f, punta.desde, 1.4f, cristal, luz, _ => 4f);
            if (!arma.Corta)
                Erizar(arma, p, azar, 15, -0.33f, -0.08f, 2.4f, cristal, luz, _ => 5f);
            // Trozos que no llegaron a caer.
            var tope = Mathf.Min(0.056f, arma.Techo - arma.boca.y - 0.004f);
            for (var k = 0; k < 9 && tope > punta.grueso + 0.012f; k++)
            {
                p.Gira(punta.medio, Vector3.forward, k % 2 == 0 ? 7f : -5f);
                var d = Hacia(k * 40f + Al(azar, -12f, 12f));
                p.Astilla(punta.medio + d * Al(azar, punta.grueso + 0.012f, tope) + Vector3.forward * Al(azar, -0.09f, 0.05f), new Vector3(Al(azar, -0.4f, 0.4f), Al(azar, -0.4f, 0.4f), 1f), d, Al(azar, 0.012f, 0.024f), 0.0035f, 0.0014f, azar, cristal, luz);
            }
            p.Quieta();
        }

        // --- Hielo: el arma se queda dentro del glaciar ------------------------------------------------

        static void Hielo(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, hielo) = (new Color(0.3f, 0.8f, 1f), new Color(0.02f, 0.055f, 0.09f));
            var (punta, fin) = (new Punta(arma), arma.boca.z);
            void Cristal(Vector3 raiz, Vector3 hacia, Vector3 normal, float largo)
            {
                var ancho = 0.0028f + largo * 0.1f;
                hacia = arma.Bajo(raiz, hacia, largo);
                // Los gordos asomarían por la mira aunque su eje quede por debajo.
                if (raiz.y + Mathf.Max(0f, hacia.normalized.y * largo) + ancho * 0.8f < arma.Techo)
                    p.Prisma(raiz - normal * 0.003f, hacia, largo, ancho, 6, 0f, azar, hielo, luz, 0.65f);
            }
            // Un estallido de cristales detrás de la boca.
            for (var k = 0; k < 20; k++)
            {
                var g = k * 137.5f;
                if (arma.Alrededor(g, fin - Al(azar, 0.018f, 0.085f), out _) is not { } raiz || raiz.y > arma.Techo)
                    continue;
                var d = Hacia(g);
                Cristal(raiz, d * Al(azar, 0.5f, 1f) + Vector3.forward * Al(azar, -1.1f, 0.35f), d, Al(azar, 0.026f, 0.068f));
            }
            halos.Halo(new Vector3(arma.boca.x, arma.boca.y, fin - 0.05f), 0.075f, luz, 0.3f, -0.5f);
            // Carámbanos bajo el cañón y bajo la culata.
            void Carambano(Vector3 raiz, float largo)
            {
                var cae = raiz + new Vector3(Al(azar, -0.03f, 0.03f), -1f, Al(azar, -0.06f, 0.06f)) * largo;
                p.patron = 0.5f;
                p.VarillaPintada(Enumerable.Range(0, 7).Select(i => Vector3.Lerp(raiz + Vector3.up * 0.004f, cae, i / 6f)).ToArray(), t => Mathf.Lerp(0.0042f, 0.0004f, Mathf.Pow(t, 0.8f)) * (1f + 0.16f * Mathf.Sin(t * 23f)), 7,
                    t => p.De(Color.Lerp(hielo * 1.5f, new Color(0.14f, 0.28f, 0.38f), t), 0.1f, 0.96f));
                p.patron = 0f;
            }
            for (var z = punta.desde - 0.02f; z < fin - 0.02f; z += Al(azar, 0.008f, 0.02f))
                if (arma.Toca(new Vector3(arma.boca.x + Al(azar, -0.005f, 0.005f), -0.5f, z), Vector3.up) is { } raiz && arma.Libre(raiz))
                    Carambano(raiz, Al(azar, 0.014f, 0.055f));
            for (var z = -0.11f; z > -0.29f && !arma.Corta; z -= Al(azar, 0.01f, 0.02f))
                if (arma.Toca(new Vector3(arma.boca.x + Al(azar, -0.005f, 0.005f), -0.5f, z), Vector3.up) is { } raiz && raiz.y < arma.boca.y + 0.01f)
                    Carambano(raiz, Al(azar, 0.016f, 0.05f));
            Sembrar(arma, azar, arma.Corta ? 9 : 16, -0.03f, punta.desde + 0.03f, 0.8f, _ => 50f, Cristal);
            if (!arma.Corta)
                Sembrar(arma, azar, 26, -0.33f, -0.08f, 1.25f, _ => 42f, Cristal);
        }

        // --- Magma: columnas de basalto y lava que gotea ------------------------------------------------

        static void Magma(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, basalto) = (new Color(1f, 0.34f, 0.04f), new Color(0.017f, 0.0145f, 0.0135f));
            var cabeza = Morder(arma, p);
            Ojos(halos, cabeza, V(0.046f, 0.014f, 0.085f), 0.085f, luz);
            foreach (var cual in new[] { -1f, 1f })
                halos.Halo(cabeza.En(cual * 0.14f, 0.066f, 0.125f), 0.05f * cabeza.talla, luz, 0.55f);
            var (punta, hasta) = (new Punta(arma), cabeza.En(0f, 0f, -0.1f).z);
            void Columna(Vector3 raiz, Vector3 normal, float alto)
            {
                if (arma.Libre(raiz + normal * alto))
                    p.Prisma(raiz - normal * 0.002f, normal, alto, Al(azar, 0.0042f, 0.0068f), azar.NextDouble() < 0.5 ? 5 : 6, 1f, azar, basalto, luz, 0.9f);
            }
            for (var z = punta.desde - 0.02f; z < hasta; z += Mathf.Max(0.0105f, (hasta - punta.desde) / 16f))
            for (var k = 0; k < 7; k++)
            {
                var g = k * 51f + z * 2600f;
                if (azar.NextDouble() < 0.8 && arma.Alrededor(g, z, out _) is { } raiz && arma.Libre(raiz))
                    Columna(raiz, Hacia(g), Al(azar, 0.003f, 0.013f));
            }
            halos.Halo(new Vector3(arma.boca.x, arma.boca.y, (punta.desde + hasta) / 2f), 0.06f, luz, 0.18f, -0.7f);
            Sembrar(arma, azar, arma.Corta ? 8 : 15, -0.03f, arma.izquierda.position.z, 1f, _ => 0f, (raiz, _, normal, _) => Columna(raiz, normal, Al(azar, 0.003f, 0.008f)));
            if (!arma.Corta)
                for (var z = -0.3f; z < -0.1f; z += 0.0115f)
                for (var k = 0; k < 6; k++)
                    if (azar.NextDouble() < 0.72 && arma.Alrededor(k * 60f + z * 2600f, z, out var normal) is { } raiz && arma.Libre(raiz) && Mathf.Abs(normal.z) < 0.6f)
                        Columna(raiz, normal, Al(azar, 0.003f, 0.012f));
            // Goterones de lava
            void Gotea(Vector3 raiz, float largo)
            {
                p.despierta = 0.35f;
                p.VarillaPintada(Enumerable.Range(0, 7).Select(i => raiz + Vector3.up * 0.004f + Vector3.down * (largo * i / 6f)).ToArray(), t => t > 0.99f ? 0.0002f : 0.0022f * (1.25f - 1.1f * Mathf.Sin(t * 2.3f)) + 0.0015f * t, 7,
                    t => p.De(Color.Lerp(new Color(1f, 0.5f, 0.1f), new Color(0.5f, 0.05f, 0.01f), t * 0.8f), 0f, 0.5f, 0.95f));
                p.despierta = 0f;
                halos.Halo(raiz + Vector3.down * (largo * 0.9f), 0.014f, luz, 0.45f);
            }
            for (var z = punta.desde; z < hasta; z += Al(azar, 0.03f, 0.05f))
                if (arma.Toca(new Vector3(arma.boca.x, -0.5f, z), Vector3.up) is { } raiz && arma.Libre(raiz))
                    Gotea(raiz, Al(azar, 0.018f, 0.04f));
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 0 : 5))
                Gotea(raiz, Al(azar, 0.016f, 0.036f));
        }

        // --- Dragón: garras, sierra y cola -------------------------------------------------------------

        static void Dragon(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, escama, negro) = (new Color(1f, 0.52f, 0.06f), new Color(0.03f, 0.0055f, 0.006f), new Color(0.009f, 0.007f, 0.008f));
            var cabeza = Morder(arma, p);
            Ojos(halos, cabeza, V(0.056f, 0.021f, 0.062f), 0.065f, luz);
            halos.Halo(cabeza.En(0f, -0.05f, 0.02f), 0.13f * cabeza.talla, luz, 0.2f);
            var (punta, hasta) = (new Punta(arma), cabeza.En(0f, 0f, -0.1f).z);
            // El cuello: gorgueras de escamas afiladas, una detrás de otra.
            for (var vuelta = 0; vuelta < 5; vuelta++)
            {
                var z = hasta - 0.018f * vuelta + 0.01f;
                if (z < punta.desde)
                    break;
                for (var k = 0; k < 9; k++)
                {
                    var g = 20f + 40f * k + 20f * (vuelta % 2);
                    if (arma.Alrededor(g, z, out _) is not { } raiz || raiz.y > arma.Techo)
                        continue;
                    var (d, largo) = (Hacia(g), 0.034f - 0.002f * vuelta);
                    p.Astilla(raiz - d * 0.002f, arma.Bajo(raiz, Vector3.back + d * 0.34f, largo), d, largo, 0.0078f, 0.0026f, azar, escama, luz);
                }
            }
            // Dos garras que aprietan el cañón por delante de la mano.
            var agarra = Mathf.Min(punta.desde + 0.012f, hasta - 0.03f);
            var radio = Mathf.Min(arma.Grueso(agarra), arma.Lados(agarra) + 0.014f);
            foreach (var cual in new[] { -1f, 1f })
            for (var k = 0; k < 3 && agarra > punta.desde - 0.02f; k++)
            {
                var guia = new[] { 20f, 62f, 112f, 158f, 186f }.Select((g, i) =>
                {
                    var q = new Vector3(arma.boca.x, arma.boca.y, agarra + 0.014f * (k - 1) * (1f + 0.25f * i)) + Hacia(-cual * g) * (radio + new[] { 0.003f, 0.0075f, 0.0065f, 0.007f, -0.002f }[i]);
                    return new Vector3(q.x, Mathf.Min(q.y, arma.Techo), q.z);
                }).ToArray();
                p.patron = 0.7f;
                Cuerno(p, 0.0062f, 9, t => Color.Lerp(escama * 1.3f, negro, Mathf.InverseLerp(0.45f, 0.65f, t)), 0.6f, 0.7f, guia);
                p.patron = 0f;
            }
            Erizar(arma, p, azar, arma.Corta ? 8 : 14, -0.02f, arma.izquierda.position.z + 0.02f, 1f, escama, luz, _ => 6f);
            if (!arma.Corta)
                Erizar(arma, p, azar, 30, -0.33f, -0.08f, 1.5f, escama, luz, _ => 9f);
            // La cola: aletas bajo la culata, cada vez mayores.
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 7))
            {
                var (alto, abajo) = (0.026f + 0.0055f * k, new Vector3(0f, -1f, -0.9f).normalized);
                var lomo = Enumerable.Range(0, 5).Select(i => raiz + Vector3.up * 0.005f + abajo * (alto * i / 4f) + Vector3.back * (alto * 0.35f * Mathf.Pow(i / 4f, 2f))).ToArray();
                var filo = lomo.Select((l, i) => l + Vector3.forward * (new[] { 0.5f, 0.42f, 0.3f, 0.16f, 0f }[i] * alto)).ToArray();
                p.Cuchilla(filo, lomo, Vector3.right, 0.0032f, k % 2 == 0 ? escama * 1.2f : negro, luz, 0.9f);
                if (k % 2 == 0)
                    halos.Halo(raiz, 0.022f, luz, 0.28f);
            }
        }

        // --- Galaxia: anillos partidos que giran alrededor de la luz ------------------------------------

        static void Galaxia(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (rosa, azul, metalico) = (new Color(0.9f, 0.25f, 1f), new Color(0.2f, 0.4f, 1f), new Color(0.0085f, 0.0085f, 0.016f));
            var punta = new Punta(arma);
            var (medio, tope) = (punta.medio, Mathf.Min(0.056f, arma.Techo - arma.boca.y - 0.004f));
            halos.Halo(medio, 0.1f, azul, 0.4f, -0.6f);
            halos.Halo(medio, 0.05f, rosa, 0.5f, -0.2f);
            for (var k = 0; k < 4 && tope > punta.grueso + 0.014f; k++)
            {
                var radio = Mathf.Lerp(punta.grueso + 0.011f, tope - 0.004f, k / 3f);
                var eje = Quaternion.AngleAxis(97f * k, Vector3.forward) * Quaternion.AngleAxis(15f + 6f * k, Vector3.right) * Vector3.forward;
                var luz = k % 2 == 0 ? rosa : azul;
                p.Gira(medio, Vector3.forward, (k % 2 == 0 ? 1f : -1f) * (24f - 4f * k));
                for (var t = Al(azar, 0f, 0.1f); t < 0.97f;)
                {
                    var largo = Mathf.Min(Al(azar, 0.05f, 0.2f), 1f - t);
                    var trozos = Mathf.Max(2, Mathf.RoundToInt(largo * 30f));
                    var (ancho, alto) = (Al(azar, 0.004f, 0.007f), Al(azar, 0.006f, 0.013f));
                    p.De(metalico * Al(azar, 0.8f, 1.6f), 0.85f, 0.78f);
                    p.patron = 0.5f;
                    p.Aro(medio, eje, radio, ancho, alto, trozos, 0, 0f, t, t + largo);
                    (p.patron, p.despierta) = (0f, 0.6f);
                    p.De(luz, 0f, 0.5f, 1f);
                    p.Aro(medio, eje, radio - ancho / 2f, 0.0012f, alto * 0.45f, trozos, 0, 0f, t, t + largo);
                    p.despierta = 0f;
                    t += largo + Al(azar, 0.015f, 0.05f);
                }
                // Escombros entre anillo y anillo.
                for (var i = 0; i < 5; i++)
                {
                    var d = Quaternion.AngleAxis(Al(azar, 0f, 360f), eje) * Vector3.Cross(eje, Vector3.right).normalized;
                    p.Astilla(medio + d * Mathf.Min(radio + 0.005f, tope - 0.002f) + Vector3.forward * Al(azar, -0.03f, 0.03f), new Vector3(Al(azar, -1f, 1f), Al(azar, -1f, 1f), Al(azar, -1f, 1f)), d, Al(azar, 0.006f, 0.014f), 0.0026f, 0.0015f, azar, metalico, luz);
                }
            }
            p.Quieta();
            // Dos colas de cometa suben en espiral desde la mano.
            for (var k = 0; k < 2; k++)
            {
                var camino = Espiral(arma, punta.desde - 0.02f, medio.z + 0.02f, 1.5f, 180f * k + 90f, 0.0035f, 40);
                p.despierta = 0.45f;
                p.VarillaPintada(camino, t => 0.0003f + 0.0024f * t * Mathf.Sqrt(Mathf.Clamp01((1f - t) * 12f)), 5, t => p.De(Color.Lerp(azul * 0.4f, Color.Lerp(rosa, Color.white, 0.3f), t), 0f, 0.5f, 0.3f + 0.7f * t));
                p.despierta = 0f;
                halos.Halo(camino[38], 0.02f, rosa, 0.6f);
            }
            // El arma se va deshaciendo: placas que se despegan sin caerse.
            void Despegar(Vector3 raiz, Vector3 hacia, Vector3 normal, float largo)
            {
                raiz += normal * Al(azar, 0.002f, 0.008f);
                if (arma.Libre(raiz))
                    p.Astilla(raiz - hacia * (largo * 0.3f), hacia, normal, largo, largo * 0.28f, largo * 0.07f, azar, metalico, azar.NextDouble() < 0.5 ? rosa : azul);
            }
            Sembrar(arma, azar, arma.Corta ? 8 : 15, -0.03f, punta.desde, 1f, _ => 4f, Despegar);
            if (!arma.Corta)
                Sembrar(arma, azar, 26, -0.33f, -0.08f, 1.6f, _ => 8f, Despegar);
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 6))
                halos.Halo(raiz, 0.03f, k % 2 == 0 ? rosa : azul, 0.22f);
        }

        // --- Rayo: alas de halcón y cuatro puntas entre las que salta la corriente -----------------------

        static void Rayo(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, metalico) = (new Color(1f, 0.8f, 0.34f), new Color(0.013f, 0.0125f, 0.0145f));
            var (punta, fin) = (new Punta(arma), arma.boca.z);
            var agujas = new List<Vector3[]>();
            foreach (var g in new[] { 52f, 128f, 232f, 308f })
            {
                if (arma.Alrededor(g, fin - 0.07f, out _) is not { } raiz)
                    continue;
                var d = Hacia(g);
                raiz = new Vector3(raiz.x, Mathf.Min(raiz.y, arma.Techo - 0.004f), raiz.z);
                var eje = Enumerable.Range(0, 9).Select(i => i / 8f).Select(t =>
                {
                    var q = raiz + Vector3.forward * (0.118f * t - 0.008f) + d * (0.019f * Mathf.Sin(t * 2.5f) - 0.002f);
                    return new Vector3(q.x, Mathf.Min(q.y, arma.Techo - 0.003f), q.z);
                }).ToArray();
                float Ancho(int i) => 0.0068f * new[] { 0.7f, 1f, 1f, 0.9f, 0.82f, 0.7f, 0.56f, 0.38f, 0.02f }[i];
                p.Cuchilla(eje.Select((q, i) => q + d * Ancho(i)).ToArray(), eje.Select((q, i) => q - d * Ancho(i)).ToArray(), Vector3.Cross(Vector3.forward, d), 0.003f, metalico, luz, 1f);
                agujas.Add(eje);
            }
            for (var k = 0; k < agujas.Count; k++)
            {
                var (una, otra) = (agujas[k], agujas[(k + 1) % agujas.Count]);
                p.Chispazo(una[6], otra[6], 6, 0.0035f, 0.0007f, azar, luz);
                p.Chispazo(una[3], otra[4], 6, 0.0035f, 0.0006f, azar, luz);
            }
            halos.despierta = 0.8f;
            halos.Halo(new Vector3(arma.boca.x, arma.boca.y, fin), 0.07f, luz, 0.55f);
            halos.despierta = 0f;

            // Un ala a cada lado, recogida hacia atrás.
            var nace = fin - 0.072f;
            var cabe = Mathf.Clamp(nace - (arma.Corta ? 0.07f : arma.izquierda.position.z + 0.06f), 0.05f, 0.17f);
            foreach (var cual in new[] { -1f, 1f })
            {
                var hombro = new Vector3(arma.boca.x + cual * (arma.Lados(nace) - 0.002f), Mathf.Min(arma.boca.y + 0.004f, arma.Techo - 0.008f), nace);
                for (var k = 0; k < 6; k++)
                {
                    var largo = cabe * (1f - 0.11f * k);
                    var raiz = hombro + new Vector3(0f, -0.0042f * k, -0.004f * k);
                    var hacia = arma.Bajo(raiz, new Vector3(cual * (0.34f + 0.07f * k), 0.3f - 0.17f * k, -1f), largo);
                    var abajo = Vector3.ProjectOnPlane(Vector3.down, hacia).normalized;
                    var lomo = Enumerable.Range(0, 7).Select(i => i / 6f).Select(t => raiz + hacia * (largo * t) + abajo * (largo * 0.13f * t * t)).ToArray();
                    var filo = lomo.Select((l, i) => l + abajo * (largo * 0.01f + 0.0125f * new[] { 0.5f, 0.85f, 1f, 0.95f, 0.8f, 0.5f, 0f }[i]) - hacia * (i == 3 ? 0.004f : 0f)).ToArray();
                    p.Cuchilla(filo, lomo, Vector3.Cross(hacia, abajo), 0.0022f, metalico * (k % 2 == 0 ? 1.2f : 0.8f), luz, 0.9f);
                    if (k is 0 or 2 or 4)
                        p.Chispazo(raiz + hacia * (largo * 0.2f), raiz + hacia * (largo * 0.85f) + abajo * 0.012f, 7, 0.004f, 0.0006f, azar, luz);
                }
                halos.Halo(hombro, 0.03f, luz, 0.3f);
                // La corriente baja por el costado hasta la empuñadura.
                for (var k = 0; k < 3; k++)
                {
                    var (za, zb) = (Al(azar, 0.1f, 0.2f), Al(azar, 0.0f, 0.06f));
                    if (arma.Costado(cual, arma.boca.y + Al(azar, -0.015f, 0.012f), za) is { } a && arma.Costado(cual, arma.boca.y + Al(azar, -0.02f, 0.008f), zb) is { } b)
                        p.Chispazo(a + Vector3.right * (cual * 0.0025f), b + Vector3.right * (cual * 0.0025f), 9, 0.0035f, 0.0006f, azar, luz);
                }
            }
            Erizar(arma, p, azar, arma.Corta ? 6 : 10, -0.03f, punta.desde, 1.2f, metalico, luz, _ => 5f);
            if (!arma.Corta)
                Erizar(arma, p, azar, 16, -0.33f, -0.08f, 2.2f, metalico, luz, _ => 7f);
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 0 : 5))
            {
                var largo = 0.045f + 0.011f * k;
                var hacia = new Vector3(0f, -0.62f, -1f).normalized;
                var lomo = Enumerable.Range(0, 6).Select(i => raiz + Vector3.up * 0.005f + hacia * (largo * i / 5f) + Vector3.down * (largo * 0.12f * Mathf.Pow(i / 5f, 2f))).ToArray();
                p.Cuchilla(lomo.Select((l, i) => l + new Vector3(0f, -0.8f, 0.6f) * (0.012f * new[] { 0.7f, 1f, 0.95f, 0.75f, 0.45f, 0f }[i])).ToArray(), lomo, Vector3.right, 0.0024f, metalico, luz, 0.9f);
            }
        }

        // --- Núcleo: un reactor enjaulado que late ------------------------------------------------------

        static void Nucleo(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, metalico) = (new Color(0.62f, 1f, 0.1f), new Color(0.0135f, 0.0145f, 0.012f));
            var (punta, fin) = (new Punta(arma), arma.boca.z);
            var z = Mathf.Lerp(punta.desde, fin, arma.Corta ? 0.45f : 0.36f);
            var (grueso, techo) = (arma.Lados(z), arma.Techo - arma.boca.y);
            // Rodea el cañón; si no cabe bajo la mira, cuelga de él.
            var cuelga = techo < grueso + 0.012f;
            var radio = cuelga ? 0.019f : Mathf.Min(grueso + 0.017f, techo);
            var centro = new Vector3(arma.boca.x, arma.boca.y - (cuelga ? grueso + 0.02f : 0f), z);
            p.patron = 1f;
            p.De(metalico * 0.8f, 0.7f, 0.8f);
            p.Bola(centro, radio * 0.84f, 22);
            p.patron = 0f;
            halos.despierta = 0.55f;
            halos.Halo(centro, radio * 3.4f, luz, 0.75f, -0.1f);
            halos.despierta = 0f;
            foreach (var cual in new[] { -1f, 1f })
            {
                var sitio = centro + Vector3.forward * (cual * radio * 1.32f);
                p.De(metalico * 1.3f, 0.85f, 0.75f);
                p.patron = 0.5f;
                p.AroBajo(sitio, radio * 0.78f, radio * 0.34f, 0.0085f, 18, arma.Techo);
                p.patron = 0f;
                (p.despierta, p.color, p.metal, p.luce) = (0.5f, luz, 0f, 1f);
                p.AroBajo(sitio + Vector3.forward * (cual * 0.0052f), radio * 0.78f, radio * 0.13f, 0.0016f, 18, arma.Techo);
                p.despierta = 0f;
            }
            // La jaula: seis garras de un aro al otro.
            for (var k = 0; k < 6; k++)
            {
                var d = Hacia(30f + 60f * k);
                var arco = Enumerable.Range(0, 9).Select(i => Mathf.Lerp(-1.32f, 1.32f, i / 8f)).Select(t =>
                {
                    var q = centro + Vector3.forward * (t * radio) + d * (radio * Mathf.Lerp(0.82f, 1.06f, Mathf.Cos(t * 1.15f)));
                    return new Vector3(q.x, Mathf.Min(q.y, arma.Techo), q.z);
                }).ToArray();
                p.Cuchilla(arco.Select((q, i) => q + d * (q.y < arma.Techo - 0.005f ? 0.0055f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.15f, 0.85f, i / 8f)) : 0f)).ToArray(), arco.Select(q => q - d * 0.0015f).ToArray(), Vector3.Cross(Vector3.forward, d), 0.0036f, metalico, luz, 0.6f);
            }
            // Bobinas hasta la boca, cada vez más finas.
            var (desde, cuantas) = (centro.z + radio * 1.32f + 0.018f, 0);
            for (var ahi = desde; ahi < fin - 0.012f && cuantas < 8; ahi += 0.0195f, cuantas++)
            {
                var (sitio, r) = (new Vector3(arma.boca.x, arma.boca.y, ahi), arma.Lados(ahi));
                p.De(metalico * 1.2f, 0.85f, 0.78f);
                p.AroBajo(sitio, r + 0.0045f, 0.0085f, 0.0068f, 16, arma.Techo);
                (p.despierta, p.color, p.metal, p.luce) = (0.75f, luz * 0.8f, 0f, 0.8f);
                p.AroBajo(sitio + Vector3.forward * 0.005f, r + 0.0055f, 0.003f, 0.0022f, 16, arma.Techo);
                p.despierta = 0f;
                if (cuantas % 2 == 0)
                    halos.Halo(sitio, r + 0.024f, luz, 0.22f);
            }
            foreach (var cual in new[] { -1f, 1f })
            {
                // Mangueras del reactor al cajón.
                for (var k = 0; k < 2; k++)
                {
                    var llega = arma.Costado(cual, arma.boca.y - 0.006f - 0.012f * k, 0.085f) ?? new Vector3(cual * 0.02f, arma.boca.y - 0.01f, 0.085f);
                    var sale = centro + new Vector3(cual * radio * 0.72f, -radio * (0.1f + 0.45f * k), -radio * 1.4f);
                    var camino = Curva(new[] { sale, sale + new Vector3(cual * 0.006f, -0.004f, -0.02f), Vector3.Lerp(sale, llega, 0.5f) + new Vector3(cual * 0.009f, -0.006f * k, 0f), llega + new Vector3(cual * 0.005f, 0f, 0.016f), llega }, 30);
                    p.VarillaPintada(camino, _ => 0.0026f, 8, t =>
                    {
                        var arde = Mathf.Repeat(t * 9f, 1f) < 0.24f;
                        p.De(arde ? luz : metalico * 0.8f, arde ? 0f : 0.3f, 0.55f, arde ? 1f : 0f);
                        p.despierta = arde ? 0.6f : 0f;
                    });
                    p.despierta = 0f;
                }
                // Rejillas inclinadas en la culata.
                for (var k = 0; k < 7 && !arma.Corta; k++)
                {
                    var ahi = -0.095f - 0.026f * k;
                    if (EnCulata(arma, cual, 0.95f, ahi) is not { } alta || EnCulata(arma, cual, 0.1f, ahi - 0.014f) is not { } baja || Mathf.Abs(alta.x - baja.x) > 0.016f || (alta - baja).magnitude is < 0.016f or > 0.11f)
                        continue;
                    var fuera = Vector3.right * cual;
                    var lomo = Enumerable.Range(0, 5).Select(i => Vector3.Lerp(alta, baja, i / 4f) + fuera * 0.001f).ToArray();
                    p.Cuchilla(lomo.Select((l, i) => l + fuera * (0.0065f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.18f, 0.82f, i / 4f))) + Vector3.back * 0.009f).ToArray(), lomo, Vector3.Cross(alta - baja, fuera), 0.0022f, metalico * 1.1f, luz, 0.95f);
                }
            }
            Erizar(arma, p, azar, arma.Corta ? 5 : 8, -0.03f, arma.izquierda.position.z, 1f, metalico, luz, _ => 2f);
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 0 : 5))
                p.Astilla(raiz + Vector3.up * 0.006f, new Vector3(0f, -0.5f, -1f), Vector3.right, 0.048f + 0.006f * k, 0.012f, 0.004f, azar, metalico, luz);
        }

        // --- Osario: vértebras, costillas y huesos largos ------------------------------------------------

        static void Huesos(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, hueso, viejo) = (new Color(1f, 0.3f, 0.03f), new Color(0.18f, 0.14f, 0.09f), new Color(0.03f, 0.018f, 0.01f));
            var cabeza = Morder(arma, p);
            Ojos(halos, cabeza, V(0.058f, 0.014f, 0.03f), 0.085f, luz);
            halos.Halo(cabeza.En(0f, -0.03f, 0.03f), 0.12f * cabeza.talla, luz, 0.18f);
            var (desde, hasta) = (new Punta(arma).desde - 0.015f, cabeza.En(0f, 0f, -0.06f).z);
            var cuantas = Mathf.Clamp(Mathf.FloorToInt((hasta - desde) / 0.0165f), 0, 14);
            // El espinazo va por debajo del cañón, y de cada vértebra salen dos costillas que suben a abrazarlo.
            for (var k = 0; k < cuantas; k++)
            {
                var z = desde + 0.0165f * (k + 0.5f);
                var radio = Mathf.Min(arma.Grueso(z), arma.Lados(z) + 0.014f);
                var medio = new Vector3(arma.boca.x, arma.boca.y - radio - 0.005f, z);
                p.patron = 0.35f;
                p.De(hueso * Al(azar, 0.8f, 1.1f), 0.02f, 0.5f);
                p.VarillaPintada(Enumerable.Range(0, 7).Select(i => medio + Vector3.forward * (0.0068f * (i / 3f - 1f))).ToArray(), t => 0.0066f * Mathf.Lerp(0.72f, 1f, Mathf.Pow(Mathf.Abs(t * 2f - 1f), 1.5f)) * (t is < 0.01f or > 0.99f ? 0.3f : 1f), 9, t => p.De(Color.Lerp(hueso, viejo, Mathf.Pow(Mathf.Abs(t * 2f - 1f), 6f)), 0.02f, 0.5f));
                Color Gasta(float t) => Color.Lerp(hueso, viejo, t * 0.75f);
                Cuerno(p, 0.0036f, 7, Gasta, 0.02f, 0.5f, medio + Vector3.down * 0.003f, medio + new Vector3(0f, -0.0125f, -0.004f), medio + new Vector3(0f, -0.021f, -0.013f));
                foreach (var cual in new[] { -1f, 1f })
                {
                    if (k % 2 == 1)
                    {
                        Cuerno(p, 0.0032f, 7, Gasta, 0.02f, 0.5f, medio + Vector3.right * (cual * 0.004f), medio + new Vector3(cual * 0.0125f, -0.003f, -0.003f), medio + new Vector3(cual * 0.019f, -0.006f, -0.01f));
                        continue;
                    }
                    var guia = new[] { 168f, 128f, 88f, 50f, 24f }.Select((g, i) =>
                    {
                        var q = new Vector3(arma.boca.x, arma.boca.y, z - 0.005f * i) + Hacia(-cual * g) * (radio + new[] { 0.003f, 0.0095f, 0.0085f, 0.006f, 0.003f }[i]);
                        return new Vector3(q.x, Mathf.Min(q.y, arma.Techo), q.z);
                    }).ToArray();
                    Cuerno(p, 0.0036f, 7, Gasta, 0.02f, 0.5f, guia);
                }
                p.patron = 0f;
                if (k % 3 == 1)
                    halos.Halo(new Vector3(arma.boca.x, arma.boca.y, z), radio * 2.2f, luz, 0.15f, -0.9f);
            }
            // Huesos largos atados a la culata.
            void Largo(Vector3 a, Vector3 b, float grueso)
            {
                p.patron = 0.3f;
                p.VarillaPintada(Enumerable.Range(0, 15).Select(i => Vector3.Lerp(a, b, i / 14f) + Vector3.up * (0.004f * Mathf.Sin(Mathf.PI * i / 14f))).ToArray(),
                    t => grueso * (0.62f + 0.55f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 7f)) * (t is < 0.01f or > 0.99f ? 0.35f : 1f), 10, t => p.De(Color.Lerp(hueso, viejo, 0.85f * Mathf.Pow(Mathf.Abs(t * 2f - 1f), 5f) + 0.1f), 0.02f, 0.5f));
                p.patron = 0f;
            }
            foreach (var cual in new[] { -1f, 1f })
            {
                if (arma.Corta)
                    continue;
                foreach (var (alto, za, zb) in new[] { (0.86f, -0.085f, -0.195f), (0.5f, -0.11f, -0.235f), (0.14f, -0.13f, -0.25f) })
                    if (EnCulata(arma, cual, alto, za) is { } a && EnCulata(arma, cual, alto, zb) is { } b && Mathf.Abs(a.x - b.x) < 0.014f && Mathf.Abs(a.y - b.y) < 0.06f)
                        Largo(a + Vector3.right * (cual * 0.0025f), b + Vector3.right * (cual * 0.0025f), 0.0064f);
            }
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 7))
            {
                var (largo, x) = (0.034f + 0.006f * k, k % 2 == 0 ? 0.006f : -0.006f);
                p.patron = 0.3f;
                Cuerno(p, 0.0045f, 8, t => Color.Lerp(hueso, viejo, t * 0.8f), 0.02f, 0.5f, raiz + Vector3.up * 0.005f, raiz + new Vector3(x, -0.42f * largo, -0.2f * largo), raiz + new Vector3(x * 0.5f, -0.85f * largo, -0.75f * largo));
                p.patron = 0f;
            }
            // Púas de hueso roto donde quedó sitio.
            Erizar(arma, p, azar, arma.Corta ? 5 : 9, -0.02f, arma.izquierda.position.z, 0.9f, hueso * 0.6f, luz, _ => 8f);
        }

        // --- Vacío: un agujero en la boca del arma que se la está tragando --------------------------------

        static void Vacio(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (luz, metalico) = (new Color(0.72f, 0.68f, 1f), new Color(0.0045f, 0.0045f, 0.006f));
            var (punta, fin) = (new Punta(arma), arma.boca.z);
            var (grueso, techo) = (arma.Lados(fin - 0.03f), arma.Techo - arma.boca.y);
            var cuelga = techo < grueso + 0.01f;
            var radio = cuelga ? 0.02f : Mathf.Min(grueso + 0.014f, techo - 0.002f, 0.03f);
            var centro = new Vector3(arma.boca.x, arma.boca.y - (cuelga ? grueso + 0.021f : 0f), fin - 0.024f);
            // Negro del todo: no le llega ni el brillo.
            p.De(Color.black, 0f, 0f);
            p.Bola(centro, radio, 24);
            halos.Halo(centro, radio * 3.2f, luz, 0.75f, -1f);
            // El disco de lo que va cayendo, partido en arcos que corren más cuanto más cerca.
            var eje = new Vector3(0.24f, 1f, 0.3f).normalized;
            for (var k = 0; k < 5; k++)
            {
                var r = radio * (1.32f + 0.2f * k);
                p.Gira(centro, eje, 60f - 9f * k);
                for (var t = Al(azar, 0f, 0.15f); t < 0.95f;)
                {
                    var largo = Mathf.Min(Al(azar, 0.16f, 0.42f), 1f - t);
                    p.despierta = 0.2f + 0.14f * k;
                    p.De(Color.Lerp(Color.white, luz, 0.3f + 0.17f * k) * (1f - 0.15f * k), 0f, 0.5f, 1f);
                    p.Aro(centro, eje, r, radio * (0.11f - 0.014f * k), 0.0007f, Mathf.Max(3, Mathf.RoundToInt(largo * 44f)), 0, 0f, t, t + largo);
                    t += largo + Al(azar, 0.02f, 0.09f);
                }
            }
            p.despierta = 0f;
            p.Quieta();
            // Trozos del arma arrancados, apuntando hacia él y cada vez más pequeños.
            for (var k = 0; k < 30; k++)
            {
                var t = Mathf.Pow((k + 0.5f) / 30f, 0.8f);
                var z = Mathf.Lerp(punta.desde - 0.01f, fin - 0.055f, t);
                if (arma.Alrededor(k * 137.5f, z, out _) is not { } raiz)
                    continue;
                raiz += Hacia(k * 137.5f) * Al(azar, 0.003f, 0.017f);
                var largo = Mathf.Lerp(0.032f, 0.011f, t) * Al(azar, 0.7f, 1.2f);
                var hacia = (centro - raiz).normalized;
                if (arma.Libre(raiz) && arma.Libre(raiz + hacia * largo))
                    p.Astilla(raiz, hacia, Hacia(k * 137.5f), largo, largo * 0.2f, largo * 0.07f, azar, metalico, luz);
            }
            void Arrancar(Vector3 raiz, Vector3 hacia, Vector3 normal, float largo)
            {
                raiz += normal * Al(azar, 0.0015f, 0.011f);
                hacia = (Vector3.forward + normal * Al(azar, 0.05f, 0.4f)).normalized;
                if (arma.Libre(raiz) && arma.Libre(raiz + hacia * largo))
                    p.Astilla(raiz, hacia, normal, largo, largo * 0.25f, largo * 0.09f, azar, metalico, luz);
            }
            Sembrar(arma, azar, arma.Corta ? 9 : 16, -0.03f, punta.desde, 0.9f, _ => 0f, Arrancar);
            if (!arma.Corta)
                Sembrar(arma, azar, 30, -0.33f, -0.08f, 1.4f, _ => 0f, Arrancar);
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 6))
                p.Astilla(raiz + Vector3.down * (0.003f + 0.0015f * k), new Vector3(0f, -0.25f, 1f), Vector3.right, 0.03f + 0.003f * k, 0.008f, 0.003f, azar, metalico, luz);
        }

        // --- Eclipse: medias lunas afiladas con el borde en sangre ----------------------------------------

        static void Eclipse(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (sangre, metalico) = (new Color(1f, 0.05f, 0.05f), new Color(0.0105f, 0.007f, 0.008f));
            var (punta, fin) = (new Punta(arma), arma.boca.z);
            // Una luna: el filo por fuera, los cuernos hacia dentro y la luz por el canto de dentro.
            void Luna(Vector3 medio, Vector3 fuera, Vector3 largo, float radio, float gorda, float grueso, float abre, float ladea)
            {
                (fuera, largo) = (fuera.normalized, Vector3.ProjectOnPlane(largo, fuera).normalized);
                var (filo, lomo) = (new List<Vector3>(), new List<Vector3>());
                var pasos = radio < 0.018f ? 7 : radio < 0.035f ? 11 : 18;
                for (var i = 0; i <= pasos; i++)
                {
                    var t = i / (float)pasos;
                    var a = Mathf.Lerp(-abre, abre, t) + ladea;
                    var d = fuera * Mathf.Cos(a) + largo * Mathf.Sin(a);
                    var ancho = gorda * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp(t, 0.001f, 0.999f)), 0.8f);
                    var (f, l) = (medio + d * radio, medio + d * (radio - ancho));
                    (f.y, l.y) = (Mathf.Min(f.y, arma.Techo), Mathf.Min(l.y, arma.Techo));
                    filo.Add(f);
                    lomo.Add(l);
                }
                p.Cuchilla(filo, lomo, Vector3.Cross(fuera, largo), grueso, metalico, sangre, 1f);
            }
            var z = punta.medio.z + 0.03f;
            var (eje, lados) = (new Vector3(arma.boca.x, arma.boca.y, z), arma.Lados(z));
            var cabe = Mathf.Clamp(z - punta.desde, 0.035f, 0.075f);
            Luna(eje + Vector3.down * 0.004f, Vector3.down, Vector3.forward, cabe, cabe * 0.42f, 0.0045f, 1.75f, 0.12f);
            foreach (var cual in new[] { -1f, 1f })
            {
                var fuera = new Vector3(cual, 0.12f, 0f);
                Luna(eje + Vector3.back * 0.008f, fuera, Vector3.forward, Mathf.Max(cabe * 0.72f, lados + 0.016f), cabe * 0.24f, 0.0036f, 1.5f, -0.35f);
                Luna(eje + Vector3.back * 0.03f, new Vector3(cual, -0.75f, 0f), Vector3.forward, Mathf.Max(cabe * 0.85f, lados + 0.018f), cabe * 0.26f, 0.0036f, 1.3f, -0.5f);
            }
            // La corona: la luz se escapa por detrás de un aro negro.
            halos.Halo(eje, 0.12f, sangre, 0.5f, -1f);
            halos.Halo(eje, 0.06f, new Color(1f, 0.25f, 0.15f), 0.4f, -0.4f);
            p.De(metalico * 0.6f, 0.85f, 0.85f);
            p.AroBajo(eje, lados + 0.005f, 0.009f, 0.014f, 20, arma.Techo);
            (p.color, p.metal, p.luce, p.despierta) = (sangre, 0f, 1f, 0.3f);
            p.AroBajo(eje + Vector3.forward * 0.0078f, lados + 0.0075f, 0.0022f, 0.002f, 20, arma.Techo);
            p.AroBajo(eje + Vector3.back * 0.0078f, lados + 0.0075f, 0.0022f, 0.002f, 20, arma.Techo);
            (p.luce, p.despierta) = (0f, 0f);

            // Garfios en fila por el cañón, de la mano a la corona.
            for (var ahi = punta.desde; ahi < z - 0.03f; ahi += Mathf.Max(0.024f, (z - punta.desde) / 7f))
                foreach (var g in new[] { 75f, 135f, 225f, 285f })
                    if (arma.Alrededor(g, ahi, out _) is { } raiz && arma.Libre(raiz))
                        Luna(raiz + Hacia(g) * 0.001f + Vector3.back * 0.012f, Hacia(g), Vector3.forward, 0.0155f, 0.007f, 0.0016f, 0.85f, 0.35f);
            void Garfio(Vector3 raiz, Vector3 hacia, Vector3 normal, float largo)
            {
                if (arma.Libre(raiz + hacia * largo))
                    Luna(raiz - normal * (largo * 0.28f) + hacia * (largo * 0.3f), normal, hacia, largo * 0.55f, largo * 0.24f, largo * 0.05f, 1.05f, 0.25f);
            }
            Sembrar(arma, azar, arma.Corta ? 6 : 10, -0.03f, arma.izquierda.position.z, 1.1f, _ => 0f, Garfio);
            if (!arma.Corta)
                Sembrar(arma, azar, 18, -0.33f, -0.08f, 1.6f, _ => 0f, Garfio);
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 0 : 5))
            {
                var radio = 0.024f + 0.005f * k;
                Luna(raiz + new Vector3(0f, radio * 0.35f, 0f), new Vector3(0f, -1f, -0.5f), Vector3.forward, radio, radio * 0.42f, 0.0028f, 1.25f, -0.2f);
                if (k % 2 == 0)
                    halos.Halo(raiz, 0.026f, sangre, 0.25f);
            }
        }
    }
}
