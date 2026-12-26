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
        /// <param name="zoom">Con 2 se copia la mitad central del cuadrado, al doble de tamaño.</param>
        /// <param name="promediar">Mezcla cuatro píxeles por punto: tarda más, pero conserva mejor lo pequeño.</param>
        public static void CuadrarCentro(Color32[] origen, int ancho, int alto, int giro, bool espejoVertical,
            Color32[] destino, int lado, float zoom = 1f, bool promediar = false)
        {
            var escala = Mathf.Min(ancho, alto) / (lado * zoom);
            var cuarto = escala * 0.25f;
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

                    x += ancho * 0.5f;
                    y += alto * 0.5f;
                    destino[fila * lado + columna] = promediar
                        ? Mezclar(Leer(x - cuarto, y - cuarto), Leer(x + cuarto, y - cuarto),
                            Leer(x - cuarto, y + cuarto), Leer(x + cuarto, y + cuarto))
                        : Leer(x, y);
                }
            }

            Color32 Leer(float x, float y) =>
                origen[Mathf.Clamp((int)y, 0, alto - 1) * ancho + Mathf.Clamp((int)x, 0, ancho - 1)];
        }

        /// <summary>
        /// Por cuánto hay que multiplicar la imagen para que lo más claro llegue casi a blanco. De noche o en
        /// interiores la cámara la entrega oscura, y así el detector reconoce a la gente desde más lejos.
        /// </summary>
        public static float Aclarado(Color32[] imagen)
        {
            const int salto = 7;
            var cuantos = new int[256];
            for (var i = 0; i < imagen.Length; i += salto)
                cuantos[(imagen[i].r + 2 * imagen[i].g + imagen[i].b) / 4]++;

            // Se deja fuera el 2 % más claro: suele ser una lámpara o una ventana.
            var sobran = imagen.Length / salto / 50;
            var claro = 255;
            while (claro > 1 && (sobran -= cuantos[claro]) > 0)
                claro--;
            return Mathf.Clamp(235f / claro, 1f, 6f);
        }

        static Color32 Mezclar(Color32 a, Color32 b, Color32 c, Color32 d) => new(
            (byte)((a.r + b.r + c.r + d.r) / 4), (byte)((a.g + b.g + c.g + d.g) / 4),
            (byte)((a.b + b.b + c.b + d.b) / 4), 255);
    }
}
