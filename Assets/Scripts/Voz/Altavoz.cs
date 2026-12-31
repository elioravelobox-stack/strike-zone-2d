using UnityEngine;

namespace LightWars.Voz
{
    /// <summary>La voz de uno de los demás. Suena por la <see cref="SalidaDeVoces"/>, a la vez que las de todos.</summary>
    public sealed class Altavoz
    {
        float finHabla;

        public string Nombre { get; }
        /// <summary>Ha hablado hace un momento.</summary>
        public bool Habla => Time.unscaledTime < finHabla;
        public ColaDeVoz Cola { get; } = new();

        public Altavoz(string nombre) => Nombre = nombre;

        public void Anadir(short[] voz)
        {
            finHabla = Time.unscaledTime + 0.35f;
            Cola.Meter(voz);
        }
    }

    /// <summary>
    /// Junta las voces de todos los que hablan. No hay turnos: suenan todas a la vez, cada una con su volumen, y si entre varias pasan de lo
    /// que da el teléfono se bajan juntas en vez de romperse.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SalidaDeVoces : MonoBehaviour
    {
        AudioSource fuente;
        readonly Mezclador mezclador = new();
        // Se cambia entera: el hilo del sonido puede estar leyendo la anterior.
        volatile ColaDeVoz[] colas = System.Array.Empty<ColaDeVoz>();
        // El hilo del sonido no puede leer ni las preferencias ni los ajustes.
        volatile float volumen;
        volatile int hercios;

        public static SalidaDeVoces Crear(Transform padre)
        {
            var salida = new GameObject("Voces", typeof(AudioSource)).AddComponent<SalidaDeVoces>();
            salida.transform.SetParent(padre, false);
            return salida;
        }

        /// <summary>Lo fuerte que están sonando, contando el volumen que se haya puesto: 0 si nadie habla.</summary>
        public float Nivel => mezclador.Nivel;

        public void Poner(ColaDeVoz[] todas) => colas = todas;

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

        // Lo llama Unity desde el hilo del sonido, con la frecuencia y los canales del teléfono.
        void OnAudioFilterRead(float[] datos, int canales) => mezclador.Juntar(colas, datos, canales, hercios, volumen);
    }

    /// <summary>Suma las voces y cuida que juntas no pasen del tope.</summary>
    public sealed class Mezclador
    {
        const float Tope = 0.9f;
        // Baja casi al momento y vuelve despacio: si no, el volumen temblaría con cada sílaba.
        const float SegundosEnBajar = 0.002f, SegundosEnVolver = 0.35f;
        // Lo que sale del altavoz tarda en volver a entrar por el micrófono: se recuerda un momento.
        const float SegundosDeEco = 0.35f;
        float ganancia = 1f;

        /// <summary>Lo fuerte que ha sonado hace un momento, de 0 a 1.</summary>
        public volatile float Nivel;

        /// <summary>Suma a lo que ya hubiera. Se llama desde el hilo del sonido.</summary>
        public void Juntar(ColaDeVoz[] colas, float[] datos, int canales, int hercios, float volumen)
        {
            if (hercios == 0)
                return;
            foreach (var cola in colas)
                cola.Sacar(datos, canales, hercios, volumen);
            var (baja, sube) = (1f / (SegundosEnBajar * hercios), 1f / (SegundosEnVolver * hercios));
            var suma = 0f;
            for (var i = 0; i < datos.Length; i += canales)
            {
                var alto = System.Math.Abs(datos[i]);
                var cabe = alto > Tope ? Tope / alto : 1f;
                ganancia += (cabe - ganancia) * (cabe < ganancia ? baja : sube);
                for (var c = 0; c < canales; c++)
                    datos[i + c] = System.Math.Clamp(datos[i + c] * ganancia, -0.98f, 0.98f);
                suma += datos[i] * datos[i];
            }
            var cuantas = datos.Length / canales;
            Nivel = System.Math.Max((float)System.Math.Sqrt(suma / cuantas), Nivel * (float)System.Math.Exp(-cuantas / (SegundosDeEco * hercios)));
        }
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
