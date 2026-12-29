using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.EditorTools
{
    // Los relieves de jade, obsidiana, hielo, magma y dragón. El de Galaxia está en PrepararRelieves.cs.
    public static partial class PrepararRelieves
    {
        static readonly Color Oro = new(0.95f, 0.6f, 0.17f), Hueso = new(0.78f, 0.7f, 0.55f), Negro = new(0.03f, 0.028f, 0.035f), Esmeralda = new(0.12f, 1f, 0.45f),
            Violeta = new(0.55f, 0.2f, 1f), Escarcha = new(0.35f, 0.85f, 1f), Lava = new(1f, 0.3f, 0.04f), LavaClara = new(1f, 0.68f, 0.2f), Hierro = new(0.1f, 0.09f, 0.09f);

        // --- Formas ------------------------------------------------------------------------------------

        internal static float Elipse(Vector3 p, Vector3 centro, Vector3 radios) =>
            (new Vector3((p.x - centro.x) / radios.x, (p.y - centro.y) / radios.y, (p.z - centro.z) / radios.z).magnitude - 1f) * Mathf.Min(radios.x, Mathf.Min(radios.y, radios.z));

        internal static float Junto(float a, float b, float k)
        {
            var h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        internal static float Quitar(float a, float b, float k) => -Junto(-a, b, k);

        internal static float Tramo(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            var t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude);
            return (p - Vector3.Lerp(a, b, t)).magnitude - Mathf.Lerp(ra, rb, t);
        }

        /// <summary>Una calavera sin mandíbula de radio uno, mirando hacia +Z.</summary>
        static float Calavera(Vector3 p)
        {
            var d = new Vector3(Mathf.Abs(p.x), p.y, p.z);
            var forma = Junto(Elipse(d, new(0f, 0.28f, -0.12f), new(0.7f, 0.68f, 0.84f)), Elipse(d, new(0f, -0.35f, 0.28f), new(0.44f, 0.46f, 0.46f)), 0.25f);
            forma = Junto(forma, Elipse(d, new(0.42f, -0.24f, 0.42f), new(0.2f, 0.13f, 0.24f)), 0.14f);
            forma = Junto(forma, Tramo(d, new(0.06f, 0.16f, 0.72f), new(0.5f, 0.24f, 0.5f), 0.085f, 0.07f), 0.1f);
            forma = Junto(forma, Elipse(d, new(0f, -0.74f, 0.38f), new(0.3f, 0.2f, 0.34f)), 0.1f);
            forma = Quitar(forma, Elipse(d, new(0.27f, -0.05f, 0.74f), new(0.19f, 0.17f, 0.3f)), 0.05f);
            forma = Quitar(forma, Elipse(new Vector3(d.x + Mathf.Max(0f, d.y + 0.3f) * 0.5f, d.y, d.z), new(0.02f, -0.38f, 0.8f), new(0.1f, 0.17f, 0.24f)), 0.03f);
            forma = Quitar(forma, Elipse(d, new(0.8f, 0.02f, 0.3f), new(0.2f, 0.26f, 0.32f)), 0.15f);
            // Los dientes.
            if (p.y < -0.62f && p.z > 0.2f)
                forma += 0.035f * Mathf.Pow(Mathf.Abs(Mathf.Cos(Mathf.Atan2(p.x, p.z - 0.2f) * 9f)), 8f);
            return forma;
        }

        internal static void PonerCalavera(Pieza p, Pieza halos, Pose donde, float radio, Color hueso, float metal, float patron, Color ojos)
        {
            p.Talla(Calavera, new(0f, 1.02f, 0f), new(0f, -1f, 0.32f), 1.5f, 30, 34, donde, radio, Vector3.forward, (q, n) =>
            {
                var hondo = Mathf.Min(Elipse(new Vector3(Mathf.Abs(q.x), q.y, q.z), new(0.27f, -0.05f, 0.62f), new(0.17f, 0.15f, 0.22f)), Elipse(q, new(0f, -0.4f, 0.62f), new(0.1f, 0.15f, 0.2f)));
                var oscuro = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(hondo * 9f + 0.35f));
                p.De(Color.Lerp(Negro, hueso * (0.75f + 0.35f * Mathf.Clamp01(n.y * 0.5f + 0.5f)), oscuro), metal * oscuro, 0.8f);
                p.patron = patron * oscuro;
            });
            p.patron = 0f;
            foreach (var lado in new[] { -1f, 1f })
            {
                var ojo = donde.position + donde.rotation * (new Vector3(lado * 0.27f, -0.06f, 0.58f) * radio);
                p.De(ojos, 0f, 0.6f, 1f);
                p.Bola(ojo, radio * 0.085f, 8);
                halos.Halo(ojo + donde.rotation * Vector3.forward * (radio * 0.15f), radio * 0.55f, ojos, 0.8f);
            }
        }

        /// <summary>Un cuerno, una garra o un colmillo: una curva que se afina.</summary>
        static void Cuerno(Pieza p, float grueso, int lados, Func<float, Color> color, float metal, float brillo, params Vector3[] guia)
        {
            var camino = Curva(guia, 4 * guia.Length);
            p.VarillaPintada(camino, t => Mathf.Max(0.0002f, grueso * Mathf.Pow(1f - t, 0.75f) * (1f + 0.1f * Mathf.Sin(t * 44f) * (1f - t))), lados, t => p.De(color(t), metal, brillo));
        }

        /// <summary>Una curva suave que pasa por los puntos.</summary>
        internal static List<Vector3> Curva(IReadOnlyList<Vector3> guia, int cuantos)
        {
            Vector3 En(int i) => guia[Mathf.Clamp(i, 0, guia.Count - 1)];
            return Enumerable.Range(0, cuantos + 1).Select(k =>
            {
                var t = k / (float)cuantos * (guia.Count - 1);
                var i = Mathf.Min((int)t, guia.Count - 2);
                t -= i;
                var (a, b, c, d) = (En(i - 1), En(i), En(i + 1), En(i + 2));
                return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
            }).ToList();
        }

        /// <summary>Una hoja plana, con las dos caras.</summary>
        static void Hoja(Pieza p, IReadOnlyList<Vector3> una, IReadOnlyList<Vector3> otra, Vector3 lado, float grueso, float bisel)
        {
            p.Plancha(una, otra, lado, grueso, bisel);
            p.Plancha(una, otra, -lado, grueso, bisel);
        }

        // --- Sitios ------------------------------------------------------------------------------------

        /// <summary>El final del cañón, donde va la pieza grande de cada diseño.</summary>
        readonly struct Punta
        {
            public readonly Vector3 medio;
            // Lo que ocupa el cañón, y cuánto cabe hasta la línea de la mira.
            public readonly float grueso, talla;
            // Si no cabe rodeando el cañón, la pieza cuelga debajo.
            public readonly bool cuelga;
            public readonly float desde;

            public Punta(Medida arma)
            {
                desde = arma.Corta ? 0.145f : arma.izquierda.position.z + 0.12f;
                var z = Mathf.Max(desde + 0.05f, arma.boca.z - 0.1f);
                medio = new Vector3(arma.boca.x, arma.boca.y, z);
                grueso = arma.Grueso(z);
                var libre = arma.Techo - arma.boca.y;
                cuelga = libre < 0.036f && grueso > 0.017f;
                talla = cuelga ? 0.8f : Mathf.Clamp(libre / 0.058f, 0.55f, 1f);
            }
        }

        /// <summary>Lo que se repite en cada costado: el sitio del medallón, apoyado en lo que más sobresale.</summary>
        static Vector3 Medallon(Medida arma, float cual)
        {
            var sitio = arma.Costado(cual, arma.boca.y - 0.012f, 0.1f) ?? new Vector3(cual * 0.02f, arma.boca.y - 0.012f, 0.1f);
            sitio.x = cual * new[] { (-0.02f, 0f), (0.02f, 0f), (0f, -0.02f), (0f, 0.02f), (0f, 0f) }
                .Select(d => arma.Costado(cual, sitio.y + d.Item1, sitio.z + d.Item2)).Where(t => t != null).Select(t => t.Value.x * cual).DefaultIfEmpty(0.02f).Max();
            return sitio;
        }

        /// <summary>De dónde cuelga cada pieza de la cresta: bajo la culata, o bajo el cañón si el arma es corta.</summary>
        static IEnumerable<(int k, Vector3 raiz)> Cresta(Medida arma, int cuantas)
        {
            for (var k = 0; k < cuantas; k++)
            {
                var z = arma.Corta ? Mathf.Lerp(0.15f, arma.boca.z - 0.03f, k / (cuantas - 1f)) : -0.115f - 0.15f * k / (cuantas - 1f);
                if (arma.Toca(new Vector3(arma.boca.x + (k % 2 == 0 ? 0.004f : -0.004f), -0.5f, z), Vector3.up) is { } raiz && raiz.y < arma.boca.y + 0.01f)
                    yield return (k, raiz);
            }
        }

        /// <summary>Dos cantoneras a lo largo de la culata.</summary>
        static void Cantoneras(Medida arma, Pieza p, float cual, Action plancha, Action filete, float diente)
        {
            var fuera = Vector3.right * cual;
            var zs = Enumerable.Range(0, 12).Select(i => Mathf.Lerp(-0.075f, -0.262f, i / 11f)).ToArray();
            foreach (var arriba in new[] { true, false })
            {
                var canto = zs.Select((f, i) => (EnCulata(arma, cual, arriba ? 1.18f : -0.18f, f), EnCulata(arma, cual, (arriba ? 0.84f : 0.16f) + (i % 3 == 0 ? 0f : arriba ? -diente : diente), f))).ToArray();
                foreach (var tramo in Seguidos(canto))
                {
                    plancha();
                    p.Plancha(tramo.Select(l => l.a).ToArray(), tramo.Select(l => l.b).ToArray(), fuera, 0.0035f, 0.0014f);
                    filete();
                    p.Varilla(tramo.Select(l => l.b + fuera * 0.0016f).ToArray(), _ => 0.0011f, 4);
                    p.patron = 0f;
                }
            }
        }

        // --- Jade: el ajuar de un rey ------------------------------------------------------------------

        static void Jade(Medida arma, Pieza p, Pieza halos)
        {
            var punta = new Punta(arma);
            var (medio, grueso, e) = (punta.medio, punta.grueso, punta.talla);
            var verde = new Color(0.03f, 0.4f, 0.23f);

            // El penacho: plumas de jade en abanico, abiertas por arriba para no tapar la mira.
            p.De(Oro, 1f, 0.85f);
            foreach (var (donde, ancho) in new[] { (-0.012f, 0.008f), (0.004f, 0.006f), (0.017f, 0.004f) })
                p.AroBajo(medio + Vector3.forward * donde, grueso + ancho * 0.5f + 0.002f, ancho, 0.011f, 24, arma.Techo);
            const int plumas = 13;
            for (var fila = 0; fila < 2; fila++)
            {
                for (var k = 0; k < plumas - fila; k++)
                {
                    var t = (k + fila * 0.5f) / (plumas - 1f);
                    var a = Mathf.Lerp(196f, 344f, t) * Mathf.Deg2Rad;
                    var hacia = new Vector3(Mathf.Cos(a), Mathf.Sin(a), fila == 0 ? -0.5f : -0.12f).normalized;
                    var ancha = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                    var largo = (fila == 0 ? 0.095f : 0.055f) * Mathf.Lerp(0.8f, 1f, Mathf.Sin(Mathf.PI * t)) * Mathf.Lerp(0.8f, 1f, e) * (k % 2 == 0 ? 1f : 0.86f);
                    var raiz = medio + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (grueso + 0.003f) + Vector3.forward * (fila == 0 ? -0.008f : 0.008f);
                    var (una, otra, nervio) = (new List<Vector3>(), new List<Vector3>(), new List<Vector3>());
                    var cara = Vector3.Cross(hacia, ancha).normalized;
                    for (var i = 0; i <= 7; i++)
                    {
                        var u = i / 7f;
                        var centro = raiz + hacia * (largo * u) - Vector3.forward * (0.026f * u * u);
                        var medida = (fila == 0 ? 0.0098f : 0.0075f) * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.16f, 0.985f, Mathf.Pow(u, 1.25f))), 0.8f);
                        una.Add(centro + ancha * medida);
                        otra.Add(centro - ancha * medida);
                        nervio.Add(centro);
                    }
                    p.De(fila == 0 ? verde : new Color(0.05f, 0.55f, 0.42f), 0.15f, 0.92f);
                    p.patron = 0.45f;
                    Hoja(p, una, otra, cara, 0.0013f, 0.0024f);
                    p.patron = 0f;
                    p.De(Oro, 1f, 0.85f);
                    foreach (var signo in new[] { -1f, 1f })
                        p.Varilla(nervio.Select(c => c + cara * (signo * 0.0014f)).ToArray(), u => 0.0011f * (1f - 0.7f * u), 3);
                    if (fila == 0)
                    {
                        p.De(Esmeralda, 0f, 0.9f, 0.9f);
                        p.Gema(nervio[7], hacia, 0.006f, 0.0028f);
                        if (k % 2 == 0)
                            halos.Halo(nervio[7], 0.02f, Esmeralda, 0.45f);
                    }
                }
            }

            foreach (var cual in new[] { -1f, 1f })
            {
                // Una calavera de jade en cada costado, dentro de una rueda escalonada que gira.
                var fuera = Vector3.right * cual;
                var sitio = Medallon(arma, cual);
                p.Quieta();
                p.De(new Color(0.01f, 0.05f, 0.035f), 0.3f, 0.9f);
                p.Aro(sitio + fuera * 0.001f, fuera, 0.0155f, 0.031f, 0.003f, 24);
                p.Gira(sitio, fuera, cual * 7f);
                p.De(Oro, 1f, 0.85f);
                p.Aro(sitio + fuera * 0.003f, fuera, 0.034f, 0.005f, 0.007f, 32, 4, 0.0045f);
                for (var k = 0; k < 8; k++)
                {
                    var d = Quaternion.AngleAxis(45f * k + 22.5f, fuera) * Vector3.up;
                    p.De(Esmeralda, 0f, 0.95f, 0.55f);
                    p.Gema(sitio + d * 0.0395f + fuera * 0.004f, d, 0.0075f, 0.0036f);
                }
                p.Quieta();
                PonerCalavera(p, halos, new Pose(sitio + fuera * 0.0015f + Vector3.up * 0.0025f, Quaternion.LookRotation(fuera, Vector3.up)), 0.0245f, new Color(0.1f, 0.62f, 0.38f), 0.1f, 0.4f, Esmeralda);
                // La corona, sobre la frente.
                for (var k = -2; k <= 2; k++)
                {
                    var d = Quaternion.AngleAxis(24f * k, fuera) * Vector3.up;
                    p.De(Oro, 1f, 0.85f);
                    p.Gema(sitio + d * 0.0225f + fuera * 0.0085f, d, 0.0088f - 0.0013f * Mathf.Abs(k), 0.0031f);
                }
                halos.Halo(sitio + fuera * 0.004f, 0.055f, Esmeralda, 0.35f);

                Cantoneras(arma, p, cual, () => p.De(Oro, 1f, 0.8f), () => p.De(Esmeralda, 0f, 0.8f, 0.6f), 0.16f);
                if (!arma.Corta && Maciza(arma, cual, 0.5f, -0.2f, 0.014f) is { } placa)
                {
                    // Una pirámide de peldaños, de frente.
                    for (var k = 0; k < 4; k++)
                    {
                        p.De(k % 2 == 0 ? Oro : verde, k % 2 == 0 ? 1f : 0.1f, 0.88f);
                        var (w, h) = (0.021f - 0.0048f * k, 0.017f - 0.0038f * k);
                        var b = placa + fuera * (0.0022f * k);
                        p.Plancha(new[] { b + new Vector3(0f, h, -w), b + new Vector3(0f, h, w) }, new[] { b + new Vector3(0f, -h, -w), b + new Vector3(0f, -h, w) }, fuera, 0.0032f, 0.0008f);
                    }
                    p.De(Esmeralda, 0f, 0.95f, 0.9f);
                    p.Gema(placa + fuera * 0.0105f, fuera, 0.004f, 0.0045f);
                    halos.Halo(placa + fuera * 0.011f, 0.03f, Esmeralda, 0.55f);
                }
            }

            // Colmillos de jade, con la raíz en oro.
            foreach (var (k, raiz) in Cresta(arma, 7))
            {
                var largo = (arma.Corta ? 0.022f : 0.032f) + 0.0055f * k;
                Cuerno(p, 0.0066f, 6, t => t < 0.2f ? Oro : Color.Lerp(new Color(0.16f, 0.72f, 0.45f), verde, t), 0.25f, 0.92f,
                    raiz + Vector3.up * 0.004f, raiz + new Vector3(0f, -largo * 0.55f, -largo * 0.2f), raiz + new Vector3(0f, -largo * 0.8f, -largo * 0.8f));
            }

            // Cuentas alrededor del cañón.
            if (!punta.cuelga && medio.z - punta.desde > 0.07f)
            {
                var ahi = new Vector3(medio.x, medio.y, medio.z - 0.05f);
                var radio = arma.Grueso(ahi.z) + 0.0035f;
                p.Gira(ahi, Vector3.forward, 10f);
                for (var k = 0; k < 10; k++)
                {
                    var d = Quaternion.Euler(0f, 0f, 36f * k) * Vector3.up;
                    p.De(k % 2 == 0 ? new Color(0.06f, 0.5f, 0.3f) : Oro, k % 2 == 0 ? 0f : 1f, 0.92f);
                    p.Bola(ahi + d * radio, 0.0036f, 6);
                }
                p.Quieta();
            }
        }

        // --- Obsidiana: el filo de la noche ------------------------------------------------------------

        static void Obsidiana(Medida arma, Pieza p, Pieza halos)
        {
            var punta = new Punta(arma);
            var (medio, grueso, e) = (punta.medio, punta.grueso, punta.talla);
            var cristal = new Color(0.06f, 0.045f, 0.11f);

            // Una hoja dentada bajo el cañón, que pasa de la boca.
            var (nace, acaba) = (punta.desde - (arma.Corta ? 0f : 0.01f), arma.boca.z + 0.055f);
            var (lomo, filo, vena) = (new List<Vector3>(), new List<Vector3>(), new List<Vector3>());
            const int tramos = 26;
            var bajo = 0f;
            for (var i = 0; i <= tramos; i++)
            {
                var t = i / (float)tramos;
                var z = Mathf.Lerp(nace, acaba, t);
                if (z < arma.boca.z - 0.004f)
                    bajo = Mathf.Max(0.004f, arma.boca.y - (arma.Toca(new Vector3(arma.boca.x, -0.5f, z), Vector3.up)?.y ?? arma.boca.y - bajo));
                var y = arma.boca.y - bajo * Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((t - 0.75f) * 4f)) + 0.002f;
                var ancha = 0.042f * Mathf.Lerp(0.85f, 1f, e) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Pow(t, 3.2f)), 0.8f) * Mathf.SmoothStep(0.25f, 1f, Mathf.Clamp01(t * 6f));
                var diente = i % 3 == 0 ? 0f : i % 3 == 1 ? 0.011f : 0.0045f;
                lomo.Add(new Vector3(arma.boca.x, y, z));
                filo.Add(new Vector3(arma.boca.x, y - Mathf.Max(0.0008f, ancha - diente * Mathf.Clamp01(ancha / 0.03f)), z - (i % 3 == 1 ? 0.003f : 0f)));
                vena.Add(new Vector3(arma.boca.x, y - 0.0055f * Mathf.Clamp01(ancha / 0.02f), z));
            }
            p.De(cristal, 0.55f, 0.97f);
            p.patron = 0.55f;
            Hoja(p, lomo, filo, Vector3.right, 0.0042f, 0.012f);
            p.patron = 0f;
            foreach (var cual in new[] { -1f, 1f })
            {
                p.De(Violeta, 0f, 0.8f, 0.95f);
                p.Varilla(vena.Select(v => v + Vector3.right * (cual * 0.0044f)).ToArray(), t => 0.0019f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.1f, 0.92f, t)), 3);
                p.De(Oro, 1f, 0.85f);
                p.Varilla(lomo.Take(tramos - 3).Select(v => v + new Vector3(cual * 0.0044f, -0.0012f, 0f)).ToArray(), _ => 0.0013f, 4);
            }
            for (var i = 3; i < tramos; i += 6)
                halos.Halo(vena[i], 0.034f, Violeta, 0.4f);

            // Lascas sueltas que dan vueltas alrededor de la boca.
            var tope = Mathf.Min(0.05f, arma.Techo - arma.boca.y - 0.006f);
            var radio = Mathf.Max(grueso + 0.013f, tope * 0.72f);
            var cabe = radio + 0.008f < tope;
            p.De(Oro, 1f, 0.85f);
            foreach (var donde in new[] { -0.03f, 0.03f })
                p.AroBajo(medio + Vector3.forward * donde, grueso + 0.004f, 0.006f, 0.007f, 18, arma.Techo);
            for (var k = 0; k < 9; k++)
            {
                var a = (cabe ? 40f * k : Mathf.Lerp(195f, 345f, k / 8f)) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                var z = medio + Vector3.forward * (-0.024f + 0.024f * (k % 3));
                if (cabe)
                {
                    p.Gira(z, Vector3.forward, k % 3 == 1 ? -14f : 11f);
                    halos.Gira(z, Vector3.forward, k % 3 == 1 ? -14f : 11f);
                }
                var raiz = z + d * radio;
                p.Cristal(raiz - (Vector3.forward * 0.016f), new Vector3(d.x * 0.18f, d.y * 0.18f, 1f), 0.03f + 0.004f * (k % 2), 0.0062f, new Color(0.24f, 0.08f, 0.5f), cristal);
                halos.Halo(z + d * (radio - 0.004f), 0.017f, Violeta, 0.5f);
            }
            p.Quieta();
            halos.Quieta();

            foreach (var cual in new[] { -1f, 1f })
            {
                // Un ojo: cuchillas que se cierran alrededor de una pupila encendida.
                var fuera = Vector3.right * cual;
                var sitio = Medallon(arma, cual);
                p.De(Oro, 1f, 0.85f);
                p.Aro(sitio + fuera * 0.003f, fuera, 0.0345f, 0.004f, 0.008f, 32, 8, 0.004f);
                p.De(Violeta, 0f, 0.7f, 0.85f);
                p.Aro(sitio + fuera * 0.0015f, fuera, 0.0135f, 0.027f, 0.002f, 24);
                p.Gira(sitio, fuera, cual * 5f);
                for (var k = 0; k < 9; k++)
                {
                    var g = Quaternion.AngleAxis(40f * k, fuera);
                    var (rad, tan) = (g * Vector3.up, Vector3.Cross(fuera, g * Vector3.up));
                    var alto = sitio + fuera * (0.003f + 0.0004f * (k % 3));
                    var (una, otra) = (new List<Vector3>(), new List<Vector3>());
                    for (var i = 0; i <= 5; i++)
                    {
                        var u = i / 5f;
                        var centro = alto + rad * Mathf.Lerp(0.0325f, 0.0095f, u) + tan * (0.013f * u);
                        var w = 0.0088f * (1f - u * 0.93f);
                        una.Add(centro + tan * w);
                        otra.Add(centro - tan * w);
                    }
                    p.De(cristal * (k % 2 == 0 ? 1.4f : 0.8f), 0.6f, 0.97f);
                    p.Plancha(una, otra, fuera, 0.0028f, 0.002f);
                }
                p.Quieta();
                p.De(new Color(0.78f, 0.55f, 1f), 0f, 0.9f, 1f);
                p.Gema(sitio + fuera * 0.004f, Vector3.up, 0.0115f, 0.0038f);
                halos.Halo(sitio + fuera * 0.008f, 0.046f, Violeta, 0.85f);

                Cantoneras(arma, p, cual, () => { p.De(cristal, 0.6f, 0.97f); p.patron = 0.5f; }, () => p.De(Oro, 1f, 0.85f), 0.22f);
                if (!arma.Corta)
                {
                    for (var k = 0; k < 6; k++)
                    {
                        if (EnCulata(arma, cual, k % 2 == 0 ? 0.62f : 0.36f, -0.105f - 0.025f * k) is not { } raiz)
                            continue;
                        p.Cristal(raiz, new Vector3(cual * 0.3f, k % 2 == 0 ? 0.12f : -0.12f, -1f), 0.036f + 0.003f * k, 0.0068f, new Color(0.24f, 0.08f, 0.5f), cristal);
                        if (k % 2 == 0)
                            halos.Halo(raiz + fuera * 0.003f, 0.026f, Violeta, 0.4f);
                    }
                }
            }
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 6))
            {
                p.Cristal(raiz, new Vector3(k % 2 == 0 ? 0.14f : -0.14f, -1f, -0.5f), 0.03f + 0.007f * k, 0.0082f, new Color(0.24f, 0.08f, 0.5f), cristal);
                halos.Halo(raiz, 0.028f, Violeta, 0.4f);
            }
        }

        // --- Hielo: la cornamenta del invierno ---------------------------------------------------------

        static void Hielo(Medida arma, Pieza p, Pieza halos)
        {
            var punta = new Punta(arma);
            var (medio, grueso, e) = (punta.medio, punta.grueso, punta.talla);
            var (claro, hondo, plata) = (new Color(0.55f, 0.85f, 1f), new Color(0.06f, 0.3f, 0.6f), new Color(0.5f, 0.6f, 0.72f));

            p.De(plata, 1f, 0.92f);
            p.AroBajo(medio, grueso + 0.0045f, 0.008f, 0.024f, 24, arma.Techo);
            p.De(Escarcha, 0f, 0.8f, 0.8f);
            p.AroBajo(medio + Vector3.forward * 0.0135f, grueso + 0.0045f, 0.004f, 0.003f, 24, arma.Techo);

            // Dos astas que nacen de la boca y se abren hacia los lados, sin pasar de la mira.
            foreach (var cual in new[] { -1f, 1f })
            {
                var raiz = medio + new Vector3(cual * (grueso + 0.004f), 0.002f, 0f);
                Vector3 En(float x, float y, float z) => raiz + new Vector3(cual * x, Mathf.Min(y, arma.Techo - raiz.y - 0.003f), z) * Mathf.Lerp(0.85f, 1f, e);
                Color Asta(float t) => Color.Lerp(hondo, new Color(0.9f, 0.98f, 1f), Mathf.Pow(t, 1.4f));
                Cuerno(p, 0.0072f, 6, Asta, 0.2f, 0.95f, En(0f, 0f, 0f), En(0.028f, 0.004f, -0.012f), En(0.05f, 0.016f, -0.045f), En(0.055f, 0.034f, -0.085f), En(0.046f, 0.045f, -0.12f));
                Cuerno(p, 0.0046f, 5, Asta, 0.2f, 0.95f, En(0.03f, 0.005f, -0.014f), En(0.05f, 0.012f, 0.012f), En(0.056f, 0.02f, 0.045f));
                Cuerno(p, 0.004f, 5, Asta, 0.2f, 0.95f, En(0.051f, 0.018f, -0.05f), En(0.072f, 0.02f, -0.045f), En(0.086f, 0.034f, -0.03f));
                Cuerno(p, 0.0036f, 5, Asta, 0.2f, 0.95f, En(0.055f, 0.031f, -0.08f), En(0.074f, 0.03f, -0.095f), En(0.088f, 0.036f, -0.1f));
                Cuerno(p, 0.0038f, 5, Asta, 0.2f, 0.95f, En(0.02f, 0.002f, -0.006f), En(0.034f, -0.016f, 0.012f), En(0.038f, -0.026f, 0.04f));
                foreach (var brote in new[] { En(0.056f, 0.02f, 0.045f), En(0.086f, 0.034f, -0.03f), En(0.046f, 0.045f, -0.12f) })
                    halos.Halo(brote, 0.018f, Escarcha, 0.5f);
                halos.Halo(raiz, 0.035f, Escarcha, 0.5f);
            }

            // Una corona de cristales hacia delante, solo por debajo.
            for (var k = 0; k < 9; k++)
            {
                var a = Mathf.Lerp(200f, 340f, k / 8f) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                p.Cristal(medio + d * (grueso + 0.002f) + Vector3.forward * 0.004f, d * (k % 2 == 0 ? 0.5f : 0.85f) + Vector3.forward, (k % 2 == 0 ? 0.062f : 0.04f) * Mathf.Lerp(0.8f, 1f, e), 0.0066f, Escarcha * 0.75f, claro);
            }

            // Carámbanos bajo el cañón.
            var colgados = arma.Corta ? 4 : 13;
            for (var k = 0; k < colgados; k++)
            {
                var z = Mathf.Lerp(punta.desde, medio.z - 0.012f, (k + 0.5f) / colgados);
                if (arma.Toca(new Vector3(arma.boca.x + (k % 3 - 1) * 0.004f, -0.5f, z), Vector3.up) is not { } raiz)
                    continue;
                var largo = 0.014f + 0.034f * Mathf.Abs(Mathf.Sin(k * 2.4f + 0.6f));
                p.Cristal(raiz + Vector3.up * 0.002f, new Vector3((k % 3 - 1) * 0.06f, -1f, 0.03f), largo, 0.0046f + largo * 0.05f, new Color(0.7f, 0.92f, 1f), Escarcha * 0.7f);
            }

            foreach (var cual in new[] { -1f, 1f })
            {
                // Un copo en cada costado: dos capas que giran al revés, con el corazón encendido.
                var fuera = Vector3.right * cual;
                var sitio = Medallon(arma, cual);
                p.Quieta();
                halos.Quieta();
                p.De(new Color(0.02f, 0.09f, 0.18f), 0.4f, 0.95f);
                p.Aro(sitio + fuera * 0.001f, fuera, 0.0165f, 0.033f, 0.003f, 24);
                p.De(plata, 1f, 0.92f);
                p.Aro(sitio + fuera * 0.003f, fuera, 0.0345f, 0.0035f, 0.0075f, 36, 6, 0.0055f);
                foreach (var (radio, alto, ritmo, gordo) in new[] { (0.031f, 0.0045f, 5f, 0.0017f), (0.019f, 0.0085f, -8f, 0.0014f) })
                {
                    p.Gira(sitio, fuera, cual * ritmo);
                    for (var k = 0; k < 6; k++)
                    {
                        var g = Quaternion.AngleAxis(60f * k + (alto > 0.006f ? 30f : 0f), fuera);
                        var (brazo, lado) = (g * Vector3.up, Vector3.Cross(fuera, g * Vector3.up));
                        var pie = sitio + fuera * alto;
                        p.De(new Color(0.75f, 0.94f, 1f), 0f, 0.95f, 0.3f);
                        p.Varilla(new[] { pie, pie + brazo * (radio * 0.6f), pie + brazo * radio }, t => gordo * (1f - 0.6f * t), 4);
                        foreach (var (donde, largo) in new[] { (0.42f, 0.34f), (0.68f, 0.24f) })
                        {
                            foreach (var signo in new[] { -1f, 1f })
                                p.Varilla(new[] { pie + brazo * (radio * donde), pie + brazo * (radio * (donde + largo * 0.65f)) + lado * (signo * radio * largo * 0.8f) }, t => gordo * (0.8f - 0.5f * t), 3);
                        }
                    }
                }
                p.Quieta();
                p.De(Escarcha, 0f, 0.9f, 1f);
                p.Gema(sitio + fuera * 0.0105f, fuera, 0.0055f, 0.0058f);
                halos.Halo(sitio + fuera * 0.012f, 0.045f, Escarcha, 0.85f);

                Cantoneras(arma, p, cual, () => p.De(plata, 1f, 0.92f), () => p.De(Escarcha, 0f, 0.8f, 0.8f), 0.12f);
                if (arma.Corta)
                    continue;
                // Un racimo de hielo que sale de la culata.
                for (var k = 0; k < 7; k++)
                {
                    if (EnCulata(arma, cual, 0.5f + 0.16f * Mathf.Sin(k * 2.1f), -0.19f - 0.011f * (k % 4)) is not { } raiz)
                        continue;
                    p.Cristal(raiz, new Vector3(cual * (0.75f - 0.06f * k), 0.75f * Mathf.Sin(k * 1.7f), -0.9f + 0.28f * k), 0.018f + 0.0045f * ((k * 3) % 5), 0.0062f, Escarcha * 0.7f, claro);
                }
                if (EnCulata(arma, cual, 0.5f, -0.2f) is { } racimo)
                    halos.Halo(racimo + fuera * 0.006f, 0.045f, Escarcha, 0.55f);
            }
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 8))
                p.Cristal(raiz, new Vector3(k % 2 == 0 ? 0.1f : -0.1f, -1f, -0.35f), 0.022f + 0.03f * Mathf.Abs(Mathf.Sin(k * 1.9f + 1f)), 0.0068f, new Color(0.7f, 0.92f, 1f), Escarcha * 0.7f);
        }

        // --- Magma: la fragua --------------------------------------------------------------------------

        static void Magma(Medida arma, Pieza p, Pieza halos)
        {
            var punta = new Punta(arma);
            var (medio, grueso, e) = (punta.medio, punta.grueso, punta.talla);
            var basalto = new Color(0.05f, 0.042f, 0.042f);

            // Una calavera de basalto bajo la boca, con los cuernos hacia delante.
            var radio = 0.031f * Mathf.Lerp(0.85f, 1f, e);
            var cabeza = new Vector3(medio.x, arma.boca.y - grueso - radio * 0.62f, arma.boca.z - radio * 1.55f);
            PonerCalavera(p, halos, new Pose(cabeza, Quaternion.Euler(8f, 0f, 0f)), radio, new Color(0.2f, 0.16f, 0.15f), 0.35f, 0.75f, LavaClara);
            halos.Halo(cabeza + new Vector3(0f, -radio * 0.35f, radio), radio * 1.1f, Lava, 0.6f);
            foreach (var cual in new[] { -1f, 1f })
            {
                Vector3 En(float x, float y, float z) => cabeza + new Vector3(cual * x, y, z) * radio;
                Color Cuerna(float t) => t > 0.74f ? Color.Lerp(basalto, LavaClara, (t - 0.74f) * 3f) : Color.Lerp(new Color(0.16f, 0.12f, 0.11f), basalto, t);
                Cuerno(p, radio * 0.27f, 8, Cuerna, 0.45f, 0.78f, En(0.5f, 0.42f, 0.1f), En(1.05f, 0.5f, -0.1f), En(1.5f, 0.15f, 0.35f), En(1.45f, -0.25f, 1.25f), En(1.1f, -0.2f, 2.1f));
                Cuerno(p, radio * 0.13f, 6, Cuerna, 0.45f, 0.78f, En(0.62f, -0.1f, 0.05f), En(1.05f, -0.35f, 0.1f), En(1.2f, -0.75f, 0.7f));
                halos.Halo(En(1.1f, -0.2f, 2.05f), 0.02f, Lava, 0.6f);
            }

            // Placas de roca que flotan sobre un tubo al rojo.
            var tubo = medio.z - 0.03f - punta.desde;
            if (!punta.cuelga && tubo > 0.05f)
            {
                var camino = Enumerable.Range(0, 9).Select(i => new Vector3(medio.x, medio.y, Mathf.Lerp(punta.desde + 0.004f, medio.z - 0.004f, i / 8f))).ToArray();
                var gordo = camino.Select(c => arma.Grueso(c.z)).OrderBy(g => g).ElementAt(4) + 0.0012f;
                // Si por ahí hay algo más gordo que el cañón, se verá solo donde asome.
                p.De(Lava, 0f, 0.5f, 0.85f);
                p.Varilla(camino, _ => gordo, 12);
                var filas = Mathf.Clamp(Mathf.RoundToInt(tubo / 0.034f), 2, 6);
                for (var f = 0; f < filas; f++)
                {
                    var z = Mathf.Lerp(camino[0].z, camino[8].z, (f + 0.5f) / filas);
                    for (var k = 0; k < 6; k++)
                    {
                        var g = Quaternion.Euler(0f, 0f, 60f * k + 30f * (f % 2));
                        var (d, w) = (g * Vector3.up, g * Vector3.right);
                        var alto = gordo + 0.0022f + 0.0016f * ((k * 7 + f * 3) % 4) / 3f;
                        if (medio.y + d.y * (alto + 0.006f) > arma.Techo)
                            continue;
                        var (media, ancho) = (tubo / filas * 0.43f, (gordo + 0.004f) * 0.5f);
                        var centro = new Vector3(medio.x, medio.y, z) + d * alto;
                        p.De(basalto * (1f + 0.5f * ((k + f) % 3)), 0.25f, 0.6f);
                        p.patron = 0.35f;
                        p.Plancha(new[] { centro - w * ancho - Vector3.forward * media * 0.8f, centro - w * (ancho * 0.8f), centro - w * ancho * 0.9f + Vector3.forward * media },
                            new[] { centro + w * ancho * 0.85f - Vector3.forward * media, centro + w * ancho, centro + w * ancho * 0.75f + Vector3.forward * media * 0.85f }, d, 0.0045f, 0.0018f);
                        p.patron = 0f;
                    }
                    halos.Halo(new Vector3(medio.x, medio.y, z), gordo * 3f, Lava, 0.35f);
                }
            }
            p.De(Hierro, 1f, 0.75f);
            p.AroBajo(medio + Vector3.forward * 0.012f, grueso + 0.005f, 0.009f, 0.02f, 16, arma.Techo);

            foreach (var cual in new[] { -1f, 1f })
            {
                // Una rueda de fragua que gira alrededor del fuego.
                var fuera = Vector3.right * cual;
                var sitio = Medallon(arma, cual);
                p.Quieta();
                p.De(Lava, 0f, 0.5f, 0.9f);
                p.Aro(sitio + fuera * 0.0012f, fuera, 0.0155f, 0.031f, 0.002f, 24);
                p.De(Hierro, 1f, 0.75f);
                p.Aro(sitio + fuera * 0.003f, fuera, 0.0355f, 0.006f, 0.009f, 24, 3, 0.004f);
                p.Gira(sitio, fuera, cual * 16f);
                p.Aro(sitio + fuera * 0.0045f, fuera, 0.0265f, 0.0045f, 0.006f, 24, 2, 0.0035f);
                p.Aro(sitio + fuera * 0.006f, fuera, 0.0095f, 0.0055f, 0.008f, 12);
                for (var k = 0; k < 6; k++)
                {
                    var g = Quaternion.AngleAxis(60f * k, fuera);
                    var (rad, tan) = (g * Vector3.up, Vector3.Cross(fuera, g * Vector3.up));
                    var alto = sitio + fuera * 0.0035f;
                    p.Plancha(new[] { alto + rad * 0.01f + tan * 0.0026f, alto + rad * 0.018f + tan * 0.007f, alto + rad * 0.0255f + tan * 0.0085f },
                        new[] { alto + rad * 0.01f - tan * 0.0026f, alto + rad * 0.018f + tan * 0.0015f, alto + rad * 0.0255f + tan * 0.004f }, fuera, 0.0035f, 0.0009f);
                }
                p.Quieta();
                p.De(LavaClara, 0f, 0.5f, 1f);
                p.Bola(sitio + fuera * 0.0065f, 0.0072f, 10);
                halos.Halo(sitio + fuera * 0.01f, 0.052f, Lava, 0.95f);

                // Una cadena de la calavera a la rueda.
                if (!arma.Corta)
                {
                    var (de, a) = (cabeza + new Vector3(cual * radio * 0.75f, -radio * 0.1f, -radio * 0.4f), sitio + new Vector3(cual * 0.003f, -0.03f, 0.03f));
                    var medida = Vector3.Distance(de, a);
                    var guia = Curva(new[] { de, Vector3.Lerp(de, a, 0.5f) + new Vector3(cual * 0.012f, -medida * 0.12f, 0f), a }, 40);
                    var eslabones = Mathf.Clamp(Mathf.RoundToInt(medida / 0.0135f), 8, 32);
                    for (var k = 0; k < eslabones; k++)
                    {
                        var t = (k + 0.5f) / eslabones * 40f;
                        var i = Mathf.Min((int)t, 39);
                        var (centro, va) = (Vector3.Lerp(guia[i], guia[i + 1], t - i), (guia[i + 1] - guia[i]).normalized);
                        p.De(Hierro * 1.5f, 1f, 0.8f);
                        p.Aro(centro, k % 2 == 0 ? Vector3.Cross(va, Vector3.up) : Vector3.Cross(va, Vector3.Cross(va, Vector3.up)), 0.0066f, 0.0026f, 0.0026f, 8);
                    }
                }
                Cantoneras(arma, p, cual, () => { p.De(basalto, 0.4f, 0.7f); p.patron = 0.6f; }, () => p.De(Lava, 0f, 0.5f, 0.95f), 0.2f);
                if (arma.Corta)
                    continue;
                for (var k = 0; k < 5; k++)
                {
                    if (EnCulata(arma, cual, 0.5f, -0.1f - 0.032f * k) is not { } roca)
                        continue;
                    // Remaches de roca con una brasa dentro.
                    p.De(Hierro, 1f, 0.75f);
                    p.Aro(roca + fuera * 0.001f, fuera, 0.0068f, 0.0034f, 0.0045f, 8);
                    p.De(LavaClara, 0f, 0.5f, 1f);
                    p.Bola(roca + fuera * 0.0005f, 0.0042f, 8);
                    halos.Halo(roca + fuera * 0.003f, 0.02f, Lava, 0.6f);
                }
            }
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 7))
            {
                p.Cristal(raiz, new Vector3(k % 2 == 0 ? 0.12f : -0.12f, -1f, -0.75f), 0.026f + 0.006f * k, 0.0088f, Lava, basalto);
                halos.Halo(raiz, 0.026f, Lava, 0.45f);
            }
        }

        // --- Dragón: muerde el cañón -------------------------------------------------------------------

        static void Dragon(Medida arma, Pieza p, Pieza halos)
        {
            var punta = new Punta(arma);
            var (grueso, e) = (punta.grueso, punta.talla);
            var (rojo, cuerno) = (new Color(0.42f, 0.02f, 0.025f), new Color(0.13f, 0.085f, 0.07f));
            // La cabeza rodea el cañón y la boca del arma le sale por la suya.
            var centro = new Vector3(arma.boca.x, arma.boca.y - (punta.cuelga ? grueso + 0.02f : 0f), arma.boca.z - 0.012f - 0.075f * e);
            Vector3 En(float x, float y, float z) => centro + new Vector3(x, y, z) * e;
            var gordo = Mathf.Clamp(grueso / e - 0.009f, 0f, 0.012f);

            float Arriba(Vector3 q)
            {
                var d = new Vector3(Mathf.Max(0f, Mathf.Abs(q.x) - gordo * 0.6f), q.y - gordo * 0.5f, q.z);
                var forma = Junto(Elipse(d, new(0f, 0.012f, -0.034f), new(0.031f, 0.027f, 0.042f)), Elipse(d, new(0f, 0.008f, 0.026f), new(0.0205f, 0.0165f, 0.052f)), 0.02f);
                forma = Junto(forma, Elipse(d, new(0.0095f, 0.017f, 0.066f), new(0.0085f, 0.0075f, 0.011f)), 0.008f);
                forma = Junto(forma, Tramo(d, new(0.01f, 0.024f, 0.03f), new(0.029f, 0.034f, -0.032f), 0.0045f, 0.0075f), 0.007f);
                forma = Junto(forma, Tramo(d, new(0.02f, 0.002f, 0.012f), new(0.034f, 0.004f, -0.045f), 0.005f, 0.009f), 0.01f);
                forma = Junto(forma, Tramo(d, new(0f, 0.026f, 0.05f), new(0f, 0.038f, -0.05f), 0.0025f, 0.005f), 0.006f);
                forma = Quitar(forma, Elipse(d, new(0.0275f, 0.0195f, -0.006f), new(0.011f, 0.0075f, 0.0135f)), 0.003f);
                forma = Quitar(forma, Elipse(d, new(0.0115f, 0.019f, 0.077f), new(0.0035f, 0.003f, 0.007f)), 0.002f);
                // La línea de la boca sube hacia el hocico y termina en pico.
                var labio = -0.004f + 0.006f * Mathf.Sin(Mathf.Clamp01((q.z + 0.03f) / 0.1f) * Mathf.PI) - 0.007f * Mathf.Clamp01((q.z - 0.055f) / 0.02f);
                return Mathf.Max(forma, labio - q.y);
            }
            void Escamas(Vector3 q, Vector3 n)
            {
                var filo = Mathf.Clamp01((n.y - 0.75f) * 3f) * Mathf.Clamp01((0.006f - Mathf.Abs(q.x)) * 300f);
                var cuenca = Mathf.Clamp01(1f - Elipse(new Vector3(Mathf.Abs(q.x), q.y, q.z), new(0.026f + gordo * 0.6f, 0.0195f + gordo * 0.5f, -0.006f), new(0.0105f, 0.007f, 0.013f)) * 700f);
                var c = Color.Lerp(rojo * (0.65f + 0.75f * Mathf.Clamp01(n.y * 0.6f + 0.4f)), Oro * 0.8f, filo);
                p.De(Color.Lerp(c, Negro, cuenca), 0.35f + 0.6f * filo, 0.82f);
                p.patron = 0.72f * (1f - filo) * (1f - cuenca);
            }
            p.Talla(Arriba, new(0f, 0.006f, -0.079f), new(0f, 0.006f, 0.081f), 0.07f, 46, 34, new Pose(centro, Quaternion.identity), e, Vector3.up, Escamas);
            // La mandíbula, abierta.
            var abre = Quaternion.Euler(17f, 0f, 0f);
            float Abajo(Vector3 q)
            {
                var d = new Vector3(Mathf.Max(0f, Mathf.Abs(q.x) - gordo * 0.6f), q.y, q.z);
                var forma = Junto(Elipse(d, new(0f, -0.006f, 0.05f), new(0.0165f, 0.0095f, 0.056f)), Elipse(d, new(0.018f, -0.002f, 0.004f), new(0.0095f, 0.014f, 0.024f)), 0.012f);
                forma = Junto(forma, Tramo(d, new(0f, -0.012f, 0.1f), new(0f, -0.024f, 0.088f), 0.004f, 0.0012f), 0.006f);
                return Mathf.Max(forma, q.y - 0.0045f);
            }
            var quijada = new Pose(centro + new Vector3(0f, -0.011f - gordo * 0.6f, -0.032f) * e, abre);
            p.Talla(Abajo, new(0f, -0.006f, -0.022f), new(0f, -0.006f, 0.108f), 0.05f, 30, 24, quijada, e, Vector3.up, Escamas);
            p.patron = 0f;

            Color Cuerna(float t) => Color.Lerp(cuerno, t > 0.8f ? Oro : new Color(0.32f, 0.2f, 0.14f), t);
            foreach (var cual in new[] { -1f, 1f })
            {
                var g = gordo * 0.6f;
                float Alto(float y) => Mathf.Min(y + gordo * 0.5f, (arma.Techo - centro.y) / e - 0.003f);
                // Colmillos.
                for (var k = 0; k < 7; k++)
                {
                    var z = 0.069f - 0.0125f * k;
                    var largo = k == 1 ? 0.0165f : 0.0085f + 0.0025f * (k % 2);
                    var x = Mathf.Lerp(0.0095f, 0.02f, Mathf.Sqrt(k / 6f)) + g;
                    Cuerno(p, 0.0026f * e, 5, t => Color.Lerp(Hueso * 0.7f, Hueso * 1.15f, t), 0f, 0.85f, En(cual * x, 0.004f, z), En(cual * (x + 0.001f), 0.002f - largo * 0.5f, z - 0.0005f), En(cual * x, 0.002f - largo, z - 0.004f));
                    if (k == 6)
                        continue;
                    var (pie, sube) = (new Vector3(cual * (x - 0.002f), 0.002f, 0.098f - 0.0135f * k), k == 1 ? 0.0145f : 0.0085f);
                    Vector3 Quijada(Vector3 q) => quijada.position + quijada.rotation * q * e;
                    Cuerno(p, 0.0023f * e, 5, t => Color.Lerp(Hueso * 0.7f, Hueso * 1.15f, t), 0f, 0.85f, Quijada(pie), Quijada(pie + new Vector3(cual * 0.001f, sube * 0.5f, 0f)), Quijada(pie + new Vector3(0f, sube, -0.003f)));
                }
                // Los cuernos, echados hacia atrás.
                Cuerno(p, 0.0092f * e, 8, Cuerna, 0.35f, 0.82f, En(cual * (0.019f + g), Alto(0.026f), -0.048f), En(cual * (0.034f + g), Alto(0.041f), -0.075f), En(cual * (0.05f + g), Alto(0.043f), -0.112f), En(cual * (0.052f + g), Alto(0.03f), -0.15f), En(cual * (0.043f + g), Alto(0.026f), -0.178f));
                Cuerno(p, 0.0058f * e, 7, Cuerna, 0.35f, 0.82f, En(cual * (0.029f + g), 0.012f, -0.05f), En(cual * (0.049f + g), 0.013f, -0.066f), En(cual * (0.064f + g), 0.004f, -0.1f));
                Cuerno(p, 0.0045f * e, 6, Cuerna, 0.35f, 0.82f, En(cual * (0.03f + g), 0f, -0.045f), En(cual * (0.047f + g), -0.009f, -0.056f), En(cual * (0.056f + g), -0.024f, -0.078f));
                Cuerno(p, 0.0036f * e, 6, Cuerna, 0.35f, 0.82f, En(cual * (0.02f + g), -0.014f, -0.03f), En(cual * (0.031f + g), -0.03f, -0.04f), En(cual * (0.034f + g), -0.042f, -0.062f));
                // Ojos con la pupila rasgada.
                var ojo = En(cual * (0.0245f + g), 0.0195f + gordo * 0.5f, -0.005f);
                p.De(LavaClara, 0f, 0.8f, 1f);
                p.Bola(ojo, 0.0062f * e, 10);
                p.De(Negro, 0f, 0.9f);
                p.Gema(ojo + new Vector3(cual * 0.0052f, 0.0008f, 0.0022f) * e, Vector3.up, 0.0048f * e, 0.0013f * e);
                halos.Halo(ojo + Vector3.right * (cual * 0.006f), 0.026f, Lava, 0.85f);
            }
            // El fuego de la garganta.
            halos.Halo(En(0f, -0.012f, 0.01f), 0.05f * e, Lava, 0.8f);
            halos.Halo(En(0f, -0.013f, 0.05f), 0.036f * e, LavaClara, 0.5f);

            // El cuello: placas montadas alrededor del cañón, hasta la mano.
            var cuello = centro.z - 0.075f * e;
            for (var k = 0; !punta.cuelga && k < 5 && cuello - 0.021f * k > punta.desde + 0.01f; k++)
            {
                var z = cuello - 0.021f * k;
                var r = Mathf.Max(arma.Grueso(z), arma.Grueso(z - 0.012f));
                for (var i = 0; i < 7; i++)
                {
                    var a = Mathf.Lerp(190f, 350f, i / 6f) * Mathf.Deg2Rad;
                    var (d, w) = (new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f));
                    var pie = new Vector3(arma.boca.x, arma.boca.y, z) + d * (r + 0.002f);
                    var va = (Vector3.back + d * 0.3f).normalized;
                    var ancho = (r + 0.008f) * 0.3f;
                    p.De(rojo, 0.4f, 0.82f);
                    p.patron = 0.5f;
                    Hoja(p, new[] { pie + w * ancho * 0.8f, pie + va * 0.013f + w * ancho, pie + va * 0.027f + w * 0.0006f }, new[] { pie - w * ancho * 0.8f, pie + va * 0.013f - w * ancho, pie + va * 0.027f - w * 0.0006f }, Vector3.Cross(va, w).normalized, 0.0014f, 0.002f);
                    p.patron = 0f;
                }
            }

            foreach (var cual in new[] { -1f, 1f })
            {
                // Una garra que aprieta una perla de fuego.
                var fuera = Vector3.right * cual;
                var sitio = Medallon(arma, cual);
                p.De(Oro, 1f, 0.85f);
                p.Aro(sitio + fuera * 0.002f, fuera, 0.0335f, 0.006f, 0.006f, 30, 5, 0.0035f);
                p.De(rojo * 0.5f, 0.5f, 0.85f);
                p.patron = 0.6f;
                p.Aro(sitio + fuera * 0.001f, fuera, 0.0155f, 0.031f, 0.003f, 24);
                p.patron = 0f;
                var perla = sitio + fuera * 0.0125f;
                p.Gira(perla, new Vector3(0f, 1f, 0.3f), 12f);
                p.De(Color.white, 0f, 0.9f, 0.9f);
                p.Bola(perla, 0.0135f, 14, t => Color.Lerp(Lava, LavaClara, 0.5f + 0.5f * Mathf.Sin(t * 26f)));
                p.Quieta();
                halos.Halo(perla + fuera * 0.006f, 0.055f, Lava, 0.9f);
                for (var k = 0; k < 5; k++)
                {
                    var d = Quaternion.AngleAxis(k == 4 ? 180f : -66f + 44f * k, fuera) * Vector3.up;
                    Cuerno(p, 0.0064f, 7, t => t < 0.45f ? Color.Lerp(rojo, rojo * 0.6f, t * 2f) : Color.Lerp(cuerno, Hueso, (t - 0.45f) * 1.6f), 0.3f, 0.85f,
                        sitio + d * 0.029f, sitio + d * 0.0245f + fuera * 0.014f, sitio + d * 0.0145f + fuera * 0.024f, sitio + d * 0.003f + fuera * 0.0275f);
                }
                Cantoneras(arma, p, cual, () => { p.De(rojo, 0.4f, 0.82f); p.patron = 0.6f; }, () => p.De(Oro, 1f, 0.85f), 0.14f);
            }

            // La cola da vueltas a la culata, con sus púas.
            if (!arma.Corta)
            {
                var cola = new List<Vector3>();
                for (var i = 0; i <= 44; i++)
                {
                    var t = i / 44f;
                    var z = Mathf.Lerp(-0.1f, -0.265f, t);
                    var (abajo, arriba) = (arma.Toca(new Vector3(arma.boca.x, -0.5f, z), Vector3.up), arma.Toca(new Vector3(arma.boca.x, arma.Encima, z), Vector3.down));
                    if (abajo == null || arriba == null)
                        continue;
                    var alto = (arriba.Value.y - abajo.Value.y) * 0.5f + 0.005f;
                    var medio = (arriba.Value.y + abajo.Value.y) * 0.5f;
                    var a = (-90f + 360f * 2.25f * t) * Mathf.Deg2Rad;
                    var ancho = Mathf.Abs(arma.Costado(1f, medio + Mathf.Sin(a) * alto * 0.75f, z)?.x ?? 0.016f) + 0.0045f;
                    cola.Add(new Vector3(arma.boca.x + Mathf.Cos(a) * ancho, Mathf.Min(medio + Mathf.Sin(a) * alto, arma.Techo), z));
                }
                if (cola.Count > 12)
                {
                    p.patron = 0.7f;
                    p.VarillaPintada(cola, t => Mathf.Lerp(0.0088f, 0.0014f, t), 8, _ => p.De(rojo, 0.35f, 0.82f));
                    p.patron = 0f;
                    for (var i = 2; i < cola.Count - 2; i += 3)
                    {
                        var medio = new Vector3(arma.boca.x, cola.Average(c => c.y), cola[i].z);
                        var d = (cola[i] - medio).normalized;
                        var r = Mathf.Lerp(0.0088f, 0.0014f, i / (cola.Count - 1f));
                        if (cola[i].y + d.y * 0.014f < arma.Techo)
                            Cuerno(p, r * 0.55f, 5, Cuerna, 0.35f, 0.82f, cola[i] + d * (r * 0.6f), cola[i] + d * (r + 0.005f) + Vector3.back * 0.003f, cola[i] + d * (r + 0.008f) + Vector3.back * 0.01f);
                    }
                }
            }
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 0 : 5))
                Cuerno(p, 0.0062f, 6, Cuerna, 0.35f, 0.82f, raiz + Vector3.up * 0.003f, raiz + new Vector3(0f, -0.016f - 0.003f * k, -0.006f), raiz + new Vector3(0f, -0.026f - 0.005f * k, -0.026f - 0.004f * k));
        }
    }
}
