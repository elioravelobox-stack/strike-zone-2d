using UnityEngine;

namespace LightWars.AR
{
    /// <summary>
    /// Decide si el sensor de giro es de fiar comparándolo con lo que se mueve la imagen y con el acelerómetro. Hay
    /// teléfonos que dicen tenerlo pero siempre dan la misma lectura, o no notan los giros a los lados.
    /// </summary>
    public sealed class ComprobadorSensor
    {
        const float SegundosPorTramo = 0.5f;
        const float GradosPorTramo = 8f;
        const float ParteMinima = 0.4f;
        const int TramosParaDecidir = 3;

        // Un salto así entre dos fotogramas no es un giro: es la primera lectura o el teléfono boca abajo.
        const float SaltoImposible = 45f;

        // Nadie inclina así un teléfono con la mano sin girarlo también un poco. Con menos, el sensor está parado.
        const float InclinacionParaDecidir = 8f;
        const float InclinacionMinima = 1f;
        const float GiroMinimo = 0.4f;
        const float SuavizadoDeInclinacion = 6f;

        struct Recorrido
        {
            float menor, mayor;
            bool empezado;

            public float Ancho => mayor - menor;

            public void Anotar(float valor)
            {
                (menor, mayor) = empezado ? (Mathf.Min(menor, valor), Mathf.Max(mayor, valor)) : (valor, valor);
                empezado = true;
            }
        }

        Recorrido inclinado, inclinadoSensor, giradoSensor;
        float inclinacionSuave = float.NaN;
        float rumboSensor;
        float giroSensor;
        float giroImagen;
        float finTramo;
        int aFavor;
        int enContra;

        /// <summary>Null mientras no haya girado lo suficiente para saberlo.</summary>
        public bool? Fiable { get; private set; }

        /// <summary>
        /// Compara el sensor con el acelerómetro, que tienen todos los teléfonos. No depende de que la cámara vea bien.
        /// </summary>
        /// <param name="inclinacion">Grados que se inclina el teléfono según el acelerómetro.</param>
        /// <param name="segunSensor">Los mismos grados según el sensor de giro.</param>
        /// <param name="gradosSensor">Los que giró a los lados desde la llamada anterior.</param>
        public void Comparar(float inclinacion, float segunSensor, float gradosSensor, float segundos)
        {
            if (Fiable != null)
                return;

            // El pulso y los golpes engañan al acelerómetro: solo cuenta lo que dura.
            inclinacionSuave = float.IsNaN(inclinacionSuave) ? inclinacion
                : Mathf.Lerp(inclinacionSuave, inclinacion, 1f - Mathf.Exp(-SuavizadoDeInclinacion * segundos));
            inclinado.Anotar(inclinacionSuave);
            inclinadoSensor.Anotar(segunSensor);
            if (Mathf.Abs(gradosSensor) < SaltoImposible)
                rumboSensor += gradosSensor;
            giradoSensor.Anotar(rumboSensor);
            if (inclinado.Ancho >= InclinacionParaDecidir && (inclinadoSensor.Ancho < InclinacionMinima || giradoSensor.Ancho < GiroMinimo))
                Fiable = false;
        }

        /// <summary>Recibe los grados que giró cada uno desde la llamada anterior.</summary>
        public void Anotar(float gradosSensor, float gradosImagen, float ahora)
        {
            if (Fiable != null)
                return;

            if (Mathf.Abs(gradosSensor) < SaltoImposible)
                giroSensor += gradosSensor;
            giroImagen += gradosImagen;
            if (ahora < finTramo)
                return;

            var sensorSigue = giroSensor * Mathf.Sign(giroImagen) >= Mathf.Abs(giroImagen) * ParteMinima;
            if (Mathf.Abs(giroSensor) >= GradosPorTramo)
                aFavor++;
            else if (Mathf.Abs(giroImagen) >= GradosPorTramo && !sensorSigue)
                enContra++;

            if (aFavor >= TramosParaDecidir)
                Fiable = true;
            else if (enContra >= TramosParaDecidir)
                Fiable = false;

            giroSensor = giroImagen = 0f;
            finTramo = ahora + SegundosPorTramo;
        }
    }
}
