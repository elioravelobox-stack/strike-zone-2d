using System;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Los dibujos de los camuflajes míticos, hechos con fórmulas. Se repiten sin que se note la junta. La cuarta cifra de cada
    /// punto marca la parte especial: el oro incrustado o lo que se enciende.
    /// </summary>
    public static class DibujosCamuflaje
    {
        /// <param name="x">De 0 a 1, a lo largo del cañón.</param>
        /// <param name="y">De 0 a 1.</param>
        public static Color Pintar(string clave, float x, float y) => clave switch
        {
            "jade" => Jade(x, y),
            "obsidiana" => Obsidiana(x, y),
            "hielo" => Hielo(x, y),
            "magma" => Magma(x, y),
            "dragon" => Dragon(x, y),
            "galaxia" => Galaxia(x, y),
            _ => throw new ArgumentException(clave)
        };

        static readonly Color Oro = new(1f, 0.72f, 0.26f);

        // Piedra verde con vetas y una greca de oro.
        static Color Jade(float x, float y)
        {
            var (dx, dy) = (Nube(x, y, 3, 4, 1) - 0.5f, Nube(x, y, 3, 4, 2) - 0.5f);
            var veta = Nube(x + dx * 0.55f, y + dy * 0.55f, 4, 5, 3);
            var hilo = 1f - Mathf.Clamp01(Mathf.Abs(Nube(x + dy * 0.4f, y + dx * 0.4f, 3, 4, 4) - 0.5f) * 13f);
            var color = Mezcla(veta * 1.5f - 0.25f, new(0.01f, 0.17f, 0.1f), new(0.03f, 0.42f, 0.24f), new(0.3f, 0.72f, 0.48f));
            color = Color.Lerp(color, new Color(0.7f, 0.93f, 0.78f), hilo * hilo * 0.55f);

            // Greca escalonada: cada cuadro gira hacia dentro, y uno sí y otro no van del revés.
            const float cuadros = 4f;
            var (cx, cy) = (Mathf.Floor(x * cuadros), Mathf.Floor(y * cuadros));
            var (u, v) = (x * cuadros - cx, y * cuadros - cy);
            if (((int)cx + (int)cy) % 2 != 0)
                (u, v) = (1f - u, 1f - v);
            var lejos = float.MaxValue;
            var antes = Greca[0];
            for (var i = 1; i < Greca.Length; i++)
            {
                lejos = Mathf.Min(lejos, HastaTramo(new Vector2(u, v), antes, Greca[i]));
                antes = Greca[i];
            }
            // Entre greca y greca, una franja lisa con un filete: con el oro por todas partes, de lejos el verde se pierde.
            if ((int)cy % 2 != 0)
                lejos = Mathf.Abs(v - 0.5f) + 0.012f;
            var gasto = (Nube(x, y, 24, 2, 5) - 0.5f) * 0.02f;
            var oro = Borde(0.034f + gasto - lejos, 0.012f);
            // Surco oscuro alrededor, como incrustado
            color *= Mathf.Lerp(0.42f, 1f, Mathf.Clamp01((lejos - 0.034f) / 0.032f));
            return Con(Color.Lerp(color, Oro * (0.72f + 0.5f * Nube(x, y, 14, 3, 6)), oro), oro);
        }

        static readonly Vector2[] Greca =
        {
            new(0f, 0.12f), new(0.86f, 0.12f), new(0.86f, 0.86f), new(0.16f, 0.86f), new(0.16f, 0.36f), new(0.62f, 0.36f), new(0.62f, 0.62f), new(0.4f, 0.62f)
        };

        // Cristal negro partido en lascas, con las grietas rellenas de oro.
        static Color Obsidiana(float x, float y)
        {
            var (dx, dy) = ((Nube(x, y, 5, 3, 11) - 0.5f) * 0.05f, (Nube(x, y, 5, 3, 12) - 0.5f) * 0.05f);
            Celdas(x + dx, y + dy, 5, 13, out var cerca, out var segunda, out var quien, out var hacia);
            var filo = segunda - cerca;
            // Cada lasca refleja la luz hacia un lado, con las ondas de un golpe.
            var angulo = Azar(quien, 7, 14) * Mathf.PI * 2f;
            var cara = 0.5f + 0.75f * Vector2.Dot(hacia, new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)));
            var ondas = 0.5f + 0.5f * Mathf.Sin((hacia - new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * 0.9f).magnitude * 46f);
            var luz = Mathf.Clamp01(cara) * 0.75f + ondas * 0.12f;
            var color = Mezcla(luz, new(0.012f, 0.01f, 0.02f), new(0.055f, 0.04f, 0.1f), new(0.3f, 0.2f, 0.5f));
            color += new Color(0.3f, 0.24f, 0.42f) * (0.5f * Borde(0.075f - filo, 0.05f) * Azar(quien, 3, 15));
            // El oro solo corre por algunas grietas
            var corre = Mathf.Clamp01((Nube(x, y, 3, 2, 16) - 0.36f) * 7f);
            var oro = Borde(0.034f * corre + 0.012f * (Nube(x, y, 30, 2, 17) - 0.5f) - filo, 0.012f) * Mathf.Clamp01(corre * 2f);
            return Con(Color.Lerp(color, Oro * (0.8f + 0.5f * Nube(x, y, 20, 2, 18)), oro), oro);
        }

        // Hielo tallado, con luz azul en el fondo de las grietas.
        static Color Hielo(float x, float y)
        {
            Celdas(x, y, 6, 21, out var cerca, out var segunda, out var quien, out var hacia);
            Celdas(x, y, 13, 22, out var cerca2, out var segunda2, out var quien2, out var hacia2);
            var (filo, filo2) = (segunda - cerca, segunda2 - cerca2);
            var angulo = Azar(quien, 5, 23) * Mathf.PI * 2f;
            var angulo2 = Azar(quien2, 5, 24) * Mathf.PI * 2f;
            var cara = 0.5f + 0.6f * Vector2.Dot(hacia, new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo))) + 0.3f * Vector2.Dot(hacia2, new Vector2(Mathf.Cos(angulo2), Mathf.Sin(angulo2)));
            var color = Mezcla(cara + (Nube(x, y, 5, 4, 25) - 0.5f) * 0.5f, new(0.04f, 0.2f, 0.42f), new(0.28f, 0.62f, 0.86f), new(0.86f, 0.97f, 1f));
            color = Color.Lerp(color, new Color(0.93f, 0.99f, 1f), 0.75f * Borde(0.03f - filo2, 0.03f) * Azar(quien2, 9, 26));
            // Escarcha
            var escarcha = Mathf.Clamp01((Nube(x, y, 4, 5, 27) - 0.53f) * 6f) * (0.5f + 0.5f * Nube(x, y, 60, 2, 28));
            color = Color.Lerp(color, new Color(0.95f, 0.99f, 1f), escarcha * 0.8f);
            var grieta = Borde(0.045f - filo, 0.035f) * (1f - escarcha * 0.7f);
            return Con(Color.Lerp(color, new Color(0.3f, 0.92f, 1f), grieta), grieta);
        }

        // Costra negra con lava por debajo.
        static Color Magma(float x, float y)
        {
            var (dx, dy) = ((Nube(x, y, 6, 4, 31) - 0.5f) * 0.12f, (Nube(x, y, 6, 4, 32) - 0.5f) * 0.12f);
            Celdas(x + dx, y + dy, 5, 33, out var cerca, out var segunda, out var quien, out _);
            Celdas(x + dy, y + dx, 11, 34, out var cerca2, out var segunda2, out _, out _);
            var (filo, filo2) = (segunda - cerca, segunda2 - cerca2);
            var roca = Nube(x, y, 9, 5, 35);
            var color = Mezcla(roca * 1.6f - 0.3f, new(0.02f, 0.014f, 0.014f), new(0.085f, 0.06f, 0.055f), new(0.24f, 0.17f, 0.15f)) * (0.65f + 0.6f * Azar(quien, 4, 36));
            // Las grietas grandes arden enteras; las finas, solo cerca de ellas.
            var ancha = 0.03f + 0.075f * Nube(x, y, 4, 3, 37);
            var calor = Mathf.Clamp01(1.25f - filo / ancha);
            var fino = Mathf.Clamp01(1f - filo2 / 0.055f) * Mathf.Clamp01(1.35f - filo * 4.2f);
            calor = Mathf.Max(calor, fino * 0.62f);
            var resto = Mathf.Clamp01(1f - filo / (ancha * 3.6f)) * 0.4f;
            var lava = Mezcla(calor, new(0.45f, 0.02f, 0f), new(1f, 0.27f, 0.01f), new(1f, 0.86f, 0.32f));
            color += new Color(0.5f, 0.05f, 0.01f) * resto;
            return Con(Color.Lerp(color, lava, Mathf.Clamp01(calor * 2.6f)), Mathf.Clamp01(Mathf.Max(calor * 1.7f, resto * 0.4f)));
        }

        // Escamas montadas unas sobre otras, con el filo de oro; las puntas miran hacia la culata.
        static Color Dragon(float x, float y)
        {
            const int filas = 12, porFila = 8;
            var mejor = Color.black;
            var oro = 0f;
            // Como en un tejado, la punta de cada escama queda encima del pie de la siguiente.
            for (var k = 2; k >= 0; k--)
            {
                var fila = Mathf.Floor((x + 0.0001f) * filas) + k - 1;
                var corrida = (((int)fila % 2 + 2) % 2) * 0.5f;
                var lugar = Mathf.Floor(y * porFila - corrida + 0.5f);
                // Desde el pie de la escama hacia su punta, de 0 a 1, y a los lados, de -1 a 1.
                var a = (fila + 2.05f - x * filas) / 2.35f;
                var b = (y * porFila - corrida - lugar) * 2f;
                if (a < 0f)
                    continue;
                var contorno = 1f - Mathf.Pow(Mathf.Clamp01(a), 2.6f);
                var dentro = contorno - Mathf.Abs(b) * 0.98f;
                if (a >= 1f || dentro < 0f)
                    continue;
                var id = new Vector2Int(((int)fila % filas + filas) % filas, ((int)lugar % porFila + porFila) % porFila);
                var tono = Azar(id, 1, 41);
                var nervio = Mathf.Exp(-b * b * 60f) * (1f - a);
                var bulto = 0.35f + 0.8f * a + 0.35f * nervio - 0.35f * Mathf.Abs(b);
                var rayas = 0.9f + 0.18f * Mathf.Sin(b * 34f) * (1f - a);
                mejor = Mezcla(bulto * 0.72f + (tono - 0.5f) * 0.3f, new(0.09f, 0.005f, 0.012f), new(0.52f, 0.025f, 0.03f), new(0.98f, 0.2f, 0.07f)) * rayas;
                var filo = Mathf.Min(dentro, (1f - a) * 1.6f);
                oro = Borde(0.125f - filo, 0.05f) * Mathf.Clamp01(a * 3f - 0.55f);
                mejor = Color.Lerp(mejor, Oro * (0.7f + 0.5f * Nube(x, y, 26, 2, 42)), oro);
                break;
            }
            return Con(mejor, oro);
        }

        // Nebulosa con estrellas.
        static Color Galaxia(float x, float y)
        {
            var (dx, dy) = (Nube(x, y, 3, 4, 51) - 0.5f, Nube(x, y, 3, 4, 52) - 0.5f);
            var gas = Nube(x + dx * 0.7f, y + dy * 0.7f, 3, 6, 53);
            var otro = Nube(x + dy * 0.6f, y - dx * 0.6f, 3, 5, 54);
            var color = Mezcla(gas * 1.9f - 0.5f, new(0.012f, 0.012f, 0.06f), new(0.16f, 0.05f, 0.42f), new(0.75f, 0.2f, 0.78f));
            color += new Color(0.02f, 0.4f, 0.72f) * Mathf.Pow(Mathf.Clamp01(otro * 1.9f - 0.62f), 1.6f);
            color += new Color(1f, 0.62f, 0.72f) * (Mathf.Pow(Mathf.Clamp01(gas * 2.4f - 1.32f), 2f) * 0.9f);
            var brilla = Mathf.Clamp01(gas * 1.6f - 0.55f) * 0.35f;
            foreach (var (n, tamano, semilla) in new[] { (7, 0.055f, 55), (16, 0.075f, 56), (31, 0.1f, 57) })
            {
                Celdas(x, y, n, semilla, out _, out _, out var quien, out var hacia);
                var fuerza = Azar(quien, 2, semilla);
                if (fuerza < 0.45f)
                    continue;
                var (ax, ay) = (Mathf.Abs(hacia.x), Mathf.Abs(hacia.y));
                var punto = Mathf.Exp(-(ax * ax + ay * ay) / (tamano * tamano * fuerza));
                // Las grandes, con destello en cruz
                if (n == 7)
                    punto = Mathf.Max(punto, Mathf.Exp(-ax * 60f - ay * 9f) + Mathf.Exp(-ay * 60f - ax * 9f));
                punto = Mathf.Clamp01(punto) * Mathf.Clamp01((fuerza - 0.35f) * 2.2f);
                color = Color.Lerp(color, Color.Lerp(new Color(0.65f, 0.85f, 1f), new Color(1f, 0.95f, 0.85f), Azar(quien, 8, semilla)), punto);
                brilla = Mathf.Max(brilla, punto);
            }
            return Con(color, brilla);
        }

        // --- Piezas ---------------------------------------------------------------

        static Color Con(Color color, float especial) => new(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), Mathf.Clamp01(especial));

        static Color Mezcla(float t, Color bajo, Color medio, Color alto) => t < 0.5f ? Color.Lerp(bajo, medio, t * 2f) : Color.Lerp(medio, alto, t * 2f - 1f);

        // De 0 a 1 al entrar, sin escalón.
        static float Borde(float dentro, float suavidad) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(dentro / suavidad + 0.5f));

        static float HastaTramo(Vector2 p, Vector2 a, Vector2 b)
        {
            var eje = b - a;
            return (p - a - eje * Mathf.Clamp01(Vector2.Dot(p - a, eje) / eje.sqrMagnitude)).magnitude;
        }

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
