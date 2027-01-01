using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.EditorTools
{
    // Formas y sitios que comparten los camuflajes y los personajes.
    public static partial class PrepararRelieves
    {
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
                p.De(Color.Lerp(new Color(0.03f, 0.028f, 0.035f), hueso * (0.75f + 0.35f * Mathf.Clamp01(n.y * 0.5f + 0.5f)), oscuro), metal * oscuro, 0.8f);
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
    }
}
