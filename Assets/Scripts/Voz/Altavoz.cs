using UnityEngine;

namespace LightWars.Voz
{
    /// <summary>
    /// La voz de uno de los demás. Guarda un poco antes de empezar a sonar, para que los retrasos de la red no la corten, y si se le
    /// acumula demasiada se salta un trozo para no ir quedándose atrás.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class Altavoz : MonoBehaviour
    {
        const int Reserva = PaqueteDeVoz.Hercios * 18 / 100;
        const int Demasiado = PaqueteDeVoz.Hercios * 6 / 10;
        // Los micrófonos de los teléfonos graban bajo.
        const float Ganancia = 1.8f;

        readonly float[] cola = new float[PaqueteDeVoz.Hercios * 2];
        readonly object candado = new();
        long escritas;
        double leidas;
        bool suena;
        double paso;
        // El hilo del sonido no puede leer las preferencias.
        volatile float volumen;

        /// <summary>Ha hablado hace un momento.</summary>
        public bool Habla => Time.unscaledTime < finHabla;
        float finHabla;

        public static Altavoz Crear(Transform padre, string quien)
        {
            var altavoz = new GameObject("Voz de " + quien, typeof(AudioSource)).AddComponent<Altavoz>();
            altavoz.transform.SetParent(padre, false);
            return altavoz;
        }

        void Awake()
        {
            paso = PaqueteDeVoz.Hercios / (double)AudioSettings.outputSampleRate;
            var fuente = GetComponent<AudioSource>();
            (fuente.spatialBlend, fuente.loop, fuente.playOnAwake, fuente.priority) = (0f, true, false, 0);
            fuente.Play();
        }

        void Update() => volumen = UI.Preferencias.Voces;

        public void Anadir(short[] voz)
        {
            finHabla = Time.unscaledTime + 0.35f;
            lock (candado)
            {
                if (escritas - leidas > Demasiado)
                    leidas = escritas - Reserva;
                for (var i = 0; i < voz.Length; i++)
                    cola[(escritas + i) % cola.Length] = voz[i] / 32768f;
                escritas += voz.Length;
            }
        }

        // Lo llama Unity desde el hilo del sonido, con la frecuencia y los canales del teléfono.
        void OnAudioFilterRead(float[] datos, int canales)
        {
            lock (candado)
            {
                if (!suena && escritas - leidas >= Reserva)
                    suena = true;
                if (!suena)
                    return;
                for (var i = 0; i < datos.Length; i += canales)
                {
                    var aqui = (long)leidas;
                    if (aqui + 1 >= escritas)
                    {
                        // Se acabó lo que había: a esperar a juntar otro poco.
                        suena = false;
                        return;
                    }
                    var parte = (float)(leidas - aqui);
                    var muestra = Mathf.Lerp(cola[aqui % cola.Length], cola[(aqui + 1) % cola.Length], parte) * Ganancia * volumen;
                    // Los gritos se redondean en vez de chirriar.
                    muestra /= 1f + Mathf.Max(0f, Mathf.Abs(muestra) - 0.7f);
                    for (var c = 0; c < canales; c++)
                        datos[i + c] += muestra;
                    leidas += paso;
                }
            }
        }
    }
}
