using UnityEngine;

namespace LightWars.Voz
{
    /// <summary>La voz de uno de los demás.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Altavoz : MonoBehaviour
    {
        readonly ColaDeVoz cola = new();
        AudioSource fuente;
        float finHabla;
        // El hilo del sonido no puede leer ni las preferencias ni los ajustes.
        volatile float volumen;
        volatile int hercios;

        /// <summary>Ha hablado hace un momento.</summary>
        public bool Habla => Time.unscaledTime < finHabla;
        public ColaDeVoz Cola => cola;

        public static Altavoz Crear(Transform padre, string quien)
        {
            var altavoz = new GameObject("Voz de " + quien, typeof(AudioSource)).AddComponent<Altavoz>();
            altavoz.transform.SetParent(padre, false);
            return altavoz;
        }

        void Awake()
        {
            fuente = GetComponent<AudioSource>();
            (fuente.spatialBlend, fuente.loop, fuente.playOnAwake, fuente.priority) = (0f, true, false, 0);
            // Mientras alguien habla se baja el sonido del juego, pero no a él.
            fuente.bypassListenerEffects = true;
            Empezar(false);
            AudioSettings.OnAudioConfigurationChanged += Empezar;
        }

        void OnDestroy() => AudioSettings.OnAudioConfigurationChanged -= Empezar;

        // Al conectar unos audífonos cambia la frecuencia y se para todo lo que sonaba.
        void Empezar(bool otroAparato)
        {
            hercios = AudioSettings.outputSampleRate;
            fuente.Play();
        }

        void Update() => volumen = UI.Preferencias.Voces;

        public void Anadir(short[] voz)
        {
            finHabla = Time.unscaledTime + 0.35f;
            cola.Meter(voz);
        }

        // Lo llama Unity desde el hilo del sonido, con la frecuencia y los canales del teléfono.
        void OnAudioFilterRead(float[] datos, int canales) => cola.Sacar(datos, canales, hercios, volumen);
    }

    /// <summary>Va donde esté el oído de la partida: mientras alguien habla baja los disparos y la música, para que se le entienda.</summary>
    public sealed class SonidoDelJuego : MonoBehaviour
    {
        // Lo que queda del juego mientras alguien habla.
        const float ConVoces = 0.38f;
        const float SegundosEnBajar = 0.12f, SegundosEnVolver = 0.6f;

        static volatile float destino = 1f;
        static AudioListener oido;
        static float proximaBusqueda;
        float ahora = 1f;
        volatile int hercios;

        /// <summary>En cada fotograma. El oído cambia de sitio al entrar y salir de un mapa.</summary>
        public static void Atender(bool alguienHabla)
        {
            destino = alguienHabla ? ConVoces : 1f;
            if (oido != null && oido.isActiveAndEnabled || Time.unscaledTime < proximaBusqueda)
                return;
            proximaBusqueda = Time.unscaledTime + 0.5f;
            oido = FindAnyObjectByType<AudioListener>();
            if (oido != null && oido.GetComponent<SonidoDelJuego>() == null)
                oido.gameObject.AddComponent<SonidoDelJuego>();
        }

        void Awake() => hercios = AudioSettings.outputSampleRate;

        void OnAudioFilterRead(float[] datos, int canales)
        {
            if (hercios == 0 || ahora == 1f && destino == 1f)
                return;
            var paso = (1f - ConVoces) / hercios;
            for (var i = 0; i < datos.Length; i += canales)
            {
                ahora = ahora > destino ? System.Math.Max(destino, ahora - paso / SegundosEnBajar) : System.Math.Min(destino, ahora + paso / SegundosEnVolver);
                for (var c = 0; c < canales; c++)
                    datos[i + c] *= ahora;
            }
        }
    }
}
