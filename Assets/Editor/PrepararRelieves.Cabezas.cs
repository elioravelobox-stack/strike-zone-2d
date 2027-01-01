using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    // Las cabezas que muerden el cañón, en las medidas de una de verdad: miran hacia +Z y el cañón les sale por la boca abierta, a la
    // altura de y = -0,082. Cada una se guarda una sola vez para todas las armas.
    public static partial class PrepararRelieves
    {
        static readonly Dictionary<string, Action<Pieza>> Cabezas = new()
        {
            ["anima"] = CabezaAnima, ["jade"] = CabezaJade, ["magma"] = CabezaMagma, ["dragon"] = CabezaDragon, ["huesos"] = CabezaHuesos
        };

        static Vector3 V(float x, float y, float z) => new(x, y, z);

        static float Linea(Vector3 p, float de, float a, params Vector3[] puntos) => Escultor.Curva(p, puntos, de, a, out _);

        // Como si la figura fuera una tabla de ese grueso: así salen los rollos de piedra, de canto ancho.
        static Vector3 Ancha(Vector3 p, float medio, float grueso) => new(Mathf.Max(Mathf.Abs(p.x - medio) - grueso, 0f), p.y, p.z);

        // La quijada, abierta alrededor de su gozne.
        static Vector3 Abierta(Vector3 p, Vector3 gozne, float grados) => Quaternion.Inverse(Quaternion.Euler(grados, 0f, 0f)) * (p - gozne) + gozne;

        /// <param name="cuenca">Lo lejos que queda el hueco del ojo: su fondo arde.</param>
        static void Tallar(Pieza p, Func<Vector3, float> figura, Vector3 de, Vector3 a, Action<Vector3, Vector3> sombras, Func<Vector3, float> cuenca, Color luz, Action<Vector3, Vector3> detalle = null, float paso = 0.0042f)
        {
            p.Esculpe(figura, de, a, paso, Pose.identity, 1f, (q, n) =>
            {
                sombras(q, n);
                detalle?.Invoke(q, n);
                var arde = Mathf.Clamp01(0.75f - cuenca(Doblar(q)) / 0.004f);
                if (arde <= 0.05f)
                    return;
                p.De(Color.Lerp(p.color, luz, arde), 0f, 0.5f, arde * 0.8f);
                (p.patron, p.despierta) = (0f, 0.75f);
            });
            (p.patron, p.despierta) = (0f, 0f);
        }

        // --- Ánima: la calavera ------------------------------------------------------------------------

        /// <summary>Un cráneo con rabia, en las medidas de una cabeza de verdad: mira hacia +Z y el cañón le sale por la boca abierta.</summary>
        static float CraneoFiero(Vector3 p)
        {
            // Más ancha que la de una persona: entre los colmillos tiene que caber un cañón.
            p.x /= 1.2f;
            var d = Doblar(p);
            var forma = Bola(p - new Vector3(0f, 0.03f, -0.018f), new Vector3(0.07f, 0.066f, 0.108f));
            forma = Unir(forma, Bola(p - new Vector3(0f, -0.008f, 0.042f), new Vector3(0.05f, 0.056f, 0.05f)), 0.026f);
            // Pómulos en punta y el ceño hundido hacia la nariz.
            forma = Unir(forma, Tubo(d, new Vector3(0.034f, -0.032f, 0.09f), new Vector3(0.076f, -0.006f, 0.012f), 0.0145f, 0.0085f), 0.016f);
            forma = Unir(forma, Bola(d - new Vector3(0.024f, 0.044f, 0.05f), new Vector3(0.04f, 0.03f, 0.046f)), 0.02f);
            forma = Unir(forma, Escultor.Curva(d, new[] { new Vector3(0.001f, 0.01f, 0.098f), new Vector3(0.034f, 0.03f, 0.094f), new Vector3(0.071f, 0.048f, 0.052f) }, 0.013f, 0.0085f, out _), 0.018f);
            forma = Unir(forma, Bola(p - new Vector3(0f, -0.046f, 0.062f), new Vector3(0.037f, 0.022f, 0.038f)), 0.014f);
            // Cresta en lo alto
            forma = Unir(forma, Escultor.Curva(p, new[] { new Vector3(0f, 0.066f, 0.07f), new Vector3(0f, 0.094f, 0.02f), new Vector3(0f, 0.1f, -0.07f) }, 0.003f, 0.007f, out _), 0.02f);
            forma = Quitar(forma, CuencaFiera(d), 0.005f);
            forma = Quitar(forma, Tubo(d, new Vector3(0.001f, -0.004f, 0.114f), new Vector3(0.0105f, -0.03f, 0.108f), 0.0035f, 0.01f), 0.003f);
            forma = Quitar(forma, Bola(d - new Vector3(0.07f, -0.036f, 0.046f), new Vector3(0.018f, 0.022f, 0.034f)), 0.01f);
            forma = Quitar(forma, Bola(d - new Vector3(0.085f, 0.034f, 0.03f), new Vector3(0.013f, 0.02f, 0.03f)), 0.012f);
            // Colmillos de arriba
            foreach (var (x, largo, grueso) in new[] { (0.006f, 0.022f, 0.0064f), (0.018f, 0.026f, 0.0066f), (0.0305f, 0.046f, 0.0084f), (0.0405f, 0.024f, 0.006f) })
            {
                var z = 0.1f - x * x * 17f;
                forma = Unir(forma, Tubo(d, new Vector3(x, -0.054f, z - 0.005f), new Vector3(x * 0.96f, -0.06f - largo, z + 0.004f), grueso, 0.0011f), 0.0035f);
            }
            // La quijada, abierta
            var gozne = new Vector3(0f, -0.022f, 0.006f);
            var q = Quaternion.Inverse(Quaternion.Euler(27f, 0f, 0f)) * (p - gozne) + gozne;
            var m = Doblar(q);
            forma = Unir(forma, Escultor.Curva(m, new[] { new Vector3(0.071f, -0.02f, 0.008f), new Vector3(0.067f, -0.07f, 0.026f), new Vector3(0.038f, -0.092f, 0.08f), new Vector3(0f, -0.095f, 0.098f) }, 0.0105f, 0.0135f, out _), 0.006f);
            forma = Unir(forma, Tubo(m, new Vector3(0.006f, -0.1f, 0.1f), new Vector3(0.012f, -0.122f, 0.108f), 0.011f, 0.003f), 0.008f);
            foreach (var (x, largo, grueso) in new[] { (0.006f, 0.017f, 0.0058f), (0.018f, 0.02f, 0.006f), (0.03f, 0.038f, 0.0076f), (0.04f, 0.018f, 0.0056f) })
            {
                var z = 0.098f - x * x * 17f;
                forma = Unir(forma, Tubo(m, new Vector3(x, -0.088f, z), new Vector3(x, -0.083f + largo, z + 0.003f), grueso, 0.0011f), 0.003f);
            }
            // Una brecha en la sien, con el borde roto, y las grietas que salen de ella.
            var borde = (Ruido(p * 90f) - 0.5f) * 0.016f;
            forma = Quitar(forma, Bola(p - new Vector3(0.05f, 0.084f, 0.02f), new Vector3(0.026f, 0.024f, 0.034f)) + borde, 0.002f);
            forma = Quitar(forma, Bola(p - new Vector3(-0.058f, 0.074f, -0.05f), new Vector3(0.02f, 0.024f, 0.03f)) + borde, 0.002f);
            return forma * 0.85f;
        }

        // Lo que arde por dentro: el fondo de las cuencas y la garganta.
        static float ArdeFiera(Vector3 p, Vector3 n)
        {
            p.x /= 1.2f;
            var d = Doblar(p);
            var cuenca = Mathf.Clamp01(-CuencaFiera(d) / 0.0035f + 0.15f) * Mathf.Clamp01((0.098f - p.z) / 0.012f);
            var garganta = p.y < -0.058f && p.y > -0.1f && p.z < 0.07f && p.z > -0.04f && d.x < 0.05f && n.y < -0.3f ? 0.55f : 0f;
            return Mathf.Max(cuenca, garganta);
        }

        static float CuencaFiera(Vector3 d) => Bola(Girar(d - new Vector3(0.0345f, 0.0035f, 0.094f), 0f, 20f, 21f), new Vector3(0.028f, 0.0165f, 0.042f));

        static void CabezaAnima(Pieza p)
        {
            var alma = new Color(0.2f, 1f, 0.88f);
            var sombras = ConSombras(p, CraneoFiero, new Color(0.04f, 0.0425f, 0.044f), new Color(0.001f, 0.002f, 0.003f), 0.3f, 0.6f, 0.68f);
            p.Esculpe(CraneoFiero, V(-0.115f, -0.2f, -0.135f), V(0.115f, 0.125f, 0.135f), 0.0042f, Pose.identity, 1f, (q, n) =>
            {
                sombras(q, n);
                // Los colmillos, pulidos.
                if (q.z > 0.058f && q.y is < -0.064f and > -0.112f && Mathf.Abs(q.x) < 0.06f)
                    p.De(Color.Lerp(p.color, new Color(0.2f, 0.21f, 0.2f), 0.6f), 0.3f, 0.8f);
                var arde = ArdeFiera(q, n);
                if (arde <= 0.05f)
                    return;
                p.De(alma * (0.25f + 0.9f * arde), 0f, 0.5f, arde);
                (p.patron, p.despierta) = (0f, 0.75f);
            });
            (p.patron, p.despierta) = (0f, 0f);
        }

        // --- Jade: la serpiente emplumada --------------------------------------------------------------

        static float OjoSerpiente(Vector3 d) => Bola(Girar(d - V(0.06f, 0.014f, 0.034f), 0f, 0f, 14f), V(0.016f, 0.015f, 0.024f));

        static float Serpiente(Vector3 p)
        {
            var d = Doblar(p);
            // Labrada a golpes, en bloques: la cabeza y el hocico.
            var forma = Caja(p - V(0f, 0.008f, -0.035f), V(0.06f, 0.044f, 0.07f), 0.024f);
            forma = Unir(forma, Caja(Girar(p - V(0f, -0.008f, 0.075f), 7f, 0f, 0f), V(0.043f, 0.029f, 0.078f), 0.015f), 0.014f);
            // La nariz, enrollada hacia arriba.
            forma = Unir(forma, Linea(Ancha(p, 0f, 0.016f), 0.0125f, 0.007f, V(0f, 0.016f, 0.125f), V(0f, 0.036f, 0.158f), V(0f, 0.064f, 0.158f), V(0f, 0.074f, 0.134f), V(0f, 0.058f, 0.118f), V(0f, 0.046f, 0.131f)), 0.005f);
            // Las cejas, dos rollos que bajan hasta la quijada.
            forma = Unir(forma, Linea(Ancha(d, 0.05f, 0.011f), 0.0105f, 0.0075f, V(0f, 0.026f, 0.096f), V(0f, 0.05f, 0.066f), V(0f, 0.066f, 0.02f), V(0f, 0.066f, -0.035f), V(0f, 0.042f, -0.066f), V(0f, 0.014f, -0.058f), V(0f, 0.016f, -0.03f)), 0.004f);
            forma = Quitar(forma, OjoSerpiente(d), 0.003f);
            // El aro del ojo y el labio.
            forma = Unir(forma, Linea(Ancha(d, 0.06f, 0.004f), 0.0045f, 0.0045f, Enumerable.Range(0, 13).Select(i => V(0f, 0.014f + 0.019f * Mathf.Sin(i * Mathf.PI / 6f), 0.034f + 0.028f * Mathf.Cos(i * Mathf.PI / 6f))).ToArray()), 0.003f);
            forma = Unir(forma, Linea(Ancha(d, 0.038f, 0.012f), 0.0085f, 0.009f, V(0f, -0.034f, 0.152f), V(0f, -0.032f, 0.08f), V(0f, -0.038f, 0.01f), V(0f, -0.062f, -0.03f), V(0f, -0.055f, -0.055f)), 0.004f);
            // Dos colmillos grandes y una fila de muelas cuadradas.
            forma = Unir(forma, Linea(d, 0.0115f, 0.0014f, V(0.037f, -0.036f, 0.128f), V(0.041f, -0.078f, 0.142f), V(0.04f, -0.118f, 0.126f)), 0.004f);
            foreach (var z in new[] { 0.1f, 0.078f, 0.056f, 0.034f })
                forma = Unir(forma, Caja(d - V(0.041f, -0.047f, z), V(0.006f, 0.012f, 0.0085f), 0.003f), 0.002f);
            // La quijada
            var m = Doblar(Abierta(p, V(0f, -0.03f, -0.03f), 25f));
            forma = Unir(forma, Linea(Ancha(m, 0.05f, 0.008f), 0.0115f, 0.0115f, V(0f, -0.04f, -0.03f), V(0f, -0.07f, 0.01f), V(0f, -0.078f, 0.07f), V(0f, -0.072f, 0.125f)), 0.006f);
            forma = Unir(forma, Caja(m - V(0f, -0.08f, 0.122f), V(0.052f, 0.013f, 0.017f), 0.009f), 0.006f);
            forma = Unir(forma, Linea(m, 0.0095f, 0.0014f, V(0.034f, -0.07f, 0.124f), V(0.035f, -0.045f, 0.131f), V(0.033f, -0.022f, 0.124f)), 0.003f);
            foreach (var z in new[] { 0.095f, 0.073f, 0.051f })
                forma = Unir(forma, Caja(m - V(0.046f, -0.062f, z), V(0.0055f, 0.011f, 0.008f), 0.003f), 0.002f);
            // Lo que el tiempo le fue quitando
            forma += (Ruido(p * 55f) - 0.5f) * 0.004f + Mathf.Max(0f, Ruido(p * 24f + Vector3.one * 7f) - 0.72f) * 0.02f;
            return forma * 0.8f;
        }

        static void CabezaJade(Pieza p)
        {
            var (jade, hondo, luz, hueso) = (new Color(0.014f, 0.062f, 0.036f), new Color(0.0008f, 0.004f, 0.002f), new Color(0.15f, 1f, 0.4f), new Color(0.3f, 0.27f, 0.17f));
            var sombras = ConSombras(p, Serpiente, jade, hondo, 0.55f, 0.25f, 0.78f);
            Tallar(p, Serpiente, V(-0.09f, -0.22f, -0.13f), V(0.09f, 0.1f, 0.19f), sombras, OjoSerpiente, luz, (q, n) =>
            {
                var d = Doblar(q);
                var m = Doblar(Abierta(q, V(0f, -0.03f, -0.03f), 25f));
                var diente = Mathf.Min(Linea(d, 0.0115f, 0.0014f, V(0.037f, -0.046f, 0.131f), V(0.041f, -0.078f, 0.142f), V(0.04f, -0.118f, 0.126f)), Linea(m, 0.0095f, 0.0014f, V(0.034f, -0.062f, 0.126f), V(0.035f, -0.045f, 0.131f), V(0.033f, -0.022f, 0.124f)));
                if (diente < 0.002f || q.y is < -0.046f and > -0.064f && d.x > 0.033f && d.x < 0.05f && q.z is > 0.02f and < 0.112f)
                    (p.color, p.metal, p.patron) = (Color.Lerp(p.color, hueso, 0.75f), 0f, 0.1f);
            }, 0.005f);
            // El penacho: plumas de piedra en abanico, por debajo de la mira.
            foreach (var cual in new[] { -1f, 1f })
            for (var vuelta = 0; vuelta < 2; vuelta++)
            for (var k = 0; k < 7; k++)
            {
                var a = Mathf.Lerp(38f, 158f, (k + 0.5f * vuelta) / 6.5f) * Mathf.Deg2Rad;
                var fuera = V(cual * Mathf.Sin(a), Mathf.Cos(a) * 0.85f, 0f);
                var raiz = V(0f, -0.005f, -0.065f - 0.025f * vuelta) + Vector3.Scale(fuera, V(0.052f, 0.045f, 0f));
                var hacia = (fuera * (0.85f - 0.3f * vuelta) + Vector3.back).normalized;
                var largo = (0.15f + 0.05f * vuelta) * (1f - 0.25f * Mathf.Abs(k - 2.5f) / 3.5f);
                Pluma(p, raiz, hacia, Vector3.Cross(hacia, Vector3.Cross(fuera, hacia)), largo, 0.021f, 0.05f, jade * (vuelta == 0 ? 1.1f : 0.7f), luz);
            }
        }

        /// <summary>Una pluma: dos barbas a los lados de un cañón con luz.</summary>
        static void Pluma(Pieza p, Vector3 raiz, Vector3 hacia, Vector3 normal, float largo, float ancho, float curva, Color color, Color luz)
        {
            hacia.Normalize();
            var lado = Vector3.Cross(normal, hacia).normalized;
            normal = Vector3.Cross(hacia, lado);
            Vector3 Eje(float t) => raiz + hacia * (largo * t) - normal * (curva * largo * t * t * 4f);
            foreach (var cual in new[] { -1f, 1f })
            {
                var eje = Enumerable.Range(0, 5).Select(i => Eje(i / 4f)).ToArray();
                // Mellada por el borde
                var borde = eje.Select((e, i) => e + lado * (cual * ancho * new[] { 0.35f, 0.88f, 1f, 0.8f, 0.02f }[i]) - hacia * (i % 2 == 1 ? ancho * 0.28f : 0f) - normal * (ancho * 0.12f)).ToArray();
                p.Cuchilla(borde, eje, normal, ancho * 0.16f, color, luz, 0.45f);
            }
        }

        // --- Magma: el toro del volcán -----------------------------------------------------------------

        static float OjoToro(Vector3 d) => Bola(Girar(d - V(0.041f, 0.014f, 0.066f), 0f, 28f, 24f), V(0.021f, 0.012f, 0.032f));

        static float Toro(Vector3 p)
        {
            var d = Doblar(p);
            var forma = Bola(p - V(0f, 0.018f, -0.03f), V(0.074f, 0.06f, 0.085f));
            forma = Unir(forma, Bola(p - V(0f, -0.006f, 0.05f), V(0.05f, 0.046f, 0.062f)), 0.03f);
            forma = Unir(forma, Bola(p - V(0f, -0.026f, 0.108f), V(0.046f, 0.03f, 0.034f)), 0.022f);
            // Frente de roca y ceño
            forma = Unir(forma, Linea(d, 0.017f, 0.014f, V(0.01f, 0.036f, 0.086f), V(0.04f, 0.044f, 0.062f), V(0.074f, 0.046f, 0.008f)), 0.014f);
            forma = Unir(forma, Linea(p, 0.012f, 0.018f, V(0f, 0.008f, 0.112f), V(0f, 0.034f, 0.08f), V(0f, 0.062f, 0.01f)), 0.016f);
            forma = Unir(forma, Linea(d, 0.016f, 0.012f, V(0.042f, -0.026f, 0.074f), V(0.074f, -0.016f, 0.006f)), 0.014f);
            // Los cuernos: salen a los lados y embisten hacia delante.
            var cuerno = Linea(d, 0.03f, 0.0025f, V(0.06f, 0.038f, -0.03f), V(0.112f, 0.03f, -0.032f), V(0.15f, 0.03f, 0.008f), V(0.158f, 0.045f, 0.07f), V(0.138f, 0.07f, 0.13f));
            forma = Unir(forma, cuerno + Mathf.Sin(Mathf.Atan2(d.z + 0.02f, d.x - 0.06f) * 26f) * 0.0018f, 0.012f);
            forma = Unir(forma, Linea(d, 0.013f, 0.002f, V(0.066f, 0.008f, -0.05f), V(0.098f, -0.004f, -0.078f), V(0.118f, -0.018f, -0.118f)), 0.008f);
            forma = Quitar(forma, OjoToro(d), 0.004f);
            forma = Quitar(forma, Bola(Girar(d - V(0.021f, -0.02f, 0.138f), 0f, -25f, 30f), V(0.0115f, 0.008f, 0.02f)), 0.004f);
            foreach (var (x, largo, grueso) in new[] { (0.008f, 0.02f, 0.007f), (0.022f, 0.022f, 0.007f), (0.036f, 0.042f, 0.0085f) })
            {
                var z = 0.126f - x * x * 20f;
                forma = Unir(forma, Linea(d, grueso, 0.0014f, V(x, -0.046f, z), V(x * 1.05f, -0.052f - largo, z + 0.005f)), 0.004f);
            }
            var m = Doblar(Abierta(p, V(0f, -0.028f, -0.012f), 25f));
            forma = Unir(forma, Linea(m, 0.016f, 0.0145f, V(0.066f, -0.024f, -0.014f), V(0.062f, -0.07f, 0.022f), V(0.04f, -0.086f, 0.088f), V(0f, -0.088f, 0.112f)), 0.008f);
            forma = Unir(forma, Linea(m, 0.014f, 0.003f, V(0f, -0.094f, 0.106f), V(0f, -0.128f, 0.1f)), 0.01f);
            foreach (var (x, largo, grueso) in new[] { (0.01f, 0.018f, 0.0065f), (0.025f, 0.02f, 0.0065f), (0.038f, 0.05f, 0.0095f) })
            {
                var z = 0.11f - x * x * 20f;
                forma = Unir(forma, Linea(m, grueso, 0.0014f, V(x, -0.08f, z), V(x * 1.08f, -0.074f + largo, z + 0.006f)), 0.004f);
            }
            // Roca: caras rotas a distintas alturas.
            forma += (Ruido(p * 46f) - 0.5f) * 0.007f + Mathf.Abs(Ruido(p * 21f + Vector3.one * 3f) - 0.5f) * 0.012f;
            return forma * 0.72f;
        }

        static void CabezaMagma(Pieza p)
        {
            var luz = new Color(1f, 0.36f, 0.04f);
            var sombras = ConSombras(p, Toro, new Color(0.03f, 0.025f, 0.023f), new Color(0.003f, 0.001f, 0.0008f), 0.8f, 0.2f, 0.45f);
            Tallar(p, Toro, V(-0.18f, -0.22f, -0.135f), V(0.18f, 0.1f, 0.16f), sombras, OjoToro, luz, (q, n) =>
            {
                // Las puntas de los cuernos siguen al rojo, y por la nariz le sale la lumbre.
                var d = Doblar(q);
                var punta = Mathf.InverseLerp(0.05f, 0.13f, q.z) * (d.x > 0.1f ? 1f : 0f);
                var nariz = Mathf.Clamp01(0.7f - Bola(Girar(d - V(0.021f, -0.02f, 0.138f), 0f, -25f, 30f), V(0.0115f, 0.008f, 0.02f)) / 0.003f) * (q.z < 0.142f ? 0.8f : 0f);
                var arde = Mathf.Max(punta * punta, nariz);
                if (arde > 0.03f)
                    (p.color, p.luce, p.despierta, p.patron) = (Color.Lerp(p.color, luz, arde), arde * 0.75f, 0.6f, p.patron * (1f - arde));
            });
        }

        // --- Dragón ------------------------------------------------------------------------------------

        static float OjoDragon(Vector3 d) => Bola(Girar(d - V(0.05f, 0.021f, 0.05f), 0f, 30f, 20f), V(0.017f, 0.0105f, 0.026f));

        static float Draco(Vector3 p)
        {
            var d = Doblar(p);
            var forma = Bola(p - V(0f, 0.018f, -0.045f), V(0.063f, 0.052f, 0.086f));
            forma = Unir(forma, Bola(p - V(0f, -0.006f, 0.062f), V(0.043f, 0.032f, 0.086f)), 0.034f);
            forma = Unir(forma, Bola(d - V(0.017f, -0.003f, 0.134f), V(0.019f, 0.021f, 0.024f)), 0.014f);
            // Cejas en cuchilla, pómulos y una sierra por el lomo.
            forma = Unir(forma, Linea(d, 0.0095f, 0.006f, V(0.014f, 0.024f, 0.104f), V(0.046f, 0.041f, 0.052f), V(0.076f, 0.058f, -0.012f), V(0.092f, 0.066f, -0.05f)), 0.011f);
            forma = Unir(forma, Linea(d, 0.013f, 0.01f, V(0.038f, -0.02f, 0.088f), V(0.064f, -0.014f, 0.02f), V(0.076f, -0.016f, -0.045f)), 0.014f);
            foreach (var (y, z, alto) in new[] { (0.02f, 0.118f, 0.014f), (0.03f, 0.084f, 0.017f), (0.044f, 0.045f, 0.02f), (0.056f, 0f, 0.022f), (0.06f, -0.05f, 0.022f) })
                forma = Unir(forma, Linea(p, 0.0085f, 0.0012f, V(0f, y, z), V(0f, y + alto, z - 0.02f)), 0.008f);
            // Tres pares de cuernos hacia atrás
            forma = Unir(forma, Linea(d, 0.0185f, 0.0018f, V(0.04f, 0.046f, -0.04f), V(0.07f, 0.07f, -0.1f), V(0.088f, 0.072f, -0.17f), V(0.08f, 0.086f, -0.25f)), 0.01f);
            forma = Unir(forma, Linea(d, 0.0125f, 0.0015f, V(0.062f, 0.012f, -0.06f), V(0.1f, 0.016f, -0.108f), V(0.114f, 0.03f, -0.18f)), 0.01f);
            forma = Unir(forma, Linea(d, 0.0105f, 0.0014f, V(0.062f, -0.024f, -0.045f), V(0.096f, -0.038f, -0.082f), V(0.108f, -0.04f, -0.142f)), 0.008f);
            forma = Quitar(forma, OjoDragon(d), 0.003f);
            forma = Quitar(forma, Bola(Girar(d - V(0.024f, 0.008f, 0.146f), 20f, 30f, 0f), V(0.006f, 0.005f, 0.014f)), 0.004f);
            // Dientes finos por todo el labio, y un colmillo delante.
            for (var k = 0; k < 7; k++)
            {
                var z = 0.142f - 0.019f * k;
                var x = Mathf.Lerp(0.024f, 0.042f, k / 4f);
                forma = Unir(forma, Linea(d, k == 1 ? 0.0075f : 0.005f, 0.0009f, V(x, -0.026f, z), V(x * 1.06f, -0.034f - (k == 1 ? 0.044f : k % 2 == 0 ? 0.017f : 0.024f), z + 0.005f)), 0.003f);
            }
            var m = Doblar(Abierta(p, V(0f, -0.026f, -0.04f), 23f));
            forma = Unir(forma, Linea(m, 0.014f, 0.011f, V(0.06f, -0.026f, -0.045f), V(0.055f, -0.062f, 0f), V(0.036f, -0.07f, 0.08f), V(0.014f, -0.07f, 0.134f), V(0f, -0.07f, 0.138f)), 0.008f);
            forma = Unir(forma, Linea(m, 0.01f, 0.0015f, V(0f, -0.074f, 0.126f), V(0f, -0.104f, 0.098f)), 0.008f);
            forma = Unir(forma, Linea(m, 0.009f, 0.0013f, V(0.05f, -0.07f, 0.01f), V(0.062f, -0.098f, -0.03f)), 0.007f);
            for (var k = 0; k < 6; k++)
            {
                var z = 0.128f - 0.02f * k;
                var x = Mathf.Lerp(0.019f, 0.042f, k / 4f);
                forma = Unir(forma, Linea(m, k == 1 ? 0.007f : 0.0048f, 0.0009f, V(x, -0.064f, z), V(x * 1.06f, -0.058f + (k == 1 ? 0.034f : 0.016f), z + 0.005f)), 0.003f);
            }
            return forma * 0.85f;
        }

        static void CabezaDragon(Pieza p)
        {
            var (luz, marfil) = (new Color(1f, 0.55f, 0.06f), new Color(0.24f, 0.19f, 0.12f));
            var sombras = ConSombras(p, Draco, new Color(0.042f, 0.007f, 0.0075f), new Color(0.002f, 0.0004f, 0.0006f), 0.85f, 0.6f, 0.66f);
            Tallar(p, Draco, V(-0.13f, -0.2f, -0.26f), V(0.13f, 0.1f, 0.17f), sombras, OjoDragon, luz, (q, n) =>
            {
                var d = Doblar(q);
                var boca = q.z > 0f && q.y < -0.034f && q.y > -0.115f && d.x < 0.052f;
                // Los dientes son finos: la superficie mira a los lados, no arriba ni abajo.
                if (boca && Mathf.Abs(n.y) < 0.6f && Draco(q - V(Mathf.Sign(q.x) * n.x * 0.014f, 0f, 0f) - V(0f, 0f, n.z * 0.014f)) > -0.002f)
                    (p.color, p.metal, p.brillo, p.patron) = (Color.Lerp(p.color, marfil, 0.7f), 0f, 0.8f, 0f);
                // Los cuernos, negros.
                if (q.z < -0.085f)
                    (p.color, p.patron) = (Color.Lerp(p.color, new Color(0.009f, 0.007f, 0.008f), Mathf.InverseLerp(-0.085f, -0.12f, q.z)), Mathf.Lerp(p.patron, 0.15f, Mathf.InverseLerp(-0.085f, -0.13f, q.z)));
            });
        }

        // --- Huesos: el ciervo -------------------------------------------------------------------------

        static float OjoCiervo(Vector3 d) => Bola(Girar(d - V(0.045f, 0.014f, 0.024f), 0f, 62f, 0f), V(0.021f, 0.019f, 0.022f));

        static float Ciervo(Vector3 p)
        {
            var d = Doblar(p);
            var forma = Bola(p - V(0f, 0.022f, -0.045f), V(0.054f, 0.046f, 0.066f));
            forma = Unir(forma, Bola(p - V(0f, 0.008f, 0.03f), V(0.042f, 0.032f, 0.06f)), 0.03f);
            forma = Unir(forma, Linea(p, 0.03f, 0.019f, V(0f, 0.004f, 0.06f), V(0f, -0.014f, 0.12f), V(0f, -0.026f, 0.162f)), 0.02f);
            forma = Unir(forma, Linea(d, 0.0095f, 0.006f, V(0.03f, 0.03f, 0.052f), V(0.052f, 0.036f, 0.022f), V(0.055f, 0.022f, -0.012f)), 0.009f);
            forma = Unir(forma, Linea(d, 0.0085f, 0.006f, V(0.034f, -0.014f, 0.072f), V(0.06f, -0.008f, 0.02f), V(0.058f, -0.006f, -0.045f)), 0.009f);
            // La cornamenta, echada hacia atrás y sin asomar por la mira.
            forma = Unir(forma, Linea(d, 0.0135f, 0.0022f, V(0.028f, 0.05f, -0.05f), V(0.058f, 0.08f, -0.085f), V(0.1f, 0.084f, -0.13f), V(0.138f, 0.08f, -0.19f), V(0.15f, 0.09f, -0.27f)), 0.009f);
            foreach (var (a, b, c) in new[] { (V(0.05f, 0.074f, -0.076f), V(0.076f, 0.078f, -0.04f), V(0.082f, 0.088f, 0.012f)), (V(0.09f, 0.083f, -0.12f), V(0.13f, 0.076f, -0.108f), V(0.158f, 0.084f, -0.07f)), (V(0.128f, 0.081f, -0.17f), V(0.166f, 0.07f, -0.176f), V(0.19f, 0.074f, -0.15f)), (V(0.1f, 0.084f, -0.13f), V(0.098f, 0.074f, -0.19f), V(0.088f, 0.084f, -0.24f)) })
                forma = Unir(forma, Linea(d, 0.0088f, 0.0013f, a, b, c), 0.008f);
            forma = Quitar(forma, OjoCiervo(d), 0.003f);
            // La nariz: dos huesos largos sobre un hueco.
            forma = Quitar(forma, Linea(d, 0.004f, 0.0115f, V(0.01f, 0.006f, 0.104f), V(0.008f, -0.016f, 0.17f)), 0.004f);
            forma = Unir(forma, Linea(d, 0.006f, 0.0018f, V(0.006f, 0.026f, 0.08f), V(0.005f, 0.012f, 0.13f), V(0.003f, -0.002f, 0.166f)), 0.004f);
            forma = Quitar(forma, Bola(d - V(0.045f, -0.012f, 0.072f), V(0.012f, 0.007f, 0.022f)), 0.006f);
            for (var k = 0; k < 8; k++)
            {
                var z = 0.15f - 0.018f * k;
                var x = k == 0 ? 0.014f : Mathf.Lerp(0.02f, 0.036f, k / 6f);
                forma = Unir(forma, Linea(d, 0.0068f, k < 2 ? 0.0012f : 0.0035f, V(x, -0.032f + 0.0016f * k, z), V(x * 1.05f, (k == 1 ? -0.088f : -0.054f) + 0.0016f * k, z + 0.003f)), 0.003f);
            }
            var m = Doblar(Abierta(p, V(0f, -0.02f, -0.035f), 24f));
            forma = Unir(forma, Linea(m, 0.0105f, 0.0085f, V(0.054f, -0.014f, -0.04f), V(0.05f, -0.058f, -0.012f), V(0.034f, -0.07f, 0.07f), V(0.013f, -0.066f, 0.152f), V(0f, -0.066f, 0.156f)), 0.006f);
            for (var k = 0; k < 7; k++)
            {
                var z = 0.15f - 0.019f * k;
                forma = Unir(forma, Linea(m, 0.006f, 0.0022f, V(Mathf.Lerp(0.012f, 0.036f, k / 6f), -0.06f, z), V(Mathf.Lerp(0.013f, 0.037f, k / 6f), k == 0 ? -0.034f : -0.043f, z + 0.003f)), 0.003f);
            }
            forma = Quitar(forma, Bola(p - V(0.034f, 0.062f, -0.02f), V(0.018f, 0.018f, 0.024f)) + (Ruido(p * 90f) - 0.5f) * 0.014f, 0.002f);
            return (forma + (Ruido(p * 60f) - 0.5f) * 0.002f) * 0.85f;
        }

        static void CabezaHuesos(Pieza p)
        {
            var luz = new Color(1f, 0.3f, 0.03f);
            var sombras = ConSombras(p, Ciervo, new Color(0.2f, 0.16f, 0.1f), new Color(0.006f, 0.003f, 0.002f), 0.3f, 0.02f, 0.5f);
            Tallar(p, Ciervo, V(-0.2f, -0.2f, -0.28f), V(0.2f, 0.1f, 0.19f), sombras, OjoCiervo, luz, (q, n) =>
            {
                var d = Doblar(q);
                // La cornamenta, más oscura y con las puntas chamuscadas.
                if (d.y > 0.052f && (d.x > 0.05f || q.z < -0.1f))
                    (p.color, p.patron) = (p.color * 0.35f, 0.15f);
                // La brasa que lleva dentro asoma por la nariz y por la brecha de la frente.
                var arde = Mathf.Max(Mathf.Clamp01(0.5f - Linea(d, 0.004f, 0.0115f, V(0.01f, 0.006f, 0.104f), V(0.008f, -0.016f, 0.17f)) / 0.004f) * 0.5f, Mathf.Clamp01(0.6f - Bola(q - V(0.034f, 0.056f, -0.02f), V(0.016f, 0.014f, 0.021f)) / 0.004f));
                if (arde > 0.05f)
                    (p.color, p.luce, p.despierta, p.patron) = (Color.Lerp(p.color, luz, arde), arde * 0.7f, 0.7f, 0f);
            });
        }
    }
}
