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
        const float RecorridoCerrojo = 0.06f;
        const float RecorridoCarro = 0.042f;
        const int Cartuchos = 3;
        // Para no atravesar el arma, la mano se aparta por el camino.
        static readonly Vector3 PorDebajo = new(-0.05f, -0.05f, 0f);
        static readonly Vector3 PorElLado = new(-0.13f, 0.02f, 0f);
        // De la recámara de la escopeta a donde se guardan los cartuchos: por debajo de la pantalla.
        static readonly Vector3 AlBolsillo = new(-0.1f, -0.3f, -0.12f);

        static readonly string[] Texturas = { "_BaseMap", "_MetallicGlossMap", "_BumpMap" };
        static readonly int AlArma = Shader.PropertyToID("_AlArma");
        static readonly int Pulso = Shader.PropertyToID("_Pulso");
        static readonly Dictionary<(Material, DatosCamuflaje), Material> camuflados = new();

        readonly Transform cargador;
        readonly Transform corredera;
        readonly Transform fogonazo;
        readonly Transform visor;
        // La parte de arriba de la pistola, y dónde está con el arma cerrada.
        readonly Transform carro;
        readonly Vector3 cerrado;
        readonly AgarreArma agarre;
        // Las piezas que añade el camuflaje. Null si no añade ninguna.
        readonly GameObject relieve;
        // Lo que se enciende con los disparos, cuánto sube con cada uno y cuánto queda. Null si va sin camuflaje.
        readonly MeshRenderer[] vivas;
        readonly MaterialPropertyBlock bloque;
        readonly float calienta;
        float energia;
        float ultimo = float.MaxValue;

        /// <param name="camuflaje">Null para dejarla con su aspecto original.</param>
        public ModeloArma(Transform padre, string clave, DatosCamuflaje camuflaje)
        {
            var modelo = Object.Instantiate(Resources.Load<GameObject>("Armas/" + clave), padre, false).transform;
            cargador = modelo.Find("Cargador");
            corredera = modelo.Find("Corredera");
            fogonazo = modelo.Find("Fogonazo");
            visor = modelo.Find("Visor");
            carro = modelo.Find("Carro");
            if (carro != null)
                cerrado = carro.localPosition;
            agarre = modelo.GetComponent<AgarreArma>();
            if (camuflaje == null)
                return;
            Camuflar(modelo, camuflaje);
            // Las piezas en relieve van aparte: tienen su propio material.
            if (Resources.Load<GameObject>($"Camuflajes/Relieve/{camuflaje.Clave}_{clave}") is { } piezas)
            {
                relieve = Object.Instantiate(piezas, modelo, false);
                relieve.GetComponent<PiezasCamuflaje>().Montar();
                Vestir(relieve.transform, modelo.gameObject.layer);
            }
            Aura.Poner(modelo, CatalogoEfectos.DeCamuflaje(camuflaje.Clave), new Vector2(-0.02f, fogonazo.localPosition.z), false);
            vivas = modelo.GetComponentsInChildren<MeshRenderer>(true).Where(p => !p.transform.IsChildOf(visor) && !p.transform.IsChildOf(fogonazo)).ToArray();
            bloque = new MaterialPropertyBlock();
            // Tres o cuatro tiros de un fusil, o uno solo de francotirador.
            calienta = Mathf.Clamp(CatalogoArmas.Buscar(clave).SegundosEntreDisparos * 2.4f, 0.14f, 1f);
        }

        /// <summary>Si se dibujan las piezas del camuflaje. De lejos no se distinguen.</summary>
        public bool ConRelieve
        {
            set
            {
                if (relieve != null && relieve.activeSelf != value)
                    relieve.SetActive(value);
            }
        }

        /// <summary>Si echa sombra y si, además, se ve. El fogonazo y las luces del camuflaje, nunca.</summary>
        public void Proyectar(UnityEngine.Rendering.ShadowCastingMode modo)
        {
            foreach (var pieza in fogonazo.parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (pieza.transform.IsChildOf(fogonazo))
                    pieza.enabled = modo != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                else if (relieve != null && pieza.transform.IsChildOf(relieve.transform) || pieza.TryGetComponent<Aura>(out _))
                    pieza.enabled = modo != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                else
                    pieza.shadowCastingMode = modo;
            }
        }

        /// <summary>El centro del cristal por el que se apunta, medido desde el arma.</summary>
        public Vector3 Visor => visor.localPosition;

        /// <summary>Metros de la empuñadura al final de la culata.</summary>
        public float Culata => agarre.culata;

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

        static void Vestir(Transform relieve, int capa)
        {
            foreach (var pieza in relieve.GetComponentsInChildren<Transform>())
                pieza.gameObject.layer = capa;
        }

        static Material Camuflado(Material original, DatosCamuflaje camuflaje)
        {
            if (camuflados.TryGetValue((original, camuflaje), out var hecho) && hecho != null)
                return hecho;
            hecho = new Material(camuflaje.Material);
            foreach (var textura in Texturas)
            {
                if (original.GetTexture(textura) is { } propia)
                    hecho.SetTexture(textura, propia);
            }
            return camuflados[(original, camuflaje)] = hecho;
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
            if (vivas != null)
                Latir(disparo);

            if (cargador != null)
            {
                // Sale, desaparece por debajo de la pantalla y entra el nuevo.
                cargador.localPosition = SalidaDelCargador(recarga);
            }

            if (corredera != null)
            {
                corredera.localPosition = Vector3.back * (RecorridoCorredera * Atras(disparo, recarga));
            }

            if (carro != null)
            {
                var atras = recarga == null ? Tramo(disparo, 0f, 0.025f) - Tramo(disparo, 0.05f, 0.11f) : Atras(disparo, recarga);
                carro.localPosition = cerrado + Vector3.back * (RecorridoCarro * atras);
            }
        }

        // Cada disparo la aviva y luego se va apagando.
        void Latir(float disparo)
        {
            if (disparo < ultimo && disparo < 0.25f)
                energia = Mathf.Min(1f, energia + calienta);
            else if (energia > 0f)
                energia = Mathf.Max(0f, energia - Time.deltaTime * 0.7f);
            else
                return;
            ultimo = disparo;
            foreach (var pieza in vivas)
            {
                pieza.GetPropertyBlock(bloque);
                bloque.SetVector(Pulso, new Vector4(energia, disparo, 0f, 0f));
                pieza.SetPropertyBlock(bloque);
            }
        }

        Vector3 SalidaDelCargador(float? recarga)
        {
            var fuera = recarga == null ? 0f : Tramo(recarga.Value, 0.14f, 0.34f) - Tramo(recarga.Value, 0.42f, 0.6f);
            return agarre.sale * (RecorridoCargador * fuera * fuera);
        }

        // Al terminar de recargar, y en la escopeta tras cada disparo, se tira hacia atrás y vuelve.
        static float Atras(float disparo, float? recarga) => recarga == null
            ? Tramo(disparo, 0.3f, 0.42f) - Tramo(disparo, 0.46f, 0.6f)
            : Tramo(recarga.Value, 0.76f, 0.83f) - Tramo(recarga.Value, 0.86f, 0.94f);

        /// <summary>Dónde va la muñeca derecha, medido desde el arma.</summary>
        public Pose ManoDerecha(Dedos dedos)
        {
            dedos.Poner(agarre.derecha.dedos);
            return agarre.derecha.muneca;
        }

        /// <summary>
        /// Dónde va la muñeca izquierda, medido desde el arma. Al recargar saca el cargador, trae otro y monta el arma, o mete los
        /// cartuchos uno a uno y tira de la corredera. Los dedos se abren al soltar y se cierran al coger.
        /// </summary>
        public Pose ManoIzquierda(float disparo, float? recarga, Dedos dedos)
        {
            var atras = Atras(disparo, recarga);
            var apoyo = agarre.izquierda.muneca;
            if (corredera != null)
                apoyo.position += Vector3.back * (RecorridoCorredera * atras);
            if (recarga is not { } r)
            {
                dedos.Poner(agarre.izquierda.dedos);
                return apoyo;
            }

            var enCargador = agarre.enCargador.muneca;
            if (corredera != null)
            {
                // Va y viene del bolsillo a la recámara, una vez por cartucho.
                var viaje = Mathf.InverseLerp(0.06f, 0.66f, r) * Cartuchos;
                enCargador.position += AlBolsillo * (0.5f + 0.5f * Mathf.Cos(viaje * 2f * Mathf.PI));
                return Pasar(agarre.izquierda, apoyo, agarre.enCargador, enCargador, Tramo(r, 0.01f, 0.12f) - Tramo(r, 0.62f, 0.74f), PorDebajo, dedos);
            }

            enCargador.position += SalidaDelCargador(recarga);
            var enCerrojo = agarre.enCerrojo.muneca;
            enCerrojo.position += Vector3.back * (RecorridoCerrojo * atras);
            return r < 0.5f ? Pasar(agarre.izquierda, apoyo, agarre.enCargador, enCargador, Tramo(r, 0.01f, 0.13f), PorDebajo, dedos)
                : r < 0.87f ? Pasar(agarre.enCargador, enCargador, agarre.enCerrojo, enCerrojo, Tramo(r, 0.61f, 0.74f), PorElLado, dedos)
                : Pasar(agarre.enCerrojo, enCerrojo, agarre.izquierda, apoyo, Tramo(r, 0.87f, 1f), PorElLado, dedos);
        }

        static Pose Pasar(AgarreArma.Mano una, Pose desde, AgarreArma.Mano otra, Pose hasta, float t, Vector3 rodeo, Dedos dedos)
        {
            var medio = Mathf.Sin(t * Mathf.PI);
            dedos.Poner(una.dedos, otra.dedos, t, 0.7f * medio);
            return new Pose(Vector3.Lerp(desde.position, hasta.position, t) + rodeo * medio, Quaternion.Slerp(desde.rotation, hasta.rotation, t));
        }

        // De 0 a 1 entre los dos momentos, con arranque y frenada suaves.
        public static float Tramo(float momento, float inicio, float fin) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicio, fin, momento));
    }
}
