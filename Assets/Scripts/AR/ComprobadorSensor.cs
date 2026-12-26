using UnityEngine;

namespace LightWars.AR
{
    /// <summary>
    /// Decide si el sensor de giro es de fiar comparándolo con lo que se mueve la imagen. Hay teléfonos
    /// que dicen tenerlo pero siempre dan la misma lectura, o no notan los giros a los lados.
    /// </summary>
    public sealed class ComprobadorSensor
    {
        const float SegundosPorTramo = 0.5f;
        const float GradosPorTramo = 8f;
        const float ParteMinima = 0.4f;
        const int TramosParaDecidir = 3;

        // Un salto así entre dos fotogramas no es un giro: es la primera lectura o el teléfono boca abajo.
        const float SaltoImposible = 45f;

        float giroSensor;
        float giroImagen;
        float finTramo;
        int aFavor;
        int enContra;

        /// <summary>Null mientras no haya girado lo suficiente para saberlo.</summary>
        public bool? Fiable { get; private set; }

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
