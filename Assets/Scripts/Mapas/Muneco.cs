using LightWars.Combate;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Mapas
{
    /// <summary>
    /// Personaje en 3D: camina o corre según su velocidad, salta, se agacha, se desliza, se arrastra por el suelo y apunta con las dos manos
    /// en el arma hacia donde mira.
    /// Lo crea el menú LightWars > Preparar muñecos.
    /// </summary>
    public sealed class Muneco : MonoBehaviour
    {
        // De pie y apuntando, medido desde el suelo entre los pies.
        static readonly Vector3 Hombros = new(0f, 1.42f, 0.02f);
        // Con las dos manos juntas, los brazos casi estirados y el arma delante de la cara. Las largas van con la culata en el hombro.
        static readonly Vector3 Empunadura = new(0.07f, -0.06f, 0.37f);
        static readonly Vector3 CulataEnElHombro = new(0.12f, -0.1f, 0.02f);
        // Con un arma larga el pecho se pone de lado: el hombro izquierdo se adelanta y la mano llega más lejos.
        const float PechoDeLado = 30f;
        // Lo que puede adelantarse un hombro para alcanzar.
        const float AdelantaHombro = 0.07f;
        const float VelocidadDeCarrera = 4.4f;
        // Agachado: cuánto bajan la cadera y los hombros, y cuánto se echa hacia delante.
        const float BajaCadera = 0.44f;
        const float BajanHombros = 0.5f;
        const float Inclinacion = 16f;
        // Con el ojo en la mira, el arma sube hasta la cara; corriendo sin disparar, baja cruzada delante del pecho.
        static readonly Vector3 EnLaCara = new(-0.045f, 0.05f, 0.02f);
        static readonly Vector3 AlDescansar = new(-0.02f, -0.15f, -0.03f);
        static readonly Vector3 GiroAlDescansar = new(24f, -42f, 10f);
        // Deslizándose: la cadera casi en el suelo, el pecho echado atrás y una pierna por delante.
        const float CaderaAlDeslizarse = 0.2f;
        const float EchadoAlDeslizarse = -30f;
        static readonly Vector3 HombrosAlDeslizarse = new(0f, 0.69f, -0.22f);
        // Tumbado boca abajo: las piernas hacia atrás y el pecho algo levantado sobre los codos.
        static readonly Vector3 CaderaTumbado = new(0f, 0.17f, -0.5f);
        static readonly Vector3 HombrosTumbado = new(0f, 0.33f, -0.02f);
        const float VueltaTumbado = 84f;
        const float LevantaElPecho = 24f;
        const float PiernasTumbado = 0.86f;
        // Metros que avanza con cada empujón de una pierna, y lo que la recoge.
        const float MetrosPorEmpujon = 0.75f;
        const float RecogeLaPierna = 0.26f;
        // Con una pared delante recoge el arma en vez de meterla dentro.
        static readonly Vector3 AlArrimarse = new(-0.03f, -0.12f, -0.2f);
        static readonly Vector3 GiroAlArrimarse = new(-74f, -14f, 0f);
        const float SegundosEnGuardia = 1.4f;
        const float SegundosDeCambio = 0.4f;
        // Al lanzar, la mano va de detrás de la cabeza a delante, medido desde los hombros.
        const float SegundosDeLanzar = 0.6f;
        static readonly Vector3 ManoAtras = new(0.34f, 0.2f, -0.2f);
        static readonly Vector3 ManoArriba = new(0.22f, 0.44f, 0.22f);
        static readonly Vector3 ManoAbajo = new(-0.02f, -0.16f, 0.52f);
        // Hasta dónde se separan las piernas de hacia donde apunta, en grados.
        const float GiroDeCadera = 55f;
        const float GiroQuieto = 38f;
        const float SegundosDeCaida = 0.3f;
        const float SegundosDeGolpe = 0.28f;
        // Lo que tiene que acercarse para volver a verse con todo su detalle.
        const float MargenDeLejos = 2f;
        // En el menú, cuánto vuelve la cara hacia quien mira.
        const float GiroDeCabezaEnElMenu = 16f;

        static readonly int X = Animator.StringToHash("x");
        static readonly int Z = Animator.StringToHash("z");
        static readonly int Ritmo = Animator.StringToHash("ritmo");
        static readonly int Jugador = Shader.PropertyToID("_Jugador");
        static readonly int Tenido = Shader.PropertyToID("_Tenido");
        static readonly int Escuadra = Shader.PropertyToID("_Escuadra");
        static readonly int Sombra = Shader.PropertyToID("_Sombra");
        static readonly int Aparece = Shader.PropertyToID("_Aparece");
        static readonly int Fuerza = Shader.PropertyToID("_Fuerza");

        /// <summary>Metros a partir de los que se dibuja más sencillo. Depende de los gráficos elegidos.</summary>
        public static float Lejos { get; set; } = 14f;
        /// <summary>Si cada uno echa su propia sombra. Solo con los gráficos altos.</summary>
        public static bool SombrasVivas { get; set; }
        /// <summary>Metros hasta los que se ven esas sombras.</summary>
        public const float AlcanceDeSombras = 30f;

        [SerializeField] SkinnedMeshRenderer piel;
        [SerializeField] Transform torso;
        [SerializeField] Transform cabeza;
        [SerializeField] Transform[] brazoDerecho;
        [SerializeField] Transform[] brazoIzquierdo;
        // El casco, la máscara y la armadura de los míticos.
        [SerializeField] SkinnedMeshRenderer piezas;
        // Lo que flota alrededor de un legendario, colgado de sus huesos.
        [SerializeField] Renderer[] adornos;
        // Postura de la cabeza y altura del torso con el cuerpo quieto, para medir lo que añade la animación.
        [SerializeField] Quaternion reposoCabeza = Quaternion.identity;
        [SerializeField] Vector3 reposoTorso;
        // El mismo cuerpo con menos triángulos, para cuando está lejos. No todos lo tienen.
        [SerializeField] Mesh ligera;
        Mesh completa;

        static readonly RaycastHit[] pisado = new RaycastHit[1];

        /// <summary>La cámara de la partida, para saber quién está lejos. Null en el menú.</summary>
        public static Camera Vista { get; set; }

        string personaje;
        bool enElMenu;
        bool lejano;
        Aura aura;
        Color? color;
        Color escuadra;
        bool propio;
        Transform mancha;
        Animator animador;
        Material[] materiales;
        Dedos dedosDerechos, dedosIzquierdos;
        Quaternion reposoDerecho, reposoIzquierdo;
        Vector3 hombroDerecho, hombroIzquierdo;
        Vector3 empunadura;
        bool larga;
        Transform soporte;
        ModeloArma arma;
        DatosArma datos;
        DatosCamuflaje camuflaje;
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
        Postura postura;
        bool enElAire;
        bool apuntando;
        // Cuánto se apartan las piernas de hacia donde apunta el cuerpo, y si están dando el paso para volver.
        float desvio;
        bool recoloca;
        float giroAnterior;
        float giroPorSegundo;
        Vector3 velocidad;
        Vector3 velocidadAnterior;
        // Hacia delante y hacia los lados, en grados.
        Vector2 inclinado;
        Vector2 inercia;
        float descanso;
        float enMira;
        float tiempoEnElAire;
        float finCaida;
        float ultimoGolpe = float.MinValue;
        float fase;
        Pasos pasos;
        // De 0 a 1, para pasar de una postura a otra sin saltos.
        float agache;
        float vuelo;
        float desliza;
        float tumba;
        // Lo que lleva arrastrado, en empujones, y lo que lo frena la pared que tenga a los pies.
        float arrastre;
        float sitioDetras = 9f;
        float adelanta;
        // De 0 a 1, cuánto recoge el arma por tener una pared delante.
        float arrima;
        float destinoArrima;
        float proximaPared;
        float ultimoCambio = float.MinValue;
        float ultimoLanzamiento = float.MinValue;
        bool conGranada;
        float brazoAtras;
        GameObject granada;
        // Tumbado en una escalera o una cuesta: lo que se inclina, dónde estaría recto y cómo quedó.
        float ladera, alza;
        float laderaVista, alzaVista;
        bool ladeado;
        Pose recto, puesto;
        Transform cadera;
        Vector3 reposoCadera;
        Quaternion giroTorso;
        Pierna izquierda;
        Pierna derecha;
        static Material sombraRedonda;
        MaterialPropertyBlock manchado;
        Renderer pintorDeMancha;
        bool visible = true;
        bool proyecta;

        /// <summary>El pie no cuelga de la pierna: la pierna se dobla hasta alcanzarlo.</summary>
        readonly struct Pierna
        {
            readonly Transform muslo, tibia, tobillo;
            public readonly Transform pie;

            readonly Pose reposo;

            public Pierna(Transform[] huesos, string lado)
            {
                Transform Hueso(string nombre) => System.Array.Find(huesos, h => h.name == nombre + lado);
                (muslo, tibia, tobillo, pie) = (Hueso("UpperLeg."), Hueso("LowerLeg."), Hueso("LowerLeg.").GetChild(0), Hueso("Foot."));
                reposo = new Pose(pie.localPosition, pie.localRotation);
            }

            public void Reposar() => pie.SetLocalPositionAndRotation(reposo.position, reposo.rotation);

            /// <param name="rodilla">Hacia dónde sale la rodilla.</param>
            /// <param name="cuanto">De 0, que se queda como la puso la animación, a 1.</param>
            public void Alcanzar(Vector3 rodilla, float cuanto)
            {
                var animada = tibia.position - (muslo.position + tobillo.position) / 2f;
                Doblar(muslo, tibia, tobillo, pie.position, Vector3.Slerp(animada.normalized, rodilla.normalized, cuanto));
            }
        }

        /// <param name="piezas">Lo que lleva encima un mítico. Null en los soldados.</param>
        public void Configurar(SkinnedMeshRenderer piel, SkinnedMeshRenderer piezas, Transform torso, Transform cabeza, Transform[] derecho, Transform[] izquierdo) =>
            (this.piel, this.piezas, this.torso, this.cabeza, brazoDerecho, brazoIzquierdo) = (piel, piezas, torso, cabeza, derecho, izquierdo);

        /// <param name="adornos">Null si no lleva.</param>
        public void Adornar(Renderer[] adornos) => this.adornos = adornos ?? System.Array.Empty<Renderer>();

        /// <summary>Lo que hace falta para enseñar solo sus brazos.</summary>
        public void Partes(out SkinnedMeshRenderer piel, out SkinnedMeshRenderer piezas, out Transform[] derecho, out Transform[] izquierdo) =>
            (piel, piezas, derecho, izquierdo) = (this.piel, this.piezas, brazoDerecho, brazoIzquierdo);

        /// <param name="propio">El de quien juega suena por el arma en primera persona, no por el muñeco.</param>
        /// <param name="color">El de la partida. Null para llevar su uniforme.</param>
        public static Muneco Crear(string personaje, DatosArma arma, DatosCamuflaje camuflaje, Color? color, bool propio)
        {
            var muneco = Instantiate(Resources.Load<GameObject>("Munecos/" + personaje)).GetComponent<Muneco>();
            muneco.personaje = personaje;
            muneco.Preparar(arma, camuflaje, color, propio);
            return muneco;
        }

        /// <summary>Otro igual, en el mismo sitio.</summary>
        public static Muneco Crear(Muneco otro)
        {
            var copia = Crear(otro.personaje, otro.datos, otro.camuflaje, otro.color, otro.propio);
            copia.transform.SetPositionAndRotation(otro.transform.position, otro.transform.rotation);
            copia.DeEscuadra(otro.escuadra);
            return copia;
        }

        public bool Visible
        {
            set
            {
                visible = value;
                Proyectar();
                if (aura != null)
                    aura.Visible = value;
                mancha.gameObject.SetActive(value);
                if (granada != null)
                    granada.SetActive(value);
            }
        }

        // Con sombras en vivo, de quien juega en primera persona no se ve el cuerpo pero sí su sombra.
        void Proyectar()
        {
            proyecta = SombrasVivas && !enElMenu;
            var modo = !proyecta ? ShadowCastingMode.Off : visible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            void Poner(Renderer pieza) => (pieza.enabled, pieza.shadowCastingMode) = (visible || proyecta, modo);
            Poner(piel);
            if (piezas != null)
                Poner(piezas);
            foreach (var adorno in adornos)
                Poner(adorno);
            if (caido)
                return;
            soporte.gameObject.SetActive(visible || proyecta);
            arma.Proyectar(modo);
        }

        /// <summary>Para el menú: de pie, con el arma baja y mirando a quien lo mira. Ni sombra en el suelo ni pasos.</summary>
        public void Posar()
        {
            enElMenu = true;
            descanso = 1f;
            mancha.gameObject.SetActive(false);
            animador.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        /// <summary>De 0, al sol, a 1.</summary>
        public float EnSombra => sombraVista;

        /// <summary>Punta del cañón, de donde sale el trazo de cada bala.</summary>
        public Vector3 Boca => arma.Boca;
        public Vector3 ManoDerecha => brazoDerecho[2].position;

        void Preparar(DatosArma datos, DatosCamuflaje camuflaje, Color? color, bool propio)
        {
            (this.datos, this.camuflaje, this.color, this.propio) = (datos, camuflaje, color, propio);
            animador = GetComponent<Animator>();
            materiales = piezas == null ? new[] { piel.material } : new[] { piel.material, piezas.material };
            foreach (var material in materiales)
            {
                if (color is { } suyo)
                    material.SetColor(Jugador, suyo);
                else
                    material.SetFloat(Tenido, 0f);
            }
            aura = Aura.Poner(transform, CatalogoEfectos.DePersonaje(personaje), Vector2.zero, true);
            (dedosDerechos, dedosIzquierdos) = (new Dedos(brazoDerecho[2]), new Dedos(brazoIzquierdo[2]));
            (reposoDerecho, reposoIzquierdo) = (brazoDerecho[2].localRotation, brazoIzquierdo[2].localRotation);
            (hombroDerecho, hombroIzquierdo) = (brazoDerecho[0].localPosition, brazoIzquierdo[0].localPosition);
            var huesos = GetComponentsInChildren<Transform>();
            cadera = System.Array.Find(huesos, h => h.name == "Body");
            (reposoCadera, giroTorso) = (cadera.localPosition, torso.localRotation);
            (izquierda, derecha) = (new Pierna(huesos, "L"), new Pierna(huesos, "R"));
            soporte = new GameObject("Arma").transform;
            soporte.SetParent(transform, false);
            PonerArma();
            Proyectar();
            mancha = new GameObject("Sombra", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            mancha.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            mancha.GetComponent<Renderer>().sharedMaterial = sombraRedonda != null ? sombraRedonda
                : sombraRedonda = new Material(Resources.Load<Shader>("Mapas/MapaSombra"));
            mancha.SetParent(transform, false);
            mancha.localScale = Vector3.one * 1.15f;
            (pintorDeMancha, manchado) = (mancha.GetComponent<Renderer>(), new MaterialPropertyBlock());
            pasos = new Pasos(gameObject, propio);
            // Que dos personajes quietos no respiren a la vez.
            fase = Random.Range(0f, 10f);
            giroAnterior = transform.eulerAngles.y;
            if (propio)
                return;
            altavoz = gameObject.AddComponent<AudioSource>();
            altavoz.spatialBlend = 1f;
            altavoz.rolloffMode = AudioRolloffMode.Linear;
            (altavoz.minDistance, altavoz.maxDistance, altavoz.volume) = (4f, 55f, 0.8f * UI.Preferencias.Efectos);
        }

        void PonerArma()
        {
            arma = new ModeloArma(soporte, datos.Clave, camuflaje) { ConRelieve = !lejano };
            larga = datos.Postura == "larga";
            empunadura = larga ? CulataEnElHombro + Vector3.forward * arma.Culata : Empunadura;
            if (propio)
                return;
            sonidoDisparo = Resources.Load<AudioClip>("Sonidos/disparo_" + datos.Clave);
            sonidoRecarga = Resources.Load<AudioClip>("Sonidos/recarga_" + datos.Clave);
        }

        /// <summary>Guarda el arma que lleva y saca otra.</summary>
        public void Empunar(DatosArma datos, DatosCamuflaje camuflaje)
        {
            if (this.datos == datos && this.camuflaje == camuflaje || caido)
                return;
            (this.datos, this.camuflaje) = (datos, camuflaje);
            foreach (Transform pieza in soporte)
            {
                // Desaparece al acabar el fotograma: que no se vean las dos.
                pieza.gameObject.SetActive(false);
                Destroy(pieza.gameObject);
            }
            PonerArma();
            Proyectar();
            (ultimoCambio, inicioRecarga, ultimoDisparo) = (Time.time, float.MinValue, float.MinValue);
        }

        /// <summary>Con el brazo atrás y la granada en la mano, sin soltarla todavía.</summary>
        public bool ConGranada
        {
            set
            {
                if (conGranada == value)
                    return;
                conGranada = value;
                if (granada == null && value)
                {
                    granada = Granada.Modelo(transform);
                    granada.SetActive(visible);
                }
                else if (!value)
                {
                    Destroy(granada);
                    granada = null;
                }
            }
        }

        /// <summary>Tira una granada: el brazo pasa por encima del hombro.</summary>
        public void Lanzar()
        {
            ConGranada = false;
            ultimoLanzamiento = Time.time;
        }

        /// <summary>Se separa de quien lo lleva y se queda donde está.</summary>
        public void Soltarse()
        {
            Enderezar();
            transform.SetParent(null, true);
        }

        /// <param name="velocidad">En metros por segundo y en el mundo.</param>
        /// <param name="altura">Hacia dónde apunta, en grados: positivo hacia arriba.</param>
        public void Mover(Vector3 velocidad, float altura)
        {
            this.velocidad = new Vector3(velocidad.x, 0f, velocidad.z);
            this.altura = altura;
        }

        public void Ponerse(Postura postura, bool enElAire, bool apuntando) =>
            (this.postura, this.enElAire, this.apuntando) = (postura, enElAire, apuntando);

        /// <summary>Se encoge un instante por una bala.</summary>
        public void Herir() => ultimoGolpe = Time.time;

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
            Enderezar();
            caido = true;
            ConGranada = false;
            // Tumbado ya está en el suelo: solo se le cae la cabeza.
            if (tumba < 0.5f)
                animador.CrossFade("caer", 0.08f);
            soporte.gameObject.SetActive(false);
            Mapa.Dejar(transform);
            Destroy(gameObject, 2.6f);
        }

        /// <summary>El contorno se enciende del color de su escuadra. Transparente, si van todos contra todos.</summary>
        public void DeEscuadra(Color color)
        {
            escuadra = color;
            foreach (var material in materiales)
                material.SetColor(Escuadra, color);
        }

        /// <summary>De 0 a 1: parpadeo mientras nadie puede herirlo.</summary>
        public void Proteger(bool protegido)
        {
            foreach (var material in materiales)
                material.SetFloat(Aparece, protegido ? 1f : 0f);
        }

        void Update()
        {
            // Si nadie lo ve, la animación se para: sin esto se iría hundiendo y doblando.
            cadera.localPosition = reposoCadera;
            torso.localRotation = giroTorso;
            izquierda.Reposar();
            derecha.Reposar();
            Andar(Time.deltaTime);
            agache = Mathf.MoveTowards(agache, postura == Postura.Agachado && !caido ? 1f : 0f, Time.deltaTime / 0.16f);
            desliza = Mathf.MoveTowards(desliza, postura == Postura.Deslizandose && !caido ? 1f : 0f, Time.deltaTime / 0.16f);
            tumba = Mathf.MoveTowards(tumba, caido ? tumba < 0.5f ? 0f : 1f : postura == Postura.Tumbado ? 1f : 0f, Time.deltaTime / 0.32f);
            if (Time.time >= proximaPared && !enElMenu)
                VerParedes();
            arrima = Mathf.MoveTowards(arrima, destinoArrima, Time.deltaTime * 6f);
            vuelo = Mathf.MoveTowards(vuelo, enElAire && !caido ? 1f : 0f, Time.deltaTime / 0.12f);
            // Las piernas las lleva la carrera, menos al deslizarse y al arrastrarse.
            var suelto = (1f - desliza) * (1f - tumba);
            animador.SetFloat(X, pasoVisto.x * suelto);
            animador.SetFloat(Z, pasoVisto.y * suelto);

            // Unas pocas veces por segundo se mira si le da el sol y si está lejos.
            if (Time.time >= proximaSombra && !enElMenu)
            {
                proximaSombra = Time.time + 0.2f;
                if (Vista != null)
                    VerDeLejos((Vista.transform.position - transform.position).magnitude * Vista.fieldOfView / 60f > (lejano ? Lejos - MargenDeLejos : Lejos));
                sombra = Physics.Raycast(transform.position + Vector3.up * 1.2f, Shader.GetGlobalVector("_MapaSol"), 60f, Capas.Mapa) ? 1f : 0f;
                if (proyecta != SombrasVivas)
                    Proyectar();
                // Al sol y de cerca ya lleva su sombra de verdad: de la redonda solo hace falta un poco, donde pisa.
                var lejos = Vista == null ? 1f : Mathf.InverseLerp(AlcanceDeSombras * 0.7f, AlcanceDeSombras * 0.95f, (Vista.transform.position - transform.position).magnitude);
                manchado.SetFloat(Fuerza, proyecta ? Mathf.Lerp(0.3f, 0.62f, Mathf.Max(sombraVista, lejos)) : 0.62f);
                pintorDeMancha.SetPropertyBlock(manchado);
            }
            sombraVista = Mathf.MoveTowards(sombraVista, sombra, Time.deltaTime * 4f);
            foreach (var material in materiales)
                material.SetFloat(Sombra, sombraVista);
        }

        // Lo que tiene delante del arma y, tumbado, detrás de los pies.
        void VerParedes()
        {
            proximaPared = Time.time + 0.1f;
            var pecho = transform.position + Vector3.up * (Medidas.Ojos(postura) - 0.12f);
            var hacia = transform.rotation * Quaternion.Euler(-altura, 0f, 0f) * Vector3.forward;
            // Del pecho a la punta del cañón, y un poco más.
            var largo = empunadura.z + Vector3.Distance(soporte.position, arma.Boca) + 0.1f;
            destinoArrima = !caido && Physics.SphereCast(pecho, 0.06f, hacia, out var pared, largo, Capas.Mapa) ? Mathf.Clamp01((largo - pared.distance) / 0.35f) : 0f;
            sitioDetras = 9f;
            if (postura != Postura.Tumbado)
                return;
            var (pies, giro) = (ladeado ? EnElMundo(recto) : transform.position, transform.eulerAngles.y);
            (ladera, alza) = Apoyo.Medir(pies, giro);
            if (Physics.Raycast(pies + Vector3.up * (alza + 0.25f), Quaternion.Euler(-ladera, giro, 0f) * Vector3.back, out var detras, 1.6f, Capas.Mapa))
                sitioDetras = detras.distance;
        }

        Vector3 EnElMundo(Pose pose) => transform.parent == null ? pose.position : transform.parent.TransformPoint(pose.position);

        void Enderezar()
        {
            if (ladeado && Igual(puesto))
                transform.SetLocalPositionAndRotation(recto.position, recto.rotation);
            ladeado = false;
        }

        bool Igual(Pose pose) => transform.localPosition == pose.position && transform.localRotation == pose.rotation;

        // Tumbado en una cuesta, el cuerpo entero se inclina como ella.
        void Acostar()
        {
            // Si alguien lo ha movido desde el fotograma anterior, ese es su sitio nuevo.
            if (!ladeado || !Igual(puesto))
                recto = new Pose(transform.localPosition, transform.localRotation);
            var t = Time.deltaTime;
            laderaVista = Mathf.Lerp(laderaVista, ladera, 1f - Mathf.Exp(-14f * t));
            alzaVista = Mathf.Lerp(alzaVista, alza, 1f - Mathf.Exp(-14f * t));
            var cuanto = enElMenu ? 0f : Suave(tumba);
            if (cuanto <= 0f)
            {
                if (ladeado)
                    transform.SetLocalPositionAndRotation(recto.position, recto.rotation);
                (ladeado, laderaVista, alzaVista) = (false, ladera, alza);
                return;
            }
            transform.SetLocalPositionAndRotation(recto.position + Vector3.up * (alzaVista * cuanto), recto.rotation * Quaternion.Euler(-laderaVista * cuanto, 0f, 0f));
            (ladeado, puesto) = (true, new Pose(transform.localPosition, transform.localRotation));
        }

        // Las piernas van hacia donde camina; el pecho y el arma, hacia donde apunta.
        void Andar(float t)
        {
            if (t <= 0f)
                return;
            var giro = transform.eulerAngles.y;
            var girado = Mathf.DeltaAngle(giroAnterior, giro);
            // Al reaparecer cambia de golpe: eso no es un giro.
            if (Mathf.Abs(girado) > 100f)
                girado = 0f;
            giroAnterior = giro;
            if (caido)
            {
                desvio = Mathf.MoveTowards(desvio, 0f, 400f * t);
                inclinado = Vector2.MoveTowards(inclinado, Vector2.zero, 60f * t);
                return;
            }
            giroPorSegundo = Mathf.Lerp(giroPorSegundo, girado / t, 1f - Mathf.Exp(-12f * t));

            var suelo = enElAire ? Vector3.zero : velocidad;
            var propia = transform.InverseTransformDirection(suelo);
            var rapidez = new Vector2(propia.x, propia.z).magnitude;
            var andando = rapidez > 0.35f;
            float destino;
            if (andando)
            {
                recoloca = false;
                var rumbo = Mathf.Atan2(propia.x, propia.z) * Mathf.Rad2Deg;
                // De espaldas, la cadera mira al revés de hacia donde va. El margen evita que dude justo de lado.
                if (Mathf.Abs(rumbo) > (desvio * rumbo > 0f ? 108f : 84f))
                    rumbo -= Mathf.Sign(rumbo) * 180f;
                destino = Mathf.Clamp(rumbo, -GiroDeCadera, GiroDeCadera);
            }
            else
            {
                // Quieto, los pies se quedan donde están hasta que el pecho gira demasiado: entonces da un paso.
                desvio -= girado;
                recoloca |= Mathf.Abs(desvio) > GiroQuieto;
                recoloca &= Mathf.Abs(desvio) > 2f;
                destino = recoloca ? 0f : desvio;
            }
            desvio = Mathf.MoveTowards(Mathf.Lerp(desvio, destino, 1f - Mathf.Exp((andando ? -9f : -7f) * t)), destino, 20f * t);
            desvio = Mathf.Clamp(desvio, -80f, 80f);

            // De lado y hacia atrás corre algo menos, pero la zancada es entera.
            paso = Quaternion.Euler(0f, 0f, desvio) * new Vector2(propia.x, propia.z) / VelocidadDeCarrera;
            paso = Vector2.ClampMagnitude(paso * (rapidez > 3f ? 1.25f : 1f), 1f);
            if (recoloca)
                paso = new Vector2(Mathf.Sign(desvio) * 0.3f, 0f);
            pasoVisto = Vector2.Lerp(pasoVisto, paso, 1f - Mathf.Exp(-13f * t));
            animador.SetFloat(Ritmo, Mathf.Lerp(1f, Mathf.Clamp(rapidez / VelocidadDeCarrera / Mathf.Max(pasoVisto.magnitude, 0.2f), 0.75f, 1.4f), andando ? 1f : 0f));

            // Se echa hacia donde acelera y hacia dentro de las curvas, como al correr de verdad.
            var acelera = transform.InverseTransformDirection((suelo - velocidadAnterior) / t);
            velocidadAnterior = suelo;
            var echado = new Vector2(Mathf.Clamp(acelera.z * 0.45f, -9f, 9f) + propia.z * 1.3f + Mathf.Max(0f, propia.z - 4.6f) * 4.5f,
                Mathf.Clamp(-acelera.x * 0.4f, -7f, 7f) - propia.x * 0.7f - Mathf.Clamp(giroPorSegundo * propia.z * 0.008f, -7f, 7f));
            inclinado = Vector2.Lerp(inclinado, echado * ((1f - 0.6f * agache) * (1f - desliza) * (1f - tumba)), 1f - Mathf.Exp(-6f * t));

            inercia = Vector2.Lerp(inercia, new Vector2(Mathf.Clamp(giroPorSegundo * 0.02f, -9f, 9f), enElAire ? 1f : 0f), 1f - Mathf.Exp(-9f * t));
            enMira = Mathf.MoveTowards(enMira, apuntando ? 1f : 0f, t / 0.2f);
            var tranquilo = !apuntando && postura == Postura.DePie && !Recargando && Time.time > ultimoDisparo + SegundosEnGuardia;
            // Quieto también baja algo el arma, pero menos y más tarde.
            var baja = !tranquilo ? 0f : andando && rapidez > 2.2f && propia.z > -0.5f ? 1f : Time.time > ultimoDisparo + 5f ? 0.4f : 0f;
            descanso = enElMenu ? 1f : Mathf.MoveTowards(descanso, baja, t * (baja > descanso ? 2.6f : 9f));

            if (enElAire)
                tiempoEnElAire += t;
            else
            {
                if (tiempoEnElAire > 0.2f)
                {
                    finCaida = Time.time + SegundosDeCaida;
                    pasos.Caer();
                }
                tiempoEnElAire = 0f;
            }
            arrastre += (Mathf.Abs(propia.z) + Mathf.Abs(propia.x)) * Mathf.Sign(propia.z + 0.1f) * t / MetrosPorEmpujon;
            pasos.Andar(rapidez * t, rapidez, postura);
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
            Acostar();
            // El arma apunta a donde mira, aunque el cuerpo vaya inclinado.
            var altura = this.altura - (ladeado ? laderaVista * Suave(tumba) : 0f);
            if (!enElMenu)
                PosarSombra();
            // El arma sigue el vaivén del cuerpo al correr. Se mide antes de agacharlo.
            var vaiven = Vector3.Scale(transform.InverseTransformPoint(torso.position) - reposoTorso, new Vector3(0.6f, 0.7f, 0.3f));
            DoblarPiernas();
            if (caido)
                return;
            var golpe = Mathf.Clamp01(1f - (Time.time - ultimoGolpe) / SegundosDeGolpe);
            golpe *= golpe;
            torso.rotation = Quaternion.AngleAxis(-15f * golpe, transform.right) * Quaternion.AngleAxis(11f * golpe, transform.up) * torso.rotation;
            // En el suelo ni se ladea ni se levanta tanto.
            var enPie = 1f - Suave(tumba);
            torso.rotation = Quaternion.AngleAxis(-altura * 0.45f * Mathf.Lerp(0.3f, 1f, enPie), transform.right)
                * Quaternion.AngleAxis(larga ? PechoDeLado * enPie : 0f, transform.up) * torso.rotation;
            cabeza.rotation = Quaternion.Slerp(cabeza.rotation, transform.rotation * Quaternion.Euler(-altura * 0.7f + 5f * enMira - 12f * golpe, enElMenu ? GiroDeCabezaEnElMenu : 0f, -7f * enMira) * reposoCabeza, 0.8f);

            var disparo = Time.time - ultimoDisparo;
            float? recarga = Recargando ? (Time.time - inicioRecarga) / datos.SegundosDeRecarga : null;
            arma.Mover(disparo, recarga);

            var retroceso = Mathf.Clamp01(1f - disparo * 8f) * datos.Retroceso;
            var ladeo = recarga == null ? 0f : ModeloArma.Tramo(recarga.Value, 0f, 0.14f) - ModeloArma.Tramo(recarga.Value, 0.86f, 1f);
            var hombros = Hombros + vaiven * enPie + new Vector3(0f, -BajanHombros, 0.1f) * Suave(agache);
            var (baja, alza) = (Suave(descanso), Suave(enMira));
            var respira = Mathf.Sin(Time.time * 1.6f + fase) * (1f - 0.7f * alza);
            hombros += Quaternion.Euler(inclinado.x, 0f, inclinado.y) * Hombros - Hombros + new Vector3(0f, 0.006f * respira, -0.05f * golpe);
            hombros = Vector3.Lerp(Vector3.Lerp(hombros, HombrosAlDeslizarse, Suave(desliza)), HombrosTumbado + new Vector3(Codos * 0.05f, 0f, adelanta), Suave(tumba));
            var recoge = Suave(arrima);
            // Con el arma baja ya no sigue la vista arriba y abajo.
            var mira = Quaternion.Euler(-altura * (1f - 0.8f * baja) - 2.5f * retroceso + 16f * ladeo + 0.7f * respira - 6f * inercia.y, -inercia.x, -0.5f * inercia.x);
            // Al cambiar de arma, o con el otro brazo ocupado en la granada, baja.
            var saca = Mathf.Clamp01(1f - (Time.time - ultimoCambio) / SegundosDeCambio);
            var lanza = (Time.time - ultimoLanzamiento) / SegundosDeLanzar;
            brazoAtras = Mathf.MoveTowards(brazoAtras, conGranada ? 1f : 0f, Time.deltaTime / (lanza < 1f ? 0.01f : 0.2f));
            var suelta = Mathf.Max(brazoAtras, lanza < 1f ? ModeloArma.Tramo(1f - lanza, 0f, 0.3f) : 0f);
            var agarre = empunadura + EnLaCara * alza + AlDescansar * baja + AlArrimarse * recoge + new Vector3(0f, -0.3f * saca * saca - 0.16f * suelta, -0.05f * saca);
            soporte.SetLocalPositionAndRotation(hombros + mira * (agarre + Vector3.back * (0.035f * retroceso) + Vector3.down * (0.08f * ladeo)),
                mira * Quaternion.Euler(GiroAlDescansar * (baja * (1f - recoge)) + GiroAlArrimarse * recoge + new Vector3(38f * saca * saca + 14f * suelta, 0f, 0f)) * Quaternion.Euler(0f, 0f, -22f * ladeo));

            (brazoDerecho[0].localPosition, brazoIzquierdo[0].localPosition) = (hombroDerecho, hombroIzquierdo);
            // Tumbado se apoya en los codos, bien abiertos.
            var mano = arma.ManoDerecha(dedosDerechos);
            // Lo que se agarra queda en el mismo sitio de la mano que la empuñadura.
            var enLaMano = Quaternion.Inverse(mano.rotation) * -mano.position;
            if (suelta > 0f)
                mano = Lanzando(mano, hombros, lanza, suelta);
            Agarrar(brazoDerecho, reposoDerecho, mano, Vector3.Lerp(new Vector3(0.95f, -0.45f, -0.1f), new Vector3(0.75f, -0.7f, -0.2f), enPie));
            if (granada != null)
                granada.transform.SetPositionAndRotation(brazoDerecho[2].position + soporte.rotation * mano.rotation * enLaMano, soporte.rotation * mano.rotation);
            Agarrar(brazoIzquierdo, reposoIzquierdo, arma.ManoIzquierda(disparo, recarga, dedosIzquierdos), Vector3.Lerp(new Vector3(-0.9f, -0.5f, 0.2f), new Vector3(-0.6f, -0.8f, 0.1f), enPie));
        }

        // De atrás, por encima del hombro, hasta delante. Medido desde el arma, como las demás posturas de la mano.
        Pose Lanzando(Pose enElArma, Vector3 hombros, float lanza, float cuanto)
        {
            var t = lanza >= 1f ? 0f : Mathf.Clamp01(lanza / 0.55f);
            var sitio = t < 0.5f ? Vector3.Lerp(ManoAtras, ManoArriba, Suave(t * 2f)) : Vector3.Lerp(ManoArriba, ManoAbajo, Suave(t * 2f - 1f));
            // Tumbado no puede echar el brazo tan atrás.
            sitio = Vector3.Scale(sitio, new Vector3(1f, 1f - 0.45f * tumba, 1f));
            var giro = soporte.rotation * enElArma.rotation;
            var girada = Quaternion.AngleAxis(Mathf.Lerp(-95f, 35f, t), transform.right) * giro;
            var peso = Suave(cuanto);
            return new Pose(Vector3.Lerp(enElArma.position, soporte.InverseTransformPoint(transform.TransformPoint(hombros + sitio)), peso),
                Quaternion.Inverse(soporte.rotation) * Quaternion.Slerp(giro, girada, peso));
        }

        static float Suave(float x) => x * x * (3f - 2f * x);

        // Al arrastrarse, el peso pasa de un codo al otro.
        float Codos => Mathf.Sin(arrastre * Mathf.PI) * Mathf.Clamp01(velocidad.magnitude);

        void DoblarPiernas()
        {
            // Tendido en el suelo manda la animación.
            if (caido && agache <= 0f && vuelo <= 0f && desliza <= 0f && tumba <= 0f && desvio == 0f)
                return;
            // Al tocar el suelo las rodillas ceden y vuelven.
            var cede = finCaida > Time.time ? Mathf.Sin((finCaida - Time.time) / SegundosDeCaida * Mathf.PI) * 0.42f : 0f;
            var (baja, sube) = (Mathf.Max(Suave(agache), cede), Suave(vuelo) * (1f - agache));
            var eje = transform.up;
            var piernas = Quaternion.AngleAxis(desvio, eje);
            void Girar(Transform hueso, Quaternion giro) =>
                hueso.SetPositionAndRotation(transform.position + giro * (hueso.position - transform.position), giro * hueso.rotation);
            Girar(cadera, piernas);
            Girar(izquierda.pie, piernas);
            Girar(derecha.pie, piernas);
            // El cuerpo entero se echa a un lado con los pies en su sitio. El pecho deshace el giro de la cadera.
            var echa = transform.rotation * Quaternion.Euler(inclinado.x, 0f, inclinado.y) * Quaternion.Inverse(transform.rotation);
            Girar(cadera, echa);
            torso.rotation = Quaternion.AngleAxis(-desvio * 0.88f, eje) * torso.rotation;
            // Quieto y agachado apoya una rodilla atrás; andando, los pies siguen la zancada.
            var quieto = baja * (1f - Mathf.Clamp01(pasoVisto.magnitude * 2f));
            Vector3 De(float alto, float adelante) => transform.up * alto + transform.forward * adelante;
            izquierda.pie.position += De(0.3f * sube, 0.2f * quieto + 0.1f * sube);
            derecha.pie.position += De(0.12f * sube + 0.07f * quieto, -0.24f * quieto - 0.2f * sube);
            derecha.pie.rotation = Quaternion.AngleAxis(38f * quieto + 30f * sube, transform.right) * derecha.pie.rotation;
            cadera.position += De(-BajaCadera * baja, -0.06f * baja);
            torso.rotation = Quaternion.AngleAxis(Inclinacion * baja, transform.right) * torso.rotation;
            var fija = Mathf.Max(agache, vuelo);
            if (desliza > 0f)
                Deslizar(Suave(desliza));
            if (tumba > 0f)
                Tumbar(Suave(tumba));
            fija = Mathf.Max(fija, Mathf.Max(desliza, tumba));
            var (rodillaIzquierda, rodillaDerecha) = (piernas * transform.TransformDirection(-0.3f, 0.2f, 1f), piernas * transform.TransformDirection(0.35f, 0.1f, 1f));
            if (desliza > 0f)
                (rodillaIzquierda, rodillaDerecha) = (Vector3.Slerp(rodillaIzquierda, transform.TransformDirection(-0.2f, 1f, 0.3f), desliza),
                    Vector3.Slerp(rodillaDerecha, transform.TransformDirection(0.8f, 0.4f, 0.6f), desliza));
            if (tumba > 0f)
                (rodillaIzquierda, rodillaDerecha) = (Vector3.Slerp(rodillaIzquierda, transform.TransformDirection(-1f, -0.15f, 0.25f), tumba),
                    Vector3.Slerp(rodillaDerecha, transform.TransformDirection(1f, -0.15f, 0.25f), tumba));
            izquierda.Alcanzar(rodillaIzquierda, fija);
            derecha.Alcanzar(rodillaDerecha, fija);
        }

        // Lleva la cadera a un sitio y vuelca el cuerpo hacia delante. Lo que cuelga de ella va detrás.
        void Volcar(Vector3 sitio, float grados, float cuanto)
        {
            var volcada = Quaternion.AngleAxis(grados, transform.right) * cadera.rotation;
            cadera.SetPositionAndRotation(Vector3.Lerp(cadera.position, transform.TransformPoint(sitio), cuanto), Quaternion.Slerp(cadera.rotation, volcada, cuanto));
        }

        void Pisar(Transform pie, Vector3 sitio, float grados, float cuanto)
        {
            var girado = Quaternion.AngleAxis(grados, transform.right) * pie.rotation;
            pie.SetPositionAndRotation(Vector3.Lerp(pie.position, transform.TransformPoint(sitio), cuanto), Quaternion.Slerp(pie.rotation, girado, cuanto));
        }

        void Deslizar(float cuanto)
        {
            Volcar(new Vector3(0f, CaderaAlDeslizarse, -0.12f), EchadoAlDeslizarse, cuanto);
            Pisar(izquierda.pie, new Vector3(-0.1f, 0.14f, 0.78f), -38f, cuanto);
            Pisar(derecha.pie, new Vector3(0.16f, 0.1f, 0.22f), 20f, cuanto);
            torso.rotation = Quaternion.AngleAxis(16f * cuanto, transform.right) * torso.rotation;
        }

        void Tumbar(float cuanto)
        {
            // Con una pared a los pies se corre hacia delante y, si no basta, encoge las piernas.
            var falta = Mathf.Clamp(-Medidas.PiesTumbado - sitioDetras + 0.08f, 0f, 0.8f);
            adelanta = Mathf.MoveTowards(adelanta, Mathf.Min(falta, 0.3f), Time.deltaTime * 1.5f);
            var encoge = Mathf.Max(0f, falta - adelanta);
            var anda = caido ? 0f : Mathf.Clamp01(velocidad.magnitude);
            var ladeo = Codos;
            Volcar(CaderaTumbado + new Vector3(-0.03f * ladeo, 0f, adelanta), VueltaTumbado, cuanto);
            cadera.rotation = Quaternion.AngleAxis(7f * ladeo * cuanto, transform.forward) * cadera.rotation;
            // Una pierna empuja mientras la otra se recoge.
            void Pierna(Transform pie, float lado)
            {
                var recogida = Mathf.Max(0f, Mathf.Sin(arrastre * Mathf.PI) * lado) * anda * RecogeLaPierna + encoge;
                Pisar(pie, new Vector3(lado * (0.15f + 0.45f * recogida), 0.1f, CaderaTumbado.z - PiernasTumbado + recogida + adelanta), 78f, cuanto);
            }
            Pierna(izquierda.pie, -1f);
            Pierna(derecha.pie, 1f);
            torso.rotation = Quaternion.AngleAxis(-LevantaElPecho * cuanto * (caido ? 0f : 1f), transform.right) * Quaternion.AngleAxis(-6f * ladeo * cuanto, transform.up) * torso.rotation;
        }

        public void DeLejos(Mesh ligera) => this.ligera = ligera;

        /// <summary>De lejos se dibuja con menos triángulos: no se nota y el teléfono lo agradece.</summary>
        public void VerDeLejos(bool lejos)
        {
            lejano = lejos;
            arma.ConRelieve = !lejos;
            if (ligera == null)
                return;
            completa ??= piel.sharedMesh;
            var toca = lejos ? ligera : completa;
            if (piel.sharedMesh != toca)
                piel.sharedMesh = toca;
        }

        public void Reposo(Quaternion cabeza, Vector3 torso) => (reposoCabeza, reposoTorso) = (cabeza, torso);

        void Agarrar(Transform[] brazo, Quaternion reposo, Pose mano, Vector3 codo)
        {
            var destino = soporte.TransformPoint(mano.position);
            var hacia = destino - brazo[0].position;
            var alcance = (Vector3.Distance(brazo[0].position, brazo[1].position) + Vector3.Distance(brazo[1].position, brazo[2].position)) * 0.97f;
            brazo[0].position += hacia.normalized * Mathf.Clamp(hacia.magnitude - alcance, 0f, AdelantaHombro);
            Doblar(brazo[0], brazo[1], brazo[2], destino, transform.TransformDirection(codo));
            Torcer(brazo[1], brazo[2], reposo, soporte.rotation * mano.rotation);
        }

        /// <summary>Gira la muñeca y reparte lo que se tuerce sobre sí misma con el antebrazo, como en un brazo de verdad.</summary>
        /// <param name="reposo">El giro de la muñeca con el brazo caído.</param>
        /// <param name="mano">Cómo tiene que quedar, en el mundo.</param>
        public static void Torcer(Transform antebrazo, Transform muneca, Quaternion reposo, Quaternion mano)
        {
            muneca.rotation = mano;
            var eje = muneca.localPosition.normalized;
            var q = muneca.localRotation * Quaternion.Inverse(reposo);
            var grados = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(q.x * eje.x + q.y * eje.y + q.z * eje.z, q.w));
            antebrazo.rotation *= Quaternion.AngleAxis(grados * 0.55f, eje);
            muneca.rotation = mano;
        }

        /// <summary>Dobla un brazo o una pierna para que su punta llegue a un sitio.</summary>
        /// <param name="articulacion">Hacia dónde sale el codo o la rodilla, en el mundo.</param>
        public static void Doblar(Transform arriba, Transform abajo, Transform punta, Vector3 destino, Vector3 articulacion)
        {
            var (primero, segundo) = (Vector3.Distance(arriba.position, abajo.position), Vector3.Distance(abajo.position, punta.position));
            var hacia = destino - arriba.position;
            var distancia = Mathf.Clamp(hacia.magnitude, Mathf.Abs(primero - segundo) + 0.05f, primero + segundo - 0.002f);
            hacia.Normalize();
            var coseno = Mathf.Clamp((primero * primero + distancia * distancia - segundo * segundo) / (2f * primero * distancia), -1f, 1f);
            var medio = arriba.position + hacia * (primero * coseno)
                + Vector3.ProjectOnPlane(articulacion, hacia).normalized * (primero * Mathf.Sqrt(1f - coseno * coseno));
            Girar(arriba, abajo.position - arriba.position, medio - arriba.position);
            Girar(abajo, punta.position - abajo.position, arriba.position + hacia * distancia - abajo.position);
        }

        static void Girar(Transform hueso, Vector3 desde, Vector3 hasta) =>
            hueso.rotation = Quaternion.FromToRotation(desde, hasta) * hueso.rotation;

        void OnDestroy()
        {
            // Los brazos en primera persona parten de un muñeco que no llega a prepararse.
            if (materiales == null)
                return;
            foreach (var material in materiales)
                Destroy(material);
        }
    }

    /// <summary>Capas de física: lo construido por un lado y los jugadores por otro.</summary>
    public static class Capas
    {
        public const int NumeroJugadores = 2; // "Ignore Raycast", que ya existe en todo proyecto.
        public const int Mapa = 1;
        public const int Jugadores = 1 << NumeroJugadores;
        /// <summary>Frena a los jugadores y deja pasar las balas, como el borde de un muelle.</summary>
        public const int NumeroLimite = 1; // "TransparentFX", que también existe siempre.
        public const int Limite = 1 << NumeroLimite;
        /// <summary>Lo que se ve, tal cual se dibuja: para las balas y para quien mira. Los jugadores no chocan con esto.</summary>
        public const int NumeroVista = 4; // "Water", otra de las que siempre existen.
        public const int Vista = 1 << NumeroVista;
    }
}
