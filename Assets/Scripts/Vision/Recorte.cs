using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>Prepara la imagen de la cámara para el detector.</summary>
    public static class Recorte
    {
        /// <summary>
        /// Copia el cuadrado central de la cámara, ya derecho, en una imagen de lado x lado que empieza
        /// por la fila de arriba. Unity entrega los píxeles desde abajo y girados respecto a la pantalla.
        /// </summary>
        /// <param name="giro">WebCamTexture.videoRotationAngle: 0, 90, 180 o 270.</param>
        public static void CuadrarCentro(Color32[] origen, int ancho, int alto, int giro, bool espejoVertical,
            Color32[] destino, int lado)
        {
            var escala = (float)Mathf.Min(ancho, alto) / lado;
            var (coseno, seno) = (((giro % 360) + 360) % 360) switch
            {
                90 => (0, 1),
                180 => (-1, 0),
                270 => (0, -1),
                _ => (1, 0)
            };

            for (var fila = 0; fila < lado; fila++)
            {
                var dy = (lado * 0.5f - fila - 0.5f) * escala;
                for (var columna = 0; columna < lado; columna++)
                {
                    var dx = (columna + 0.5f - lado * 0.5f) * escala;
                    var x = dx * coseno - dy * seno;
                    var y = dx * seno + dy * coseno;
                    if (espejoVertical)
                        y = -y;

                    var px = Mathf.Clamp((int)(ancho * 0.5f + x), 0, ancho - 1);
                    var py = Mathf.Clamp((int)(alto * 0.5f + y), 0, alto - 1);
                    destino[fila * lado + columna] = origen[py * ancho + px];
                }
            }
        }
    }
}
