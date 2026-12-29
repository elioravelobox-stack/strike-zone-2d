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
        // Con el ojo en la mira, a qué distancia queda el cristal.
        const float VisorAlOjo = 0.27f;
        // Corriendo sin disparar, el arma se cruza un poco delante del pecho.
        static readonly Vector3 AlCorrer = new(-0.03f, -0.025f, -0.02f);
        static readonly Vector3 GiroAlCorrer = new(7f, -16f, 7f);
        const float RapidezDeCarrera = 3.4f;
        const float SegundosEnGuardia = 0.7f;

        readonly AudioSource[] altavoces = new AudioSource[Altavoces];
        ModeloArma modelo;
        Brazos brazos;
        AudioClip sonidoDisparo;
        AudioClip sonidoRecarga;
        int siguienteAltavoz;
        float ultimoDisparo = float.MinValue;
        float finRecarga;
        float retroceso;
        float enfoque;
        // Lo que se queda atrás el arma al mover la vista, en grados.
        Vector2 inercia;
        float carrera;
        float zancada;
        float andar;
        float subida;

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

        /// <summary>
        /// El arma acompaña al cuerpo: se retrasa al girar, se mece al andar y se acerca al ojo para apuntar.
        /// </summary>
        /// <param name="giro">Grados que se movió la vista en este fotograma.</param>
        /// <param name="rapidez">En metros por segundo.</param>
        /// <param name="enfoque">De 0 a 1, lo cerca que está el ojo de la mira.</param>
        public void Acompanar(Vector2 giro, float rapidez, bool enElAire, float enfoque)
        {
            var t = Mathf.Min(Time.deltaTime, 0.05f);
            this.enfoque = Recargando ? Mathf.MoveTowards(this.enfoque, 0f, t * 8f) : Mathf.MoveTowards(this.enfoque, enfoque, t * 8f);
            var atraso = t > 0f ? Vector2.ClampMagnitude(giro / t * 0.022f, 5f) : Vector2.zero;
            inercia = Vector2.Lerp(inercia, atraso, 1f - Mathf.Exp(-11f * t));
            andar = Mathf.MoveTowards(andar, enElAire ? 0f : Mathf.Clamp01(rapidez / 4.4f), t * 5f);
            zancada += t * 10.5f * andar;
            subida = Mathf.Lerp(subida, enElAire ? 1f : 0f, 1f - Mathf.Exp(-9f * t));
            var corre = rapidez > RapidezDeCarrera && !enElAire && !Recargando && enfoque <= 0f && Time.time > ultimoDisparo + SegundosEnGuardia;
            // Para disparar vuelve mucho más deprisa de lo que se baja.
            carrera = Mathf.MoveTowards(carrera, corre ? 1f : 0f, t * (corre ? 3.2f : 9f));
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
            var cerca = Mathf.SmoothStep(0f, 1f, enfoque);
            var suelta = 1f - 0.88f * cerca;
            var cruza = Mathf.SmoothStep(0f, 1f, carrera);
            // Ocho tumbado al andar, y una respiración muy leve al estar quieto.
            var respira = Mathf.Sin(Time.time * 1.7f) * 0.0022f * (1f - andar);
            var mece = new Vector3(Mathf.Sin(zancada * 0.5f) * 0.012f, -Mathf.Abs(Mathf.Cos(zancada * 0.5f)) * 0.011f, 0f) * (andar * (1f + 0.7f * cruza))
                + new Vector3(-inercia.x * 0.0035f, -inercia.y * 0.003f + respira + 0.02f * subida, 0f);
            transform.localPosition = Vector3.Lerp(Reposo + AlCorrer * cruza, Vector3.forward * VisorAlOjo - modelo.Visor, cerca)
                + mece * suelta
                + new Vector3(-0.02f, 0.03f, -0.02f) * ladeo + Vector3.back * ((0.03f * retroceso + 0.02f * tiron) * (1f - 0.35f * cerca));
            var inclina = new Vector3(inercia.y * 0.8f - 5f * subida, -inercia.x, -inercia.x * 0.9f + Mathf.Sin(zancada * 0.5f) * 1.6f * andar) + GiroAlCorrer * cruza;
            transform.localRotation = Quaternion.Euler(inclina * suelta) * Quaternion.Euler(
                -4f * retroceso * (1f - 0.75f * cerca) - 14f * ladeo + 4f * tiron, GiroDeReposo * (1f - cerca) - 8f * ladeo, 24f * ladeo);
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
