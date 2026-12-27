using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Mide cuánto se desplaza lo que ve la cámara, como hace un ratón óptico. Compara cada imagen con una
    /// de referencia: primero en miniatura, para encontrar giros rápidos, y luego con más detalle.
    /// </summary>
    public sealed class MovimientoImagen
    {
        const int LadoFino = 96;
        const int Niveles = 3;
        const int LadoMiniatura = LadoFino >> (Niveles - 1);

        // Casillas que se buscan a cada lado en la miniatura, y al afinar en los demás niveles.
        const int Alcance = 10;
        const int Ajuste = 1;

        // Donde no hay detalles que lo distingan, gana lo más parecido a la medida anterior: si solo se ve
        // el borde del suelo, por ejemplo, no se sabe si se gira a los lados y no hay que inventarlo.
        const float CosteDeAlejarse = 0.02f;

        // Una pared lisa o la oscuridad no tienen detalles que seguir.
        const float DetalleMinimo = 2f;
        const float BrilloNormal = 60f;
        const float RefuerzoMaximo = 6f;
        const float ParecidoExigido = 0.65f;
        const float ParecidoParaSeguir = 0.45f;

        // La referencia se cambia antes de que salga de la vista.
        const float DesplazamientoMaximo = 0.2f;

        readonly Color32[] muestra = new Color32[LadoFino * 2 * LadoFino * 2];
        readonly float[] diferencias = new float[(2 * Alcance + 1) * (2 * Alcance + 1)];
        float[][] actual = CrearNiveles();
        float[][] referencia = CrearNiveles();
        Vector2 desplazamiento;
        float esperado;
        bool hayReferencia;

        public void Reiniciar() => hayReferencia = false;

        /// <summary>Hacia dónde se cree que se movió la imagen desde la anterior: tan probable como que siga quieta.</summary>
        public void Esperar(float avance) => esperado = avance;

        /// <summary>
        /// Devuelve false si la imagen no permite saberlo. El avance va en fracciones del cuadrado central
        /// de la cámara: positivo si la imagen se movió a la derecha o hacia arriba desde la última medida.
        /// </summary>
        public bool Medir(Color32[] pixeles, int ancho, int alto, int giro, bool espejoVertical, out Vector2 avance)
        {
            avance = Vector2.zero;
            Reducir(pixeles, ancho, alto, giro, espejoVertical);
            if (Detalle(actual[Niveles - 1]) < DetalleMinimo)
            {
                hayReferencia = false;
                return false;
            }

            if (!hayReferencia)
            {
                TomarReferencia();
                return false;
            }

            var parecido = Comparar(out var nuevo);
            if (parecido > ParecidoExigido)
            {
                TomarReferencia();
                return false;
            }

            avance = nuevo - desplazamiento;
            desplazamiento = nuevo;
            if (nuevo.magnitude > DesplazamientoMaximo || parecido > ParecidoParaSeguir)
                TomarReferencia();
            return true;
        }

        void TomarReferencia()
        {
            (actual, referencia) = (referencia, actual);
            desplazamiento = Vector2.zero;
            hayReferencia = true;
        }

        // Devuelve qué parte de la diferencia normal queda en el mejor encaje: cuanto menos, más seguro.
        float Comparar(out Vector2 nuevo)
        {
            const int miniatura = Niveles - 1;
            var n = 0;
            for (var y = -Alcance; y <= Alcance; y++)
            {
                for (var x = -Alcance; x <= Alcance; x++)
                    diferencias[n++] = Diferencia(miniatura, x, y);
            }
            var normal = Mathf.Max(Media(diferencias), 0.001f);

            n = 0;
            var mejor = float.MaxValue;
            int mejorX = 0, mejorY = 0;
            for (var y = -Alcance; y <= Alcance; y++)
            {
                for (var x = -Alcance; x <= Alcance; x++)
                {
                    var coste = diferencias[n++] + normal * Lejania(miniatura, x, y);
                    if (coste >= mejor)
                        continue;
                    mejor = coste;
                    (mejorX, mejorY) = (x, y);
                }
            }
            var parecido = Diferencia(miniatura, mejorX, mejorY) / normal;

            for (var nivel = miniatura - 1; nivel >= 0; nivel--)
                (mejorX, mejorY) = Afinar(nivel, mejorX * 2, mejorY * 2, normal);

            nuevo = new Vector2(
                mejorX + Fraccion(Diferencia(0, mejorX - 1, mejorY), Diferencia(0, mejorX, mejorY), Diferencia(0, mejorX + 1, mejorY)),
                mejorY + Fraccion(Diferencia(0, mejorX, mejorY - 1), Diferencia(0, mejorX, mejorY), Diferencia(0, mejorX, mejorY + 1)))
                / LadoFino;
            return parecido;
        }

        float Lejania(int nivel, int x, int y)
        {
            var lado = LadoFino >> nivel;
            return CosteDeAlejarse * LadoMiniatura / lado
                   * (Fuera(x, desplazamiento.x * lado, (desplazamiento.x + esperado) * lado) + Mathf.Abs(y - desplazamiento.y * lado));
        }

        static float Fuera(float x, float a, float b) => Mathf.Max(Mathf.Min(a, b) - x, x - Mathf.Max(a, b), 0f);

        (int, int) Afinar(int nivel, int centroX, int centroY, float normal)
        {
            var mejor = float.MaxValue;
            var elegido = (centroX, centroY);
            for (var y = centroY - Ajuste; y <= centroY + Ajuste; y++)
            {
                for (var x = centroX - Ajuste; x <= centroX + Ajuste; x++)
                {
                    var coste = Diferencia(nivel, x, y) + normal * Lejania(nivel, x, y);
                    if (coste >= mejor)
                        continue;
                    mejor = coste;
                    elegido = (x, y);
                }
            }
            return elegido;
        }

        // Posición exacta entre casillas, a partir de lo que cambian las dos vecinas.
        static float Fraccion(float antes, float centro, float despues)
        {
            var pendiente = Mathf.Max(antes, despues) - centro;
            return pendiente <= 0f ? 0f : Mathf.Clamp((antes - despues) / (2f * pendiente), -0.5f, 0.5f);
        }

        // Diferencia media si lo que estaba en la referencia se hubiera movido (x, y) casillas.
        float Diferencia(int nivel, int x, int y)
        {
            var lado = LadoFino >> nivel;
            var antes = referencia[nivel];
            var ahora = actual[nivel];
            var desdeX = Mathf.Max(0, -x);
            var hastaX = Mathf.Min(lado, lado - x);
            var desdeY = Mathf.Max(0, -y);
            var hastaY = Mathf.Min(lado, lado - y);
            if (hastaX <= desdeX || hastaY <= desdeY)
                return float.MaxValue;

            var suma = 0f;
            for (var fila = desdeY; fila < hastaY; fila++)
            {
                var i = fila * lado + desdeX;
                var j = (fila + y) * lado + desdeX + x;
                for (var fin = i + hastaX - desdeX; i < fin; i++, j++)
                {
                    var resta = ahora[j] - antes[i];
                    suma += resta < 0f ? -resta : resta;
                }
            }
            return suma / ((hastaX - desdeX) * (hastaY - desdeY));
        }

        // Pasa el centro de la cámara a grises en tres tamaños, con la fila de abajo primero.
        void Reducir(Color32[] pixeles, int ancho, int alto, int giro, bool espejoVertical)
        {
            const int doble = LadoFino * 2;
            Recorte.CuadrarCentro(pixeles, ancho, alto, giro, espejoVertical, muestra, doble);
            var fino = actual[0];
            for (var y = 0; y < LadoFino; y++)
            {
                var arriba = (doble - 2 - 2 * y) * doble;
                for (var x = 0; x < LadoFino; x++)
                {
                    var i = arriba + 2 * x;
                    fino[y * LadoFino + x] =
                        0.25f * (Gris(muestra[i]) + Gris(muestra[i + 1]) + Gris(muestra[i + doble]) + Gris(muestra[i + doble + 1]));
                }
            }

            for (var nivel = 1; nivel < Niveles; nivel++)
            {
                var origen = actual[nivel - 1];
                var destino = actual[nivel];
                var lado = LadoFino >> nivel;
                for (var y = 0; y < lado; y++)
                {
                    for (var x = 0; x < lado; x++)
                    {
                        var i = (2 * y * lado + x) * 2;
                        destino[y * lado + x] = 0.25f * (origen[i] + origen[i + 1] + origen[i + 2 * lado] + origen[i + 2 * lado + 1]);
                    }
                }
            }

            // La cámara aclara y oscurece sola: se quita el brillo medio para no confundirlo con movimiento.
            // Y con poca luz los detalles son los mismos, pero más débiles: se refuerzan.
            var refuerzo = Mathf.Clamp(BrilloNormal / Mathf.Max(Media(actual[Niveles - 1]), 1f), 1f, RefuerzoMaximo);
            foreach (var nivel in actual)
            {
                var media = Media(nivel);
                for (var i = 0; i < nivel.Length; i++)
                    nivel[i] = (nivel[i] - media) * refuerzo;
            }
        }

        static float Gris(Color32 c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        static float Media(float[] valores)
        {
            var suma = 0f;
            foreach (var valor in valores)
                suma += valor;
            return suma / valores.Length;
        }

        static float Detalle(float[] sinBrillo)
        {
            var suma = 0f;
            foreach (var valor in sinBrillo)
                suma += Mathf.Abs(valor);
            return suma / sinBrillo.Length;
        }

        static float[][] CrearNiveles()
        {
            var niveles = new float[Niveles][];
            for (var i = 0; i < Niveles; i++)
                niveles[i] = new float[(LadoFino >> i) * (LadoFino >> i)];
            return niveles;
        }
    }
}
