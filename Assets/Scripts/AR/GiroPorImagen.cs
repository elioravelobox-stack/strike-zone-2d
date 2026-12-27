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

        // Al girar rápido la imagen sale borrosa y no se puede medir: durante este rato se sigue girando igual.
        const float SegundosSinVer = 0.45f;
        const float SegundosParaCorregir = 0.8f;
        const float RapidezMaxima = 220f;

        readonly MovimientoImagen movimiento = new();
        float inclinacion;
        float ladeo;
        float arrastreVertical;
        float imagenValidaHasta;
        float ultimaMedida;
        float ultimaImagen;
        float rapidez;
        float supuesto;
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
            rapidez = supuesto = 0f;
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
            var desdeLaAnterior = Mathf.Min(ahora - ultimaImagen, 0.25f);
            ultimaImagen = ahora;
            // Lo más probable es que siga girando como iba: la imagen se busca también por ahí.
            var esperado = Mathf.Clamp(rapidez * desdeLaAnterior, -40f, 40f);
            movimiento.Esperar(-Mathf.Tan(esperado * Mathf.Deg2Rad) / campo);
            if (!movimiento.Medir(pixeles, ancho, alto, giro, espejoVertical, out var avance))
            {
                if (ahora - ultimaMedida > SegundosSinVer)
                    return;
                supuesto += esperado;
                Rumbo += esperado;
                return;
            }
            imagenValidaHasta = ahora + SegundosDeConfianza;

            // Con el teléfono ladeado, girar mueve la imagen en diagonal.
            var seno = Mathf.Sin(ladeo * Mathf.Deg2Rad);
            var coseno = Mathf.Cos(ladeo * Mathf.Deg2Rad);
            var horizontal = avance.x * coseno - avance.y * seno;
            var vertical = avance.x * seno + avance.y * coseno;

            // Mirando hacia arriba o abajo, el mismo giro mueve menos la imagen.
            var alcance = Mathf.Max(Mathf.Cos(inclinacion * Mathf.Deg2Rad), 0.3f);
            var girado = -Mathf.Atan(horizontal * campo) * Mathf.Rad2Deg / alcance;
            var nueva = Mathf.Clamp(girado / Mathf.Max(desdeLaAnterior, 0.01f), -RapidezMaxima, RapidezMaxima);
            // En el rato sin ver se supuso que seguía igual, pero pudo frenar o dar la vuelta. Ahora se sabe a qué
            // rapidez iba antes y después: la media acierta más.
            if (ahora - ultimaMedida < SegundosParaCorregir)
                Rumbo += (rapidez + nueva) * 0.5f * (ahora - ultimaMedida - desdeLaAnterior) - supuesto;
            Rumbo += girado;
            supuesto = 0f;
            rapidez = nueva;
            ultimaMedida = ahora;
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

        /// <summary>Gira con el dedo, por si la cámara no ve nada que pueda seguir. Va igual que en los mapas.</summary>
        public void Arrastrar(Vector2 grados)
        {
            Rumbo += grados.x;
            arrastreVertical = Mathf.Clamp(arrastreVertical - grados.y, -85f, 85f);
        }

        // La pantalla mira al jugador y la cámara al lado contrario: de ahí el signo de z.
        public static float InclinacionDe(Vector3 abajo) => -Mathf.Asin(Mathf.Clamp(abajo.z, -1f, 1f)) * Mathf.Rad2Deg;
        static float LadeoDe(Vector3 abajo) => Mathf.Atan2(-abajo.x, -abajo.y) * Mathf.Rad2Deg;
    }
}
