using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Modelo 3D de un arma con sus piezas móviles: el cargador que sale al recargar, o la corredera de la
    /// escopeta. Los prefabs los monta el menú LightWars > Preparar armas; el cañón apunta hacia +Z.
    /// </summary>
    sealed class ModeloArma
    {
        const float RecorridoCargador = 0.28f;
        const float RecorridoCorredera = 0.09f;

        readonly Transform cargador;
        readonly Transform corredera;
        readonly Transform fogonazo;

        public ModeloArma(Transform padre, string clave)
        {
            var modelo = Object.Instantiate(Resources.Load<GameObject>("Armas/" + clave), padre, false).transform;
            cargador = modelo.Find("Cargador");
            corredera = modelo.Find("Corredera");
            fogonazo = modelo.Find("Fogonazo");
        }

        /// <summary>La punta del cañón.</summary>
        public Vector3 Boca => fogonazo.position;

        /// <summary>Gira el destello, para que no salga igual en cada disparo.</summary>
        public void GirarFogonazo() => fogonazo.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        /// <param name="disparo">Segundos desde el último disparo.</param>
        /// <param name="recarga">Avance de la recarga, de 0 a 1, o null si no se está recargando.</param>
        public void Mover(float disparo, float? recarga)
        {
            fogonazo.gameObject.SetActive(disparo < 0.045f);

            if (cargador != null)
            {
                // Sale, desaparece por debajo de la pantalla y entra el nuevo.
                var fuera = recarga == null ? 0f : Tramo(recarga.Value, 0.14f, 0.34f) - Tramo(recarga.Value, 0.42f, 0.6f);
                cargador.localPosition = Vector3.down * (RecorridoCargador * fuera * fuera);
            }

            if (corredera != null)
            {
                // Tras cada disparo, y al terminar de recargar, se tira hacia atrás y vuelve.
                var atras = recarga == null
                    ? Tramo(disparo, 0.3f, 0.42f) - Tramo(disparo, 0.46f, 0.6f)
                    : Tramo(recarga.Value, 0.76f, 0.83f) - Tramo(recarga.Value, 0.86f, 0.94f);
                corredera.localPosition = Vector3.back * (RecorridoCorredera * atras);
            }
        }

        // De 0 a 1 entre los dos momentos, con arranque y frenada suaves.
        public static float Tramo(float momento, float inicio, float fin) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, fin, momento));
    }
}
