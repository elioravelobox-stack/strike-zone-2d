using LightWars.Mapas;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Arma en primera persona, en las manos de su personaje: munición, cadencia, recarga, retroceso, fogonazo y sonido.</summary>
    public sealed class Arma : MonoBehaviour
    {
        // Suficientes para que un disparo no corte el eco del anterior.
        const int Altavoces = 6;

        // Abajo a la derecha, algo girada para que se vea de perfil.
        static readonly Vector3 Reposo = new(0.18f, -0.135f, 0.5f);
        const float GiroDeReposo = -7f;

        readonly AudioSource[] altavoces = new AudioSource[Altavoces];
        ModeloArma modelo;
        Brazos brazos;
        AudioClip sonidoDisparo;
        AudioClip sonidoRecarga;
        int siguienteAltavoz;
        float ultimoDisparo = float.MinValue;
        float finRecarga;
        float retroceso;

        public DatosArma Datos { get; private set; }
        public int Balas { get; private set; }
        public bool Recargando { get; private set; }

        /// <summary>La punta del cañón.</summary>
        public Vector3 Boca => modelo.Boca;

        /// <summary>Escondida sigue sonando y gastando balas: en tercera persona se ve la del personaje.</summary>
        public bool Visible
        {
            set
            {
                foreach (Transform pieza in transform)
                    pieza.gameObject.SetActive(value);
                brazos.Visible = value;
            }
        }

        /// <param name="camuflaje">Null para llevar el arma con su aspecto original.</param>
        /// <param name="color">El de las mangas. Null para llevar el uniforme del personaje.</param>
        public static Arma Crear(Transform camara, DatosArma datos, DatosCamuflaje camuflaje, DatosPersonaje personaje, Color? color)
        {
            var arma = new GameObject("Arma").AddComponent<Arma>();
            arma.transform.SetParent(camara, false);
            arma.Construir(datos, camuflaje);
            arma.brazos = new Brazos(camara, personaje.Clave, datos, color);
            arma.Colocar();
            return arma;
        }

        /// <summary>Devuelve true si salió una bala.</summary>
        public bool IntentarDisparar()
        {
            if (Recargando || Time.time < ultimoDisparo + Datos.SegundosEntreDisparos)
                return false;

            ultimoDisparo = Time.time;
            Balas--;
            retroceso = Datos.Retroceso;
            modelo.GirarFogonazo();
            Sonar(sonidoDisparo, Random.Range(0.96f, 1.04f));
            if (Balas == 0)
                Recargar();
            return true;
        }

        public void Recargar()
        {
            if (Recargando || Balas == Datos.Cargador)
                return;
            Recargando = true;
            finRecarga = Time.time + Datos.SegundosDeRecarga;
            Sonar(sonidoRecarga, 1f);
        }

        /// <summary>Cargador lleno al momento, para volver a empezar.</summary>
        public void Rellenar()
        {
            Recargando = false;
            Balas = Datos.Cargador;
            foreach (var altavoz in altavoces)
                altavoz.Stop();
        }

        void Update()
        {
            if (Recargando && Time.time >= finRecarga)
            {
                Recargando = false;
                Balas = Datos.Cargador;
            }

            retroceso = Mathf.MoveTowards(retroceso, 0f, Time.deltaTime * 8f);
            Colocar();
        }

        void Colocar()
        {
            float? recarga = Recargando ? 1f - (finRecarga - Time.time) / Datos.SegundosDeRecarga : null;
            var disparo = Time.time - ultimoDisparo;
            modelo.Mover(disparo, recarga);

            // Al recargar, el arma se ladea para enseñar el cargador y da un tirón al montarla.
            var ladeo = recarga == null ? 0f
                : ModeloArma.Tramo(recarga.Value, 0f, 0.14f) - ModeloArma.Tramo(recarga.Value, 0.86f, 1f);
            var tiron = recarga == null ? 0f
                : ModeloArma.Tramo(recarga.Value, 0.74f, 0.8f) - ModeloArma.Tramo(recarga.Value, 0.8f, 0.9f);
            transform.localPosition = Reposo
                + new Vector3(-0.02f, 0.03f, -0.02f) * ladeo + Vector3.back * (0.03f * retroceso + 0.02f * tiron);
            transform.localRotation = Quaternion.Euler(
                -4f * retroceso - 14f * ladeo + 4f * tiron, GiroDeReposo - 8f * ladeo, 24f * ladeo);
            brazos.Agarrar(transform, modelo, disparo, recarga);
        }

        /// <summary>Para que las mangas se oscurezcan al pasar bajo un techo. De 0 a 1.</summary>
        public void PonerSombra(float sombra) => brazos.PonerSombra(sombra);

        void OnDestroy() => brazos?.Quitar();

        void Construir(DatosArma datos, DatosCamuflaje camuflaje)
        {
            Datos = datos;
            Balas = datos.Cargador;
            modelo = new ModeloArma(transform, datos.Clave, camuflaje);

            for (var i = 0; i < Altavoces; i++)
            {
                altavoces[i] = gameObject.AddComponent<AudioSource>();
                altavoces[i].spatialBlend = 0f;
                altavoces[i].playOnAwake = false;
                altavoces[i].volume = UI.Preferencias.Efectos;
            }
            sonidoDisparo = Resources.Load<AudioClip>("Sonidos/disparo_" + datos.Clave);
            sonidoRecarga = Resources.Load<AudioClip>("Sonidos/recarga_" + datos.Clave);
        }

        void Sonar(AudioClip sonido, float tono)
        {
            var altavoz = altavoces[siguienteAltavoz];
            siguienteAltavoz = (siguienteAltavoz + 1) % Altavoces;
            altavoz.clip = sonido;
            altavoz.pitch = tono;
            altavoz.Play();
        }
    }
}
