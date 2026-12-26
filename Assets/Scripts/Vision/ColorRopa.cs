using System;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>Colores de camiseta que distinguen a los jugadores. Las claves coinciden con 02_salas.sql.</summary>
    public sealed class ColorRopa
    {
        public static readonly ColorRopa[] Todos =
        {
            new("rojo", "Rojo", new Color(0.85f, 0.15f, 0.15f), (h, s, v) => s > 0.45f && v > 0.2f && (h < 14f || h > 346f)),
            new("azul", "Azul", new Color(0.15f, 0.35f, 0.9f), (h, s, v) => s > 0.35f && v > 0.15f && h > 185f && h < 262f),
            new("verde", "Verde", new Color(0.1f, 0.6f, 0.25f), (h, s, v) => s > 0.25f && v > 0.15f && h > 75f && h < 172f),
            new("amarillo", "Amarillo", new Color(0.95f, 0.8f, 0.1f), (h, s, v) => s > 0.4f && v > 0.35f && h > 38f && h < 70f),
            new("blanco", "Blanco", new Color(0.92f, 0.92f, 0.92f), (h, s, v) => s < 0.2f && v > 0.6f),
            new("negro", "Negro", new Color(0.16f, 0.16f, 0.18f), (h, s, v) => v < 0.22f)
        };

        readonly Func<float, float, float, bool> esDeEsteColor;

        public string Clave { get; }
        public string Nombre { get; }
        public Color Muestra { get; }

        ColorRopa(string clave, string nombre, Color muestra, Func<float, float, float, bool> esDeEsteColor)
        {
            Clave = clave;
            Nombre = nombre;
            Muestra = muestra;
            this.esDeEsteColor = esDeEsteColor;
        }

        public static ColorRopa Buscar(string clave) => Array.Find(Todos, c => c.Clave == clave);

        /// <summary>Parte de la zona, de 0 a 1, que tiene este color. La imagen empieza por la fila de arriba.</summary>
        public float Presencia(Color32[] imagen, int lado, RectInt zona)
        {
            int coinciden = 0, total = 0;
            for (var y = Mathf.Max(zona.yMin, 0); y < Mathf.Min(zona.yMax, lado); y += 2)
            {
                for (var x = Mathf.Max(zona.xMin, 0); x < Mathf.Min(zona.xMax, lado); x += 2)
                {
                    Color.RGBToHSV(imagen[y * lado + x], out var h, out var s, out var v);
                    if (esDeEsteColor(h * 360f, s, v))
                        coinciden++;
                    total++;
                }
            }
            return total == 0 ? 0f : (float)coinciden / total;
        }
    }
}
