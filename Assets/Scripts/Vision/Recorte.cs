using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>Prepara la imagen de la cámara para el detector.</summary>
    public static class Recorte
    {
        const float ClaroIdeal = 235f;
        const float AclaradoMaximo = 6f;

        /// <summary>
        /// Copia el cuadrado central de la cámara, ya derecho, en una imagen de lado x lado que empieza
        /// por la fila de arriba. Unity entrega los píxeles desde abajo y girados respecto a la pantalla.
        /// </summary>
        /// <param name="giro">WebCamTexture.videoRotationAngle: 0, 90, 180 o 270.</param>
        /// <param name="zoom">Con 2 se copia la mitad central del cuadrado, al doble de tamaño. Con 0,5, el doble de
        /// ancho y de alto; lo que se sale de la cámara se rellena con su reflejo. Con negro, el detector tomaría el
        /// rectángulo de la imagen por una persona.</param>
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

            Color32 Leer(float x, float y) => origen[Reflejar(y, alto) * ancho + Reflejar(x, ancho)];

            static int Reflejar(float valor, int largo) =>
                valor >= 0f && valor < largo ? (int)valor : Mathf.Min((int)Mathf.PingPong(valor, largo), largo - 1);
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

            return Mathf.Clamp(ClaroIdeal / MasClaro(cuantos), 1f, AclaradoMaximo);
        }

        /// <summary>
        /// Por cuánto multiplicar el rojo, el verde y el azul para ver los colores como con luz de día. Una bombilla
        /// tiñe todo de amarillo, y sin esto una camiseta blanca parecería amarilla.
        /// </summary>
        public static Vector3 CorregirLuz(Color32[] imagen)
        {
            const int salto = 7;
            // Más allá no es la luz: es que casi todo lo que se ve es de un color.
            const float maximoPorColor = 1.35f;
            var (rojos, verdes, azules) = (new int[256], new int[256], new int[256]);
            for (var i = 0; i < imagen.Length; i += salto)
            {
                rojos[imagen[i].r]++;
                verdes[imagen[i].g]++;
                azules[imagen[i].b]++;
            }

            var claros = new Vector3(MasClaro(rojos), MasClaro(verdes), MasClaro(azules));
            var maximo = Mathf.Max(claros.x, Mathf.Max(claros.y, claros.z));
            var aclarado = Mathf.Clamp(ClaroIdeal / maximo, 1f, AclaradoMaximo);
            return aclarado * new Vector3(
                Mathf.Min(maximo / claros.x, maximoPorColor),
                Mathf.Min(maximo / claros.y, maximoPorColor),
                Mathf.Min(maximo / claros.z, maximoPorColor));
        }

        // Nivel que solo supera el 2 % más claro, que suele ser una lámpara o una ventana.
        static int MasClaro(int[] cuantos)
        {
            var total = 0;
            foreach (var n in cuantos)
                total += n;
            var sobran = total / 50;
            var claro = 255;
            while (claro > 1 && (sobran -= cuantos[claro]) > 0)
                claro--;
            return claro;
        }

        static Color32 Mezclar(Color32 a, Color32 b, Color32 c, Color32 d) => new(
            (byte)((a.r + b.r + c.r + d.r) / 4), (byte)((a.g + b.g + c.g + d.g) / 4),
            (byte)((a.b + b.b + c.b + d.b) / 4), 255);
    }
}
