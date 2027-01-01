using System;
using UnityEngine;

namespace LightWars.EditorTools
{
    // Las cuentas de los dibujos de los camuflajes: azar, nubes y celdas que se repiten sin que se note la junta. Los dibujos están en
    // DibujosEpicos.cs.
    public static partial class DibujosCamuflaje
    {
        static Color Con(Color color, float especial) => new(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), Mathf.Clamp01(especial));

        static float Azar(Vector2Int celda, int cual, int semilla)
        {
            unchecked
            {
                var h = (uint)(celda.x * 374761393 + celda.y * 668265263 + cual * 982451653 + semilla * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 16)) * 2246822519u;
                return (h ^ (h >> 13)) / (float)uint.MaxValue;
            }
        }

        static Vector2Int Dar(int x, int y, int n) => new((x % n + n) % n, (y % n + n) % n);

        // Ruido suave en varias capas, de 0 a 1.
        static float Nube(float x, float y, int n, int capas, int semilla)
        {
            var (suma, peso, total) = (0f, 1f, 0f);
            for (var c = 0; c < capas; c++, n *= 2, peso *= 0.5f)
            {
                var (px, py) = (x * n, y * n);
                var (ix, iy) = (Mathf.FloorToInt(px), Mathf.FloorToInt(py));
                var (fx, fy) = (px - ix, py - iy);
                (fx, fy) = (fx * fx * (3f - 2f * fx), fy * fy * (3f - 2f * fy));
                float En(int a, int b) => Azar(Dar(ix + a, iy + b, n), c, semilla);
                suma += peso * Mathf.Lerp(Mathf.Lerp(En(0, 0), En(1, 0), fx), Mathf.Lerp(En(0, 1), En(1, 1), fx), fy);
                total += peso;
            }
            return Mathf.Clamp01((suma / total - 0.5f) * 1.35f + 0.5f);
        }

        // Reparto en celdas: la distancia al centro más cercano y al segundo, de quién es el punto y hacia dónde queda su centro.
        static void Celdas(float x, float y, int n, int semilla, out float cerca, out float segunda, out Vector2Int quien, out Vector2 hacia)
        {
            var (px, py) = (x * n, y * n);
            var (ix, iy) = (Mathf.FloorToInt(px), Mathf.FloorToInt(py));
            (cerca, segunda, quien, hacia) = (float.MaxValue, float.MaxValue, default, default);
            for (var j = -1; j <= 1; j++)
            for (var i = -1; i <= 1; i++)
            {
                var celda = Dar(ix + i, iy + j, n);
                var centro = new Vector2(ix + i + 0.12f + 0.76f * Azar(celda, 0, semilla), iy + j + 0.12f + 0.76f * Azar(celda, 1, semilla));
                var d = new Vector2(px, py) - centro;
                var lejos = d.magnitude;
                if (lejos < cerca)
                    (segunda, cerca, quien, hacia) = (cerca, lejos, celda, d);
                else if (lejos < segunda)
                    segunda = lejos;
            }
        }
    }
}
