using System;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>Convierte la salida de YOLOX en recuadros.</summary>
    public static class LectorYolox
    {
        public const int Persona = 0;
        const int ValoresPorCasilla = 85;
        const float ConfianzaMinima = 0.3f;

        // Se apunta con la mano: se admite rozar el borde del cuerpo.
        const float Margen = 0.12f;

        // Donde no hay nadie, el detector a veces ve una "persona" que llena la imagen entera. Pasó en 46 de 288
        // imágenes sin gente, y en 43 el recuadro era más ancho que esto. Una de verdad solo la llena a menos de un
        // metro o con demasiada ampliación, y entonces se la vuelve a ver al reducirla.
        const float AnchoMaximo = 0.85f;

        static readonly int[] Pasos = { 8, 16, 32 };

        /// <param name="margenMinimo">Píxeles que se admiten fuera del cuerpo, para rivales lejanos y muy finos.</param>
        public static (Rect caja, float confianza)? PersonaEnCentro(ReadOnlySpan<float> salida, int lado, float margenMinimo = 0f) =>
            Mejor(salida, lado, Persona, new Vector2(lado, lado) / 2f, margenMinimo);

        /// <summary>Objeto de esa clase con más confianza que contiene el punto.</summary>
        public static (Rect caja, float confianza)? Mejor(ReadOnlySpan<float> salida, int lado, int clase, Vector2 punto,
            float margenMinimo = 0f)
        {
            (Rect, float)? mejor = null;
            var maxima = ConfianzaMinima;
            var i = 0;

            // Tres rejillas, de casillas pequeñas a grandes, para objetos lejanos y cercanos.
            foreach (var paso in Pasos)
            {
                var casillas = lado / paso;
                for (var fila = 0; fila < casillas; fila++)
                {
                    for (var columna = 0; columna < casillas; columna++, i += ValoresPorCasilla)
                    {
                        var confianza = salida[i + 4] * salida[i + 5 + clase];
                        if (confianza <= maxima)
                            continue;

                        var ancho = Mathf.Exp(salida[i + 2]) * paso;
                        if (ancho > lado * AnchoMaximo)
                            continue;
                        var alto = Mathf.Exp(salida[i + 3]) * paso;
                        var caja = new Rect(
                            (salida[i] + columna) * paso - ancho / 2f,
                            (salida[i + 1] + fila) * paso - alto / 2f, ancho, alto);
                        var margen = Mathf.Max(ancho * Margen, margenMinimo);
                        var amplia = new Rect(caja.x - margen, caja.y, ancho + 2f * margen, alto);
                        if (!amplia.Contains(punto))
                            continue;

                        maxima = confianza;
                        mejor = (caja, confianza);
                    }
                }
            }
            return mejor;
        }
    }
}
