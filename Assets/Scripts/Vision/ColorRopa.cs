using System;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Colores de camiseta que distinguen a los jugadores. Las claves coinciden con 02_salas.sql.
    /// No hay límites tajantes: cada píxel se parece más o menos a cada color, porque la luz los cambia mucho.
    /// </summary>
    public sealed class ColorRopa
    {
        public static readonly ColorRopa[] Todos =
        {
            new("rojo", "Rojo", new Color(0.85f, 0.15f, 0.15f), (h, viveza, v) => viveza * CercaDe(h, 0f, 40f)),
            new("azul", "Azul", new Color(0.15f, 0.35f, 0.9f), (h, viveza, v) => viveza * CercaDe(h, 225f, 60f)),
            new("verde", "Verde", new Color(0.1f, 0.6f, 0.25f), (h, viveza, v) => viveza * CercaDe(h, 125f, 65f)),
            new("amarillo", "Amarillo", new Color(0.95f, 0.8f, 0.1f), (h, viveza, v) => viveza * CercaDe(h, 50f, 32f)),
            new("blanco", "Blanco", new Color(0.92f, 0.92f, 0.92f), (h, viveza, v) => (1f - viveza) * Claro(v)),
            new("negro", "Negro", new Color(0.16f, 0.16f, 0.18f), (h, viveza, v) =>
                (1f - viveza) * (1f - Claro(v)) + viveza * 0.5f * (1f - Tramo(0.1f, 0.3f, v)))
        };

        readonly Func<float, float, float, float> parecido;

        public string Clave { get; }
        public string Nombre { get; }
        public Color Muestra { get; }

        ColorRopa(string clave, string nombre, Color muestra, Func<float, float, float, float> parecido)
        {
            Clave = clave;
            Nombre = nombre;
            Muestra = muestra;
            this.parecido = parecido;
        }

        public static ColorRopa Buscar(string clave) => Array.Find(Todos, c => c.Clave == clave);

        /// <summary>Cuánto se parece la zona a este color, de 0 a 1. La imagen empieza por la fila de arriba.</summary>
        /// <param name="luz">Corrección de <see cref="Recorte.CorregirLuz"/> para toda la imagen.</param>
        public float Parecido(Color32[] imagen, int lado, RectInt zona, Vector3 luz)
        {
            var suma = 0f;
            var total = 0;
            for (var y = Mathf.Max(zona.yMin, 0); y < Mathf.Min(zona.yMax, lado); y += 2)
            {
                for (var x = Mathf.Max(zona.xMin, 0); x < Mathf.Min(zona.xMax, lado); x += 2)
                {
                    var pixel = imagen[y * lado + x];
                    Color.RGBToHSV(new Color(
                        Mathf.Min(pixel.r * luz.x / 255f, 1f),
                        Mathf.Min(pixel.g * luz.y / 255f, 1f),
                        Mathf.Min(pixel.b * luz.z / 255f, 1f)), out var h, out var s, out var v);
                    // En lo casi gris o casi negro el tono es puro ruido y no dice nada.
                    suma += parecido(h * 360f, Tramo(0.12f, 0.4f, s) * Tramo(0.06f, 0.2f, v), v);
                    total++;
                }
            }
            return total == 0 ? 0f : suma / total;
        }

        static float CercaDe(float tono, float centro, float alcance) =>
            Mathf.Max(0f, 1f - Mathf.Abs(Mathf.DeltaAngle(tono, centro)) / alcance);

        static float Claro(float v) => Tramo(0.3f, 0.65f, v);

        /// <summary>De 0 a 1, sin saltos, al ir de inicio a fin.</summary>
        internal static float Tramo(float inicio, float fin, float valor) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, fin, valor));
    }
}
