using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Arma en primera persona: munición, cadencia, recarga, retroceso, fogonazo y sonido.</summary>
    public sealed class Arma : MonoBehaviour
    {
        const float SegundosDeFogonazo = 0.05f;

        // Suficientes para que un disparo no corte el eco del anterior.
        const int Altavoces = 4;

        // En vertical la cámara ve poco a los lados: el arma va cerca del centro, algo girada para que se vea de perfil.
        static readonly Vector3 Reposo = new(0.085f, -0.13f, 0.44f);
        const float GiroDeReposo = -11f;

        readonly AudioSource[] altavoces = new AudioSource[Altavoces];
        ModeloArma modelo;
        Material fuego;
        GameObject fogonazo;
        AudioClip sonidoDisparo;
        AudioClip sonidoRecarga;
        int siguienteAltavoz;
        float ultimoDisparo = float.MinValue;
        float finRecarga;
        float retroceso;

        public DatosArma Datos { get; private set; }
        public int Balas { get; private set; }
        public bool Recargando { get; private set; }

        public static Arma Crear(Transform camara, Material materialBase, DatosArma datos)
        {
            var arma = new GameObject("Arma").AddComponent<Arma>();
            arma.transform.SetParent(camara, false);
            arma.transform.localPosition = Reposo;
            arma.transform.localRotation = Quaternion.Euler(0f, GiroDeReposo, 0f);
            arma.Construir(materialBase, datos);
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
            fogonazo.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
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

        void Update()
        {
            if (Recargando && Time.time >= finRecarga)
            {
                Recargando = false;
                Balas = Datos.Cargador;
            }

            retroceso = Mathf.MoveTowards(retroceso, 0f, Time.deltaTime * 8f);
            fogonazo.SetActive(Time.time < ultimoDisparo + SegundosDeFogonazo);

            // Al recargar, el arma baja y vuelve a subir.
            var bajada = Recargando ? Mathf.Sin(Mathf.PI * (finRecarga - Time.time) / Datos.SegundosDeRecarga) : 0f;
            transform.localPosition = Reposo + new Vector3(0f, -0.08f * bajada, -0.03f * retroceso);
            transform.localRotation = Quaternion.Euler(-4f * retroceso + 35f * bajada, GiroDeReposo, 0f);
        }

        void OnDestroy()
        {
            modelo.Soltar();
            Destroy(fuego);
        }

        void Construir(Material materialBase, DatosArma datos)
        {
            Datos = datos;
            Balas = datos.Cargador;
            modelo = new ModeloArma(transform, materialBase, datos.Clave);
            fuego = Bloques.Pintar(materialBase, new Color(1f, 0.85f, 0.35f));
            fogonazo = Bloques.Cubo(transform, "Fogonazo", modelo.Boca, new Vector3(0.04f, 0.04f, 0.03f), fuego);
            fogonazo.SetActive(false);

            for (var i = 0; i < Altavoces; i++)
            {
                altavoces[i] = gameObject.AddComponent<AudioSource>();
                altavoces[i].spatialBlend = 0f;
                altavoces[i].playOnAwake = false;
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
