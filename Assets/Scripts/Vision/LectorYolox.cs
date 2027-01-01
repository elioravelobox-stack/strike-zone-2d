using System;
using System.Collections.Generic;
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

        /// <summary>
        /// Parte de la imagen que puede ocupar alguien para fiarse. Donde no hay nadie, el detector ve a veces una
        /// "persona" que la llena casi entera: ropa colgada, muebles... Con sitio alrededor casi nunca se equivoca.
        /// </summary>
        public const float TamanoFiable = 0.6f;

        // Parte en común que deben tener dos recuadros para ser de la misma persona.
        const float MismoCuerpo = 0.6f;

        static readonly int[] Pasos = { 8, 16, 32 };

        /// <param name="margenMinimo">Píxeles que se admiten fuera del cuerpo, para rivales lejanos y muy finos.</param>
        public static (Rect caja, float confianza)? PersonaEnCentro(ReadOnlySpan<float> salida, int lado, float margenMinimo = 0f) =>
            Mejor(salida, lado, Persona, new Vector2(lado, lado) / 2f, margenMinimo);

        /// <summary>
        /// Objeto de esa clase que contiene el punto. Si hay varios, el que lo tiene más al centro: con dos personas
        /// juntas, la más clara puede ser la de al lado. Los que llenan la imagen, solo si no hay otro.
        /// </summary>
        public static (Rect caja, float confianza)? Mejor(ReadOnlySpan<float> salida, int lado, int clase, Vector2 punto,
            float margenMinimo = 0f)
        {
            var vistos = new List<(Rect caja, float confianza)>();
            (Rect caja, float confianza)? elegido = null;
            var (mejorNota, cabeElegido) = (0f, false);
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
                        if (confianza <= ConfianzaMinima)
                            continue;

                        var ancho = Mathf.Exp(salida[i + 2]) * paso;
                        var alto = Mathf.Exp(salida[i + 3]) * paso;
                        var caja = new Rect(
                            (salida[i] + columna) * paso - ancho / 2f,
                            (salida[i + 1] + fila) * paso - alto / 2f, ancho, alto);
                        var margen = Mathf.Max(ancho * Margen, margenMinimo);
                        var amplia = new Rect(caja.x - margen, caja.y, ancho + 2f * margen, alto);
                        if (!amplia.Contains(punto))
                            continue;

                        vistos.Add((caja, confianza));
                        var cabe = Mathf.Max(ancho, alto) <= lado * TamanoFiable;
                        // En el borde vale la mitad que en el centro del cuerpo.
                        var nota = confianza * (1f - Mathf.Abs(punto.x - caja.center.x) / amplia.width);
                        if (elegido != null && (cabe == cabeElegido ? nota <= mejorNota : cabeElegido))
                            continue;
                        (elegido, mejorNota, cabeElegido) = ((caja, confianza), nota, cabe);
                    }
                }
            }
            if (elegido == null)
                return null;

            // De cada persona salen varios recuadros casi iguales: el bueno es el más claro.
            var mejor = elegido.Value;
            foreach (var visto in vistos)
            {
                if (visto.confianza > mejor.confianza && Coinciden(visto.caja, elegido.Value.caja)
                    && (!cabeElegido || Mathf.Max(visto.caja.width, visto.caja.height) <= lado * TamanoFiable))
                    mejor = visto;
            }
            return mejor;
        }

        static bool Coinciden(Rect uno, Rect otro)
        {
            var ancho = Mathf.Min(uno.xMax, otro.xMax) - Mathf.Max(uno.xMin, otro.xMin);
            var alto = Mathf.Min(uno.yMax, otro.yMax) - Mathf.Max(uno.yMin, otro.yMin);
            if (ancho <= 0f || alto <= 0f)
                return false;
            var comun = ancho * alto;
            return comun > MismoCuerpo * (uno.width * uno.height + otro.width * otro.height - comun);
        }
    }
}
