using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Personaje en 3D: camina según su velocidad y apunta con las dos manos en el arma hacia donde mira. Lo crea el menú
    /// LightWars > Preparar muñecos.
    /// </summary>
    public sealed class Muneco : MonoBehaviour
    {
        // De pie y apuntando, medido desde el suelo entre los pies.
        static readonly Vector3 Hombros = new(0f, 1.42f, 0.02f);
        static readonly Vector3 Empunadura = new(0.13f, -0.1f, 0.3f);
        const float VelocidadDeCarrera = 4.4f;

        static readonly int X = Animator.StringToHash("x");
        static readonly int Z = Animator.StringToHash("z");
        static readonly int Jugador = Shader.PropertyToID("_Jugador");
        static readonly int Sombra = Shader.PropertyToID("_Sombra");
        static readonly int Aparece = Shader.PropertyToID("_Aparece");

        [SerializeField] SkinnedMeshRenderer piel;
        [SerializeField] Transform torso;
        [SerializeField] Transform cabeza;
        [SerializeField] Transform[] brazoDerecho;
        [SerializeField] Transform[] brazoIzquierdo;
        // Dónde va cada mano respecto al arma, con las manos separadas y juntas.
        [SerializeField] Pose derechaLarga;
        [SerializeField] Pose izquierdaLarga;
        [SerializeField] Pose derechaCorta;
        [SerializeField] Pose izquierdaCorta;
        // Postura de la cabeza y altura del torso con el cuerpo quieto, para medir lo que añade la animación.
        [SerializeField] Quaternion reposoCabeza = Quaternion.identity;
        [SerializeField] Vector3 reposoTorso;

        static readonly RaycastHit[] pisado = new RaycastHit[1];

        string personaje;
        Color color;
        bool propio;
        Transform mancha;
        Animator animador;
        Material material;
        Transform soporte;
        ModeloArma arma;
        DatosArma datos;
        AudioSource altavoz;
        AudioClip sonidoDisparo;
        AudioClip sonidoRecarga;
        Vector2 paso;
        Vector2 pasoVisto;
        float altura;
        float ultimoDisparo = float.MinValue;
        float inicioRecarga = float.MinValue;
        float sombra;
        float sombraVista;
        float proximaSombra;
        bool caido;
        static Material sombraRedonda;

        public void Configurar(SkinnedMeshRenderer piel, Transform torso, Transform cabeza, Transform[] derecho, Transform[] izquierdo,
            Pose derechaLarga, Pose izquierdaLarga, Pose derechaCorta, Pose izquierdaCorta) =>
            (this.piel, this.torso, this.cabeza, brazoDerecho, brazoIzquierdo, this.derechaLarga, this.izquierdaLarga, this.derechaCorta, this.izquierdaCorta) =
            (piel, torso, cabeza, derecho, izquierdo, derechaLarga, izquierdaLarga, derechaCorta, izquierdaCorta);

        /// <param name="propio">El de quien juega suena por el arma en primera persona, no por el muñeco.</param>
        public static Muneco Crear(string personaje, DatosArma arma, Color color, bool propio)
        {
            var muneco = Instantiate(Resources.Load<GameObject>("Munecos/" + personaje)).GetComponent<Muneco>();
            muneco.personaje = personaje;
            muneco.Preparar(arma, color, propio);
            return muneco;
        }

        /// <summary>Otro igual, en el mismo sitio.</summary>
        public static Muneco Crear(Muneco otro)
        {
            var copia = Crear(otro.personaje, otro.datos, otro.color, otro.propio);
            copia.transform.SetPositionAndRotation(otro.transform.position, otro.transform.rotation);
            return copia;
        }

        public bool Visible
        {
            set
            {
                piel.enabled = value;
                mancha.gameObject.SetActive(value);
                soporte.gameObject.SetActive(value);
            }
        }

        /// <summary>Punta del cañón, de donde sale el trazo de cada bala.</summary>
        public Vector3 Boca => arma.Boca;

        void Preparar(DatosArma datos, Color color, bool propio)
        {
            (this.datos, this.color, this.propio) = (datos, color, propio);
            animador = GetComponent<Animator>();
            material = piel.material;
            material.SetColor(Jugador, color);
            soporte = new GameObject("Arma").transform;
            soporte.SetParent(transform, false);
            arma = new ModeloArma(soporte, datos.Clave);
            mancha = new GameObject("Sombra", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            mancha.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            mancha.GetComponent<Renderer>().sharedMaterial = sombraRedonda != null ? sombraRedonda
                : sombraRedonda = new Material(Resources.Load<Shader>("Mapas/MapaSombra"));
            mancha.SetParent(transform, false);
            mancha.localScale = Vector3.one * 1.15f;
            if (propio)
                return;
            altavoz = gameObject.AddComponent<AudioSource>();
            altavoz.spatialBlend = 1f;
            altavoz.rolloffMode = AudioRolloffMode.Linear;
            (altavoz.minDistance, altavoz.maxDistance, altavoz.volume) = (4f, 55f, 0.8f);
            sonidoDisparo = Resources.Load<AudioClip>("Sonidos/disparo_" + datos.Clave);
            sonidoRecarga = Resources.Load<AudioClip>("Sonidos/recarga_" + datos.Clave);
        }

        /// <param name="velocidad">En metros por segundo y en el mundo.</param>
        /// <param name="altura">Hacia dónde apunta, en grados: positivo hacia arriba.</param>
        public void Mover(Vector3 velocidad, float altura)
        {
            var propia = transform.InverseTransformDirection(velocidad);
            paso = Vector2.ClampMagnitude(new Vector2(propia.x, propia.z) / VelocidadDeCarrera, 1f);
            this.altura = altura;
        }

        public void Disparar()
        {
            ultimoDisparo = Time.time;
            arma.GirarFogonazo();
            if (altavoz == null)
                return;
            altavoz.pitch = Random.Range(0.96f, 1.04f);
            altavoz.PlayOneShot(sonidoDisparo);
        }

        public void Recargar()
        {
            if (Recargando)
                return;
            inicioRecarga = Time.time;
            if (altavoz != null)
                altavoz.PlayOneShot(sonidoRecarga, 0.6f);
        }

        bool Recargando => Time.time < inicioRecarga + datos.SegundosDeRecarga;

        /// <summary>Se desploma donde está y desaparece a los pocos segundos.</summary>
        public void Caer()
        {
            caido = true;
            animador.CrossFade("caer", 0.08f);
            soporte.gameObject.SetActive(false);
            Destroy(gameObject, 2.6f);
        }

        /// <summary>De 0 a 1: parpadeo mientras nadie puede herirlo.</summary>
        public void Proteger(bool protegido) => material.SetFloat(Aparece, protegido ? 1f : 0f);

        void Update()
        {
            pasoVisto = Vector2.MoveTowards(pasoVisto, paso, Time.deltaTime * 7f);
            animador.SetFloat(X, pasoVisto.x);
            animador.SetFloat(Z, pasoVisto.y);

            // Unas pocas veces por segundo se mira si le da el sol.
            if (Time.time >= proximaSombra)
            {
                proximaSombra = Time.time + 0.2f;
                sombra = Physics.Raycast(transform.position + Vector3.up * 1.2f, Shader.GetGlobalVector("_MapaSol"), 40f, Capas.Mapa) ? 1f : 0f;
            }
            sombraVista = Mathf.MoveTowards(sombraVista, sombra, Time.deltaTime * 4f);
            material.SetFloat(Sombra, sombraVista);
        }

        // Pegada al suelo o a la rampa que haya debajo.
        void PosarSombra()
        {
            if (Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.6f, Vector3.down, pisado, 4f, Capas.Mapa) > 0)
                mancha.SetPositionAndRotation(pisado[0].point + pisado[0].normal * 0.015f, Quaternion.LookRotation(-pisado[0].normal));
        }

        // Después de que la animación coloca el cuerpo.
        void LateUpdate()
        {
            PosarSombra();
            if (caido)
                return;
            torso.rotation = Quaternion.AngleAxis(-altura * 0.45f, transform.right) * torso.rotation;
            cabeza.rotation = Quaternion.Slerp(cabeza.rotation, transform.rotation * Quaternion.Euler(-altura * 0.7f, 0f, 0f) * reposoCabeza, 0.8f);

            var disparo = Time.time - ultimoDisparo;
            float? recarga = Recargando ? (Time.time - inicioRecarga) / datos.SegundosDeRecarga : null;
            arma.Mover(disparo, recarga);

            var retroceso = Mathf.Clamp01(1f - disparo * 8f) * datos.Retroceso;
            var ladeo = recarga == null ? 0f : ModeloArma.Tramo(recarga.Value, 0f, 0.14f) - ModeloArma.Tramo(recarga.Value, 0.86f, 1f);
            // El arma sigue el vaivén del cuerpo al correr.
            var vaiven = Vector3.Scale(transform.InverseTransformPoint(torso.position) - reposoTorso, new Vector3(0.6f, 0.7f, 0.3f));
            var mira = Quaternion.Euler(-altura - 2.5f * retroceso + 16f * ladeo, 0f, 0f);
            soporte.SetLocalPositionAndRotation(Hombros + vaiven + mira * (Empunadura + Vector3.back * (0.035f * retroceso) + Vector3.down * (0.08f * ladeo)),
                mira * Quaternion.Euler(0f, 0f, -22f * ladeo));

            var larga = datos.Postura == "larga";
            Agarrar(brazoDerecho, larga ? derechaLarga : derechaCorta, Vector3.zero, new Vector3(0.75f, -0.7f, -0.2f));
            // Al recargar, la mano izquierda baja con el cargador y vuelve.
            var baja = recarga == null ? 0f : ModeloArma.Tramo(recarga.Value, 0.12f, 0.34f) - ModeloArma.Tramo(recarga.Value, 0.46f, 0.66f);
            Agarrar(brazoIzquierdo, larga ? izquierdaLarga : izquierdaCorta, new Vector3(0f, -0.3f, -0.14f) * baja, new Vector3(-0.6f, -0.8f, 0.1f));
        }

        public void Reposo(Quaternion cabeza, Vector3 torso) => (reposoCabeza, reposoTorso) = (cabeza, torso);

        void Agarrar(Transform[] brazo, Pose mano, Vector3 corrida, Vector3 codo)
        {
            var (hombro, antebrazo, muneca) = (brazo[0], brazo[1], brazo[2]);
            var destino = soporte.TransformPoint(mano.position + corrida);
            var (largoBrazo, largoAntebrazo) = (Vector3.Distance(hombro.position, antebrazo.position), Vector3.Distance(antebrazo.position, muneca.position));
            var hacia = destino - hombro.position;
            var distancia = Mathf.Clamp(hacia.magnitude, 0.05f, largoBrazo + largoAntebrazo - 0.002f);
            hacia.Normalize();
            var coseno = Mathf.Clamp((largoBrazo * largoBrazo + distancia * distancia - largoAntebrazo * largoAntebrazo) / (2f * largoBrazo * distancia), -1f, 1f);
            var puntoCodo = hombro.position + hacia * (largoBrazo * coseno)
                + Vector3.ProjectOnPlane(transform.TransformDirection(codo), hacia).normalized * (largoBrazo * Mathf.Sqrt(1f - coseno * coseno));
            Girar(hombro, antebrazo.position - hombro.position, puntoCodo - hombro.position);
            Girar(antebrazo, muneca.position - antebrazo.position, hombro.position + hacia * distancia - antebrazo.position);
            muneca.rotation = soporte.rotation * mano.rotation;
        }

        static void Girar(Transform hueso, Vector3 desde, Vector3 hasta) =>
            hueso.rotation = Quaternion.FromToRotation(desde, hasta) * hueso.rotation;

        void OnDestroy() => Destroy(material);
    }

    /// <summary>Capas de física: lo construido por un lado y los jugadores por otro.</summary>
    public static class Capas
    {
        public const int NumeroJugadores = 2; // "Ignore Raycast", que ya existe en todo proyecto.
        public const int Mapa = 1;
        public const int Jugadores = 1 << NumeroJugadores;
    }
}
