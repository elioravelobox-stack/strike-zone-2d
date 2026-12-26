using LightWars.Vision;
using UnityEngine;

namespace LightWars.AR
{
    /// <summary>
    /// Orientación para teléfonos sin giroscopio: hacia dónde gira sale del movimiento de la imagen,
    /// y cuánto se inclina, del acelerómetro, que tienen todos.
    /// </summary>
    public sealed class GiroPorImagen
    {
        // El acelerómetro tiembla con la mano: con buena imagen solo corrige despacio.
        const float CorreccionConImagen = 1.5f;
        const float CorreccionSinImagen = 8f;
        const float SegundosDeConfianza = 0.3f;

        readonly MovimientoImagen movimiento = new();
        float inclinacion;
        float ladeo;
        float arrastreVertical;
        float imagenValidaHasta;
        int giroAnterior;

        /// <summary>Grados girados a la derecha. No se limita a 360, para poder medir vueltas completas.</summary>
        public float Rumbo { get; private set; }

        public Quaternion Orientacion => Quaternion.Euler(inclinacion + arrastreVertical, Rumbo, ladeo);

        /// <summary>Continúa desde una orientación, para que la escena no dé un salto.</summary>
        public void Empezar(Quaternion desde)
        {
            var angulos = desde.eulerAngles;
            inclinacion = Mathf.DeltaAngle(0f, angulos.x);
            ladeo = Mathf.DeltaAngle(0f, angulos.z);
            Rumbo = angulos.y;
            arrastreVertical = 0f;
            movimiento.Reiniciar();
        }

        /// <param name="campo">
        /// Tangente del ángulo que ocupa en la pantalla el cuadrado central de la cámara. Con ella los objetos
        /// se mueven lo mismo que el fondo.
        /// </param>
        public void VerImagen(Color32[] pixeles, int ancho, int alto, int giro, bool espejoVertical, float campo, float ahora)
        {
            // Al girar la pantalla la imagen queda en otra postura: no se puede comparar con la anterior.
            if (giro != giroAnterior)
                movimiento.Reiniciar();
            giroAnterior = giro;
            if (!movimiento.Medir(pixeles, ancho, alto, giro, espejoVertical, out var avance))
                return;
            imagenValidaHasta = ahora + SegundosDeConfianza;

            // Con el teléfono ladeado, girar mueve la imagen en diagonal.
            var seno = Mathf.Sin(ladeo * Mathf.Deg2Rad);
            var coseno = Mathf.Cos(ladeo * Mathf.Deg2Rad);
            var horizontal = avance.x * coseno - avance.y * seno;
            var vertical = avance.x * seno + avance.y * coseno;

            // Mirando hacia arriba o abajo, el mismo giro mueve menos la imagen.
            var alcance = Mathf.Max(Mathf.Cos(inclinacion * Mathf.Deg2Rad), 0.3f);
            Rumbo -= Mathf.Atan(horizontal * campo) * Mathf.Rad2Deg / alcance;
            inclinacion += Mathf.Atan(vertical * campo) * Mathf.Rad2Deg;
        }

        /// <param name="aceleracion">Lectura del acelerómetro: hacia dónde está el suelo respecto a la pantalla.</param>
        public void Inclinar(Vector3 aceleracion, float ahora, float segundos)
        {
            if (aceleracion.sqrMagnitude < 0.1f)
                return;

            var abajo = aceleracion.normalized;
            var rapidez = ahora < imagenValidaHasta ? CorreccionConImagen : CorreccionSinImagen;
            inclinacion = Mathf.Lerp(inclinacion, InclinacionDe(abajo), 1f - Mathf.Exp(-rapidez * segundos));

            // Apuntando recto al suelo o al techo el ladeo no se puede saber: se deja como estaba.
            if (Mathf.Abs(abajo.z) < 0.9f)
                ladeo = Mathf.LerpAngle(ladeo, LadeoDe(abajo), 1f - Mathf.Exp(-CorreccionSinImagen * segundos));
        }

        /// <summary>Gira con el dedo, por si la cámara no ve nada que pueda seguir.</summary>
        public void Arrastrar(Vector2 grados)
        {
            Rumbo -= grados.x;
            arrastreVertical = Mathf.Clamp(arrastreVertical + grados.y, -85f, 85f);
        }

        // La pantalla mira al jugador y la cámara al lado contrario: de ahí el signo de z.
        static float InclinacionDe(Vector3 abajo) => -Mathf.Asin(Mathf.Clamp(abajo.z, -1f, 1f)) * Mathf.Rad2Deg;
        static float LadeoDe(Vector3 abajo) => Mathf.Atan2(-abajo.x, -abajo.y) * Mathf.Rad2Deg;
    }
}
