using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Modelo 3D de un arma con sus piezas móviles: el cargador que sale al recargar, o la corredera de la
    /// escopeta, y por dónde va la mano que las mueve. Los prefabs los monta el menú LightWars > Preparar armas; el cañón apunta
    /// hacia +Z.
    /// </summary>
    public sealed class ModeloArma
    {
        const float RecorridoCargador = 0.28f;
        const float RecorridoCorredera = 0.09f;
        const float RecorridoCerrojo = 0.07f;
        const int Cartuchos = 3;
        // De lo que sujeta la mano izquierda a su muñeca.
        static readonly Vector3 HastaLaMuneca = new(-0.05f, -0.015f, 0.03f);
        // De donde se tira para montar el arma, y por donde entran los cartuchos de la escopeta.
        static readonly Vector3 Cerrojo = new(-0.1f, 0.1f, 0.05f);
        // Para llegar al cerrojo por encima, con la palma hacia abajo: cuánto gira la muñeca sobre sí misma (y) y bajan los dedos (z).
        static readonly Vector3 GiroEnCerrojo = new(0f, -120f, -35f);
        static readonly Vector3 Recamara = new(0f, -0.05f, 0.1f);
        // De donde salen los cargadores y los cartuchos nuevos: por debajo de la pantalla.
        static readonly Vector3 Bolsillo = new(-0.12f, -0.36f, -0.06f);

        static readonly string[] Texturas = { "_BaseMap", "_MetallicGlossMap", "_BumpMap" };
        static readonly int AlArma = Shader.PropertyToID("_AlArma");
        static readonly Dictionary<(Material, DatosCamuflaje), Material> camuflados = new();

        readonly Transform cargador;
        readonly Transform corredera;
        readonly Transform fogonazo;
        readonly Transform visor;
        // Por dónde se agarra el cargador.
        readonly Vector3 asa;

        /// <param name="camuflaje">Null para dejarla con su aspecto original.</param>
        public ModeloArma(Transform padre, string clave, DatosCamuflaje camuflaje)
        {
            var modelo = Object.Instantiate(Resources.Load<GameObject>("Armas/" + clave), padre, false).transform;
            cargador = modelo.Find("Cargador");
            corredera = modelo.Find("Corredera");
            fogonazo = modelo.Find("Fogonazo");
            visor = modelo.Find("Visor");
            if (cargador != null)
                asa = Asa(modelo);
            if (camuflaje != null)
                Camuflar(modelo, camuflaje);
        }

        /// <summary>El centro del cristal por el que se apunta, medido desde el arma.</summary>
        public Vector3 Visor => visor.localPosition;

        // El fogonazo se libra por estar apagado, y el visor es igual en todas.
        void Camuflar(Transform modelo, DatosCamuflaje camuflaje)
        {
            var bloque = new MaterialPropertyBlock();
            foreach (var pieza in modelo.GetComponentsInChildren<MeshRenderer>())
            {
                if (pieza.transform.IsChildOf(visor))
                    continue;
                pieza.sharedMaterials = pieza.sharedMaterials.Select(m => Camuflado(m, camuflaje)).ToArray();
                // Con las piezas en su sitio, para que el dibujo siga de una a otra y se mueva con ellas.
                bloque.SetMatrix(AlArma, modelo.worldToLocalMatrix * pieza.transform.localToWorldMatrix);
                pieza.SetPropertyBlock(bloque);
            }
        }

        static Material Camuflado(Material original, DatosCamuflaje camuflaje)
        {
            if (camuflados.TryGetValue((original, camuflaje), out var hecho))
                return hecho;
            hecho = new Material(camuflaje.Material);
            foreach (var textura in Texturas)
            {
                if (original.GetTexture(textura) is { } propia)
                    hecho.SetTexture(textura, propia);
            }
            return camuflados[(original, camuflaje)] = hecho;
        }

        Vector3 Asa(Transform modelo)
        {
            var piezas = cargador.GetComponentsInChildren<MeshFilter>();
            var (bajo, alto) = (Vector3.one * float.MaxValue, Vector3.one * float.MinValue);
            foreach (var pieza in piezas)
            {
                var caja = pieza.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var esquina = caja.center + Vector3.Scale(caja.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var punto = modelo.InverseTransformPoint(pieza.transform.TransformPoint(esquina));
                    (bajo, alto) = (Vector3.Min(bajo, punto), Vector3.Max(alto, punto));
                }
            }
            return new Vector3((bajo.x + alto.x) / 2f, Mathf.Lerp(bajo.y, alto.y, 0.35f), (bajo.z + alto.z) / 2f);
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
                cargador.localPosition = SalidaDelCargador(recarga);
            }

            if (corredera != null)
            {
                corredera.localPosition = Vector3.back * (RecorridoCorredera * Atras(disparo, recarga));
            }
        }

        static Vector3 SalidaDelCargador(float? recarga)
        {
            var fuera = recarga == null ? 0f : Tramo(recarga.Value, 0.14f, 0.34f) - Tramo(recarga.Value, 0.42f, 0.6f);
            return Vector3.down * (RecorridoCargador * fuera * fuera);
        }

        // Al terminar de recargar, y en la escopeta tras cada disparo, se tira hacia atrás y vuelve.
        static float Atras(float disparo, float? recarga) => recarga == null
            ? Tramo(disparo, 0.3f, 0.42f) - Tramo(disparo, 0.46f, 0.6f)
            : Tramo(recarga.Value, 0.76f, 0.83f) - Tramo(recarga.Value, 0.86f, 0.94f);

        /// <summary>
        /// Dónde va la muñeca izquierda, medido desde el arma. Al recargar saca el cargador, trae otro y monta el arma, o mete los
        /// cartuchos uno a uno y tira de la corredera.
        /// </summary>
        /// <param name="apoyo">Su sitio mientras no se recarga.</param>
        public Pose ManoIzquierda(Pose apoyo, float disparo, float? recarga)
        {
            if (corredera != null)
                apoyo.position += Vector3.back * (RecorridoCorredera * Atras(disparo, recarga));
            if (recarga is not { } r)
                return apoyo;

            if (corredera != null)
            {
                var suelta = Tramo(r, 0.01f, 0.12f) - Tramo(r, 0.62f, 0.74f);
                // Va y viene del bolsillo a la recámara, una vez por cartucho.
                var viaje = Mathf.InverseLerp(0.06f, 0.66f, r) * Cartuchos;
                var mete = 0.5f - 0.5f * Mathf.Cos(viaje * 2f * Mathf.PI);
                apoyo.position = Vector3.Lerp(apoyo.position, Vector3.Lerp(Bolsillo, Recamara, mete) + HastaLaMuneca, suelta);
                return apoyo;
            }

            var alCargador = Tramo(r, 0.01f, 0.13f);
            var alCerrojo = Tramo(r, 0.61f, 0.73f);
            var vuelve = Tramo(r, 0.88f, 1f);
            var salida = SalidaDelCargador(recarga);
            var enCargador = asa + salida + HastaLaMuneca;
            var enCerrojo = Cerrojo + Vector3.back * (RecorridoCerrojo * Atras(disparo, recarga));
            var lugar = Vector3.Lerp(Vector3.Lerp(apoyo.position, enCargador, alCargador), enCerrojo, alCerrojo);
            apoyo.position = Vector3.Lerp(lugar, apoyo.position, vuelve);
            var giro = GiroEnCerrojo * (alCerrojo - vuelve);
            apoyo.rotation = Quaternion.Euler(0f, 0f, giro.z) * apoyo.rotation * Quaternion.Euler(0f, giro.y, 0f);
            return apoyo;
        }

        // De 0 a 1 entre los dos momentos, con arranque y frenada suaves.
        public static float Tramo(float momento, float inicio, float fin) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, fin, momento));
    }
}
