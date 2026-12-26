using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Rifle en primera persona: munición, cadencia, recarga, retroceso, fogonazo y sonido.</summary>
    public sealed class Arma : MonoBehaviour
    {
        public const int Cargador = 30;
        const float SegundosEntreDisparos = 0.12f;
        const float SegundosDeRecarga = 1.5f;
        const float SegundosDeFogonazo = 0.05f;

        // En vertical la cámara ve poco a los lados: el arma va cerca del centro.
        static readonly Vector3 Reposo = new(0.055f, -0.13f, 0.38f);

        Material metal;
        Material detalle;
        Material fuego;
        GameObject fogonazo;
        AudioSource audioArma;
        AudioClip sonidoDisparo;
        AudioClip sonidoRecarga;
        float proximoDisparo;
        float finRecarga;
        float retroceso;

        public int Balas { get; private set; } = Cargador;
        public bool Recargando { get; private set; }

        public static Arma Crear(Transform camara, Material materialBase)
        {
            var arma = new GameObject("Arma").AddComponent<Arma>();
            arma.transform.SetParent(camara, false);
            arma.transform.localPosition = Reposo;
            arma.Construir(materialBase);
            return arma;
        }

        /// <summary>Devuelve true si salió una bala.</summary>
        public bool IntentarDisparar()
        {
            if (Recargando || Time.time < proximoDisparo)
                return false;

            proximoDisparo = Time.time + SegundosEntreDisparos;
            Balas--;
            retroceso = 1f;
            fogonazo.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            audioArma.PlayOneShot(sonidoDisparo);
            if (Balas == 0)
                Recargar();
            return true;
        }

        public void Recargar()
        {
            if (Recargando || Balas == Cargador)
                return;
            Recargando = true;
            finRecarga = Time.time + SegundosDeRecarga;
            audioArma.PlayOneShot(sonidoRecarga);
        }

        void Update()
        {
            if (Recargando && Time.time >= finRecarga)
            {
                Recargando = false;
                Balas = Cargador;
            }

            retroceso = Mathf.MoveTowards(retroceso, 0f, Time.deltaTime * 8f);
            fogonazo.SetActive(Time.time < proximoDisparo - SegundosEntreDisparos + SegundosDeFogonazo);

            // Al recargar, el arma baja y vuelve a subir.
            var bajada = Recargando ? Mathf.Sin(Mathf.PI * (finRecarga - Time.time) / SegundosDeRecarga) : 0f;
            transform.localPosition = Reposo + new Vector3(0f, -0.08f * bajada, -0.04f * retroceso);
            transform.localRotation = Quaternion.Euler(-4f * retroceso + 35f * bajada, 0f, 0f);
        }

        void OnDestroy()
        {
            Destroy(metal);
            Destroy(detalle);
            Destroy(fuego);
            Destroy(sonidoDisparo);
            Destroy(sonidoRecarga);
        }

        void Construir(Material materialBase)
        {
            metal = Bloques.Pintar(materialBase, new Color(0.13f, 0.14f, 0.17f));
            detalle = Bloques.Pintar(materialBase, new Color(0.05f, 0.6f, 0.95f));
            fuego = Bloques.Pintar(materialBase, new Color(1f, 0.85f, 0.35f));

            Bloques.Cubo(transform, "Cuerpo", new Vector3(0f, 0f, 0f), new Vector3(0.032f, 0.045f, 0.2f), metal);
            Bloques.Cubo(transform, "Canon", new Vector3(0f, 0.006f, 0.16f), new Vector3(0.014f, 0.014f, 0.13f), metal);
            Bloques.Cubo(transform, "Cargador", new Vector3(0f, -0.05f, 0.03f), new Vector3(0.02f, 0.07f, 0.035f), metal);
            Bloques.Cubo(transform, "Culata", new Vector3(0f, -0.045f, -0.07f), new Vector3(0.024f, 0.06f, 0.03f), metal);
            Bloques.Cubo(transform, "Mira", new Vector3(0f, 0.034f, 0f), new Vector3(0.016f, 0.02f, 0.07f), metal);
            Bloques.Cubo(transform, "Luz", new Vector3(-0.0165f, 0.004f, 0.02f), new Vector3(0.002f, 0.007f, 0.13f), detalle);
            fogonazo = Bloques.Cubo(transform, "Fogonazo", new Vector3(0f, 0.006f, 0.245f), new Vector3(0.04f, 0.04f, 0.03f), fuego);
            fogonazo.SetActive(false);

            audioArma = gameObject.AddComponent<AudioSource>();
            audioArma.spatialBlend = 0f;
            sonidoDisparo = CrearSonido("Disparo", 0.16f, 28f, 0.7f);
            sonidoRecarga = CrearSonido("Recarga", 0.07f, 60f, 0.35f);
        }

        // Ruido que se apaga rápido: suena a disparo sin necesitar un archivo de audio.
        static AudioClip CrearSonido(string nombre, float segundos, float caida, float volumen)
        {
            const int frecuencia = 22050;
            var muestras = new float[(int)(frecuencia * segundos)];
            var anterior = 0f;
            for (var i = 0; i < muestras.Length; i++)
            {
                anterior = Mathf.Lerp(anterior, Random.Range(-1f, 1f), 0.5f);
                muestras[i] = anterior * volumen * Mathf.Exp(-caida * i / frecuencia);
            }

            var clip = AudioClip.Create(nombre, muestras.Length, 1, frecuencia, false);
            clip.SetData(muestras, 0);
            return clip;
        }
    }
}
