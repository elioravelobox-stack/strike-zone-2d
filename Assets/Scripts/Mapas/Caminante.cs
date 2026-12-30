using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Cuerpo de quien juega: camina, corre, salta, se agacha, se desliza, se arrastra, choca con el mapa y lleva la cámara en primera o
    /// tercera persona.
    /// </summary>
    public sealed class Caminante : MonoBehaviour
    {
        public const float Alto = 1.8f;
        public const float Radio = 0.34f;
        // Lo que ocupa agachado y deslizándose. Tumbado no puede ser menos que el doble del radio.
        const float AltoAgachado = 1.2f;
        const float AltoDeslizandose = 1f;
        const float AltoTumbado = 0.7f;
        // Metros por segundo que sube o baja la vista al cambiar de postura.
        const float CambioDeOjos = 3.6f;
        const float Velocidad = 4.4f;
        /// <summary>Corriendo con la palanca a tope hacia delante.</summary>
        public const float Carrera = 6.3f;
        const float FrenoAgachado = 0.5f;
        const float VelocidadTumbado = 1.4f;
        // Al deslizarse sale más deprisa que corriendo y va perdiendo fuerza.
        const float DeslizaAlEmpezar = 8.6f;
        const float DeslizaAlAcabar = 3.4f;
        const float SegundosDeslizando = 0.8f;
        const float SegundosEntreDeslizamientos = 0.9f;
        // Hay que llevar algo de carrera para deslizarse, y con un muro delante se acaba.
        const float RapidezParaDeslizarse = 4.8f;
        // Dejando pulsado el botón de agacharse, se tumba.
        const float SegundosParaTumbarse = 0.35f;
        const float Nunca = float.MaxValue;
        // Sube 1,25 m: alcanza para una caja o un murete, no para un muro.
        const float Impulso = 7.1f;
        // Vale pulsar un poco antes de tocar el suelo o justo después de dejarlo.
        const float MargenDeSalto = 0.12f;
        // De lado y hacia atrás se va algo más despacio.
        const float FrenoDeEspaldas = 0.8f;
        const float Gravedad = 20f;
        // Los metros que puede faltarle hasta el suelo para bajar pegado a él.
        const float BajaPegado = 0.45f;
        const float Tope = 75f;
        const float AnguloPrimera = 62f;
        // Corriendo y deslizándose se abre un poco la vista: se nota la velocidad.
        const float AbreAlCorrer = 6f;
        const float LadeaAlDeslizarse = 3.5f;
        const float AnguloTercera = 55f;
        // Con el ojo en la mira: se ve más cerca, se camina más despacio y en tercera persona la cámara se arrima.
        const float AnguloTerceraMira = 36f;
        const float FrenoAlApuntar = 0.62f;
        const float DistanciaMira = 1.5f;
        const float SegundosParaApuntar = 0.17f;
        // Cuánto cede la cámara al caer de un salto y lo que tarda en volver.
        const float HundeAlCaer = 0.11f;
        const float SegundosDeAterrizaje = 0.28f;
        // Detrás del hombro derecho.
        static readonly Vector3 Hombro = new(0.62f, 1.68f, 0f);
        const float Distancia = 2.7f;

        CharacterController cuerpo;
        Transform camara;
        Camera lente;
        Vector3 marcha;
        float caida;
        float altoOjos = Medidas.Ojos(Postura.DePie);
        float finSalto;
        float ultimoSuelo;
        bool pegado;
        float lejos;
        float zancada;
        bool terceraPersona;
        float enfoque;
        float finAterrizaje;
        float golpeAlCaer;
        Vector3 rumboAlDeslizarse;
        float inicioDeslizarse = float.MinValue;
        float inicioPulsado = Nunca;
        bool levantaAlSoltar;
        // De 0 a 1, para que la cámara no dé saltos.
        float vistaDeCarrera;
        float vistaTumbado;
        float vistaDeslizandose;

        /// <summary>Quiere tener el ojo en la mira.</summary>
        public bool Apuntando { get; set; }
        /// <summary>Aunque quiera, ahora no puede: con las manos ocupadas no se mira por un telescopio.</summary>
        public bool SinMira { get; set; }
        /// <summary>Grados que abarca la vista en primera persona con el ojo en la mira.</summary>
        public float AnguloDeMira { get; set; } = 40f;
        /// <summary>El ojo pegado al cristal: en tercera persona también se mira desde él.</summary>
        public bool Telescopio { get; set; }
        /// <summary>Lo cerca que está el ojo de la mira, de 0 a 1.</summary>
        public float Enfoque => Mathf.SmoothStep(0f, 1f, enfoque);

        public float Giro { get; private set; }
        public float Altura { get; private set; }
        /// <summary>En metros por segundo, sin contar las caídas.</summary>
        public Vector3 Marcha => marcha;
        public Vector3 Ojos => transform.position + Vector3.up * altoOjos;
        public Postura Postura { get; private set; }
        public bool Agachado => Postura == Postura.Agachado;
        /// <summary>Va a la carrera: más deprisa que andando y con el arma baja.</summary>
        public bool Corriendo { get; private set; }
        /// <summary>Mientras dispara no puede correr.</summary>
        public bool Ocupado { get; set; }
        public bool EnElAire => Time.time - ultimoSuelo > MargenDeSalto;

        public bool TerceraPersona
        {
            get => terceraPersona;
            set
            {
                terceraPersona = value;
                SeguirConCamara(0f);
            }
        }

        public static Caminante Crear(Camera lente)
        {
            var caminante = new GameObject("Caminante") { layer = Capas.NumeroJugadores }.AddComponent<Caminante>();
            caminante.lente = lente;
            caminante.camara = lente.transform;
            var cuerpo = caminante.cuerpo = caminante.gameObject.AddComponent<CharacterController>();
            cuerpo.radius = Radio;
            caminante.PonerAlto(Alto);
            cuerpo.slopeLimit = 48f;
            cuerpo.skinWidth = 0.03f;
            // Los jugadores se atraviesan: así nadie queda atascado ni tapa una puerta.
            Physics.IgnoreLayerCollision(Capas.NumeroJugadores, Capas.NumeroJugadores);
            return caminante;
        }

        void PonerAlto(float alto)
        {
            cuerpo.height = alto;
            cuerpo.center = Vector3.up * (alto / 2f + 0.02f);
        }

        /// <summary>Agachado o tumbado, el primer toque solo levanta. Deslizándose, corta el deslizamiento.</summary>
        public void Saltar()
        {
            if (Postura is Postura.Agachado or Postura.Tumbado)
                Ponerse(Postura.DePie);
            else if (Postura == Postura.DePie || Ponerse(Postura.DePie))
                finSalto = Time.time + MargenDeSalto;
        }

        public void Agacharse(bool agachado) => Ponerse(agachado ? Postura.Agachado : Postura.DePie);

        /// <summary>
        /// Toca el botón de agacharse. De pie se agacha al momento; corriendo se desliza; agachado se levanta al soltar, y tumbado se
        /// incorpora. Si lo deja pulsado, <see cref="MantenerAgachar"/> lo tumba.
        /// </summary>
        public void PulsarAgachar()
        {
            (inicioPulsado, levantaAlSoltar) = (Time.time, false);
            switch (Postura)
            {
                case Postura.DePie when Corriendo && !EnElAire && marcha.magnitude > RapidezParaDeslizarse
                    && Time.time > inicioDeslizarse + SegundosDeslizando + SegundosEntreDeslizamientos:
                    Ponerse(Postura.Deslizandose);
                    break;
                case Postura.DePie:
                    Ponerse(Postura.Agachado);
                    break;
                case Postura.Agachado:
                    levantaAlSoltar = true;
                    break;
                case Postura.Tumbado:
                    Ponerse(Postura.Agachado);
                    inicioPulsado = Nunca;
                    break;
            }
        }

        /// <summary>En cada fotograma, si el botón de agacharse sigue pulsado.</summary>
        public void MantenerAgachar(bool pulsado)
        {
            if (inicioPulsado == Nunca)
                return;
            if (!pulsado)
            {
                if (levantaAlSoltar)
                    Ponerse(Postura.DePie);
                inicioPulsado = Nunca;
            }
            else if (Time.time >= inicioPulsado + SegundosParaTumbarse && Postura != Postura.Deslizandose && !EnElAire)
            {
                Ponerse(Postura.Tumbado);
                inicioPulsado = Nunca;
            }
        }

        static float Ocupa(Postura postura) => postura switch
        {
            Postura.Agachado => AltoAgachado,
            Postura.Deslizandose => AltoDeslizandose,
            Postura.Tumbado => AltoTumbado,
            _ => Alto
        };

        /// <summary>False si no cabe: debajo de algo bajo no se levanta.</summary>
        bool Ponerse(Postura nueva)
        {
            if (nueva == Postura)
                return true;
            if (Ocupa(nueva) > cuerpo.height && !Cabe(Ocupa(nueva)))
                return false;
            if (nueva == Postura.Deslizandose)
                (rumboAlDeslizarse, inicioDeslizarse) = (marcha.normalized, Time.time);
            (Postura, Corriendo) = (nueva, false);
            PonerAlto(Ocupa(nueva));
            return true;
        }

        bool Cabe(float alto)
        {
            var pie = transform.position;
            return !Physics.CheckCapsule(pie + Vector3.up * (cuerpo.height - Radio), pie + Vector3.up * (alto - Radio + 0.04f), Radio * 0.9f, Capas.Mapa);
        }

        public void Colocar(Transform inicio)
        {
            // Con el cuerpo encendido no se deja mover de golpe.
            cuerpo.enabled = false;
            transform.position = inicio.position + Vector3.up * 0.05f;
            cuerpo.enabled = true;
            (Giro, Altura, caida, marcha) = (inicio.eulerAngles.y, 0f, 0f, Vector3.zero);
            (Postura, altoOjos, finSalto, ultimoSuelo) = (Postura.DePie, Medidas.Ojos(Postura.DePie), 0f, Time.time);
            (Corriendo, inicioDeslizarse, inicioPulsado) = (false, float.MinValue, Nunca);
            (vistaDeCarrera, vistaTumbado, vistaDeslizandose) = (0f, 0f, 0f);
            (Apuntando, enfoque, finAterrizaje) = (false, 0f, 0f);
            PonerAlto(Alto);
            SeguirConCamara(0f);
        }

        /// <param name="paso">Palanca, de -1 a 1.</param>
        /// <param name="giro">Grados que se movió la vista en este fotograma.</param>
        /// <param name="correr">Palanca a tope hacia delante.</param>
        public void Mover(Vector2 paso, Vector2 giro, bool correr = false)
        {
            var t = Mathf.Min(Time.deltaTime, 0.1f);
            Girar(giro);
            enfoque = Mathf.MoveTowards(enfoque, Apuntando && !SinMira ? 1f : 0f, t / SegundosParaApuntar);
            Corriendo = correr && Postura == Postura.DePie && !Apuntando && !Ocupado && paso.y > 0.5f;
            if (Postura == Postura.Deslizandose)
                Deslizar(paso, correr, t);
            else
            {
                var rapidez = Postura == Postura.Tumbado ? VelocidadTumbado
                    : Corriendo ? Carrera
                    : Velocidad * Mathf.Lerp(FrenoDeEspaldas, 1f, Mathf.InverseLerp(-0.2f, 0.7f, paso.y)) * (Agachado ? FrenoAgachado : 1f);
                rapidez *= Mathf.Lerp(1f, FrenoAlApuntar, Enfoque);
                // Arranca y frena en una décima, sin patinar; hasta la carrera se tarda algo más. En el aire apenas se puede cambiar de rumbo.
                var cambio = EnElAire ? 12f : Corriendo && marcha.magnitude > Velocidad * 0.9f ? 9f : 40f;
                marcha = Vector3.MoveTowards(marcha, transform.rotation * new Vector3(paso.x, 0f, paso.y) * rapidez, t * cambio);
            }
            Caer(t);
            altoOjos = Mathf.MoveTowards(altoOjos, Medidas.Ojos(Postura), t * CambioDeOjos);
            vistaDeCarrera = Mathf.MoveTowards(vistaDeCarrera, Corriendo || Postura == Postura.Deslizandose ? 1f : 0f, t * 4f);
            vistaDeslizandose = Mathf.MoveTowards(vistaDeslizandose, Postura == Postura.Deslizandose ? 1f : 0f, t * 6f);
            vistaTumbado = Mathf.MoveTowards(vistaTumbado, Postura == Postura.Tumbado ? 1f : 0f, t * 4f);
            SeguirConCamara(t);
        }

        void Deslizar(Vector2 paso, bool correr, float t)
        {
            var parte = (Time.time - inicioDeslizarse) / SegundosDeslizando;
            // Se corrige un poco el rumbo con la palanca.
            rumboAlDeslizarse = Quaternion.Euler(0f, paso.x * 45f * t, 0f) * rumboAlDeslizarse;
            var chocado = parte > 0.15f && Vector3.ProjectOnPlane(cuerpo.velocity, Vector3.up).magnitude < 1.6f;
            if (parte < 1f && !chocado)
            {
                marcha = rumboAlDeslizarse * Mathf.Lerp(DeslizaAlEmpezar, DeslizaAlAcabar, parte * parte);
                return;
            }
            // Si sigue empujando la palanca se levanta y corre; con el botón pulsado, MantenerAgachar lo tumba.
            if (!correr || inicioPulsado != Nunca || !Ponerse(Postura.DePie))
                Ponerse(Postura.Agachado);
        }

        void Caer(float t)
        {
            // En el borde de arriba de una escalera los pies quedan un momento en el aire: se le sigue llevando al suelo.
            var cerca = pegado && SueloCerca();
            if (cuerpo.isGrounded && caida <= 0f || cerca)
            {
                if (EnElAire && !pegado && caida < -3f)
                    (golpeAlCaer, finAterrizaje) = (Mathf.Clamp01(-caida / 9f), Time.time + SegundosDeAterrizaje);
                ultimoSuelo = Time.time;
            }
            if (Time.time < finSalto && !EnElAire)
                // Ya está en el aire: no vale volver a saltar hasta tocar el suelo.
                (caida, finSalto, ultimoSuelo, pegado) = (Impulso, 0f, float.MinValue, false);
            else
            {
                // Pegado al suelo, para bajar las cuestas y escaleras corriendo sin ir a saltitos. Al salirse de un borde cae como siempre.
                var pisa = cuerpo.isGrounded && caida < 0f || cerca;
                caida = pisa ? -2f - marcha.magnitude : (pegado ? -1f : caida) - Gravedad * t;
                pegado = pisa;
            }
            // Los escalones se suben andando; en el aire no hay que trepar por las paredes.
            cuerpo.stepOffset = EnElAire ? 0.08f : 0.36f;
            var tocado = cuerpo.Move((marcha + Vector3.up * caida) * t);
            if (caida > 0f && (tocado & CollisionFlags.Above) != 0)
                caida = 0f;
        }

        bool SueloCerca() =>
            Physics.SphereCast(transform.position + Vector3.up * (Radio + 0.1f), Radio * 0.9f, Vector3.down, out var suelo, 0.1f + BajaPegado, Capas.Mapa) && suelo.normal.y > 0.6f;

        /// <summary>Mueve solo la vista, como el retroceso del arma. La cámara lo sigue en el próximo fotograma.</summary>
        public void Girar(Vector2 grados)
        {
            Giro = Mathf.Repeat(Giro + grados.x, 360f);
            Altura = Mathf.Clamp(Altura + grados.y, -Tope, Tope);
            transform.rotation = Quaternion.Euler(0f, Giro, 0f);
        }

        void SeguirConCamara(float t)
        {
            var mira = Quaternion.Euler(-Altura, Giro, 0f);
            var cerca = Enfoque;
            var desdeFuera = terceraPersona && !Telescopio;
            var abre = AbreAlCorrer * Mathf.SmoothStep(0f, 1f, vistaDeCarrera);
            lente.fieldOfView = desdeFuera ? Mathf.Lerp(AnguloTercera + abre, AnguloTerceraMira, cerca) : Mathf.Lerp(AnguloPrimera + abre, AnguloDeMira, cerca);
            if (!desdeFuera)
            {
                // Un leve vaivén al andar, que casi desaparece al apuntar.
                var rapidez = EnElAire || Postura == Postura.Deslizandose ? 0f : marcha.magnitude / Velocidad;
                zancada += t * 10.5f * rapidez;
                var vaiven = new Vector3(Mathf.Sin(zancada * 0.5f) * 0.014f, Mathf.Abs(Mathf.Cos(zancada * 0.5f)) * 0.024f, 0f) * rapidez;
                // Al arrastrarse, el cuerpo se balancea de codo a codo.
                if (Postura == Postura.Tumbado)
                    vaiven = new Vector3(Mathf.Sin(zancada * 1.4f) * 0.09f, Mathf.Abs(Mathf.Cos(zancada * 1.4f)) * 0.05f, 0f) * rapidez;
                // Las rodillas ceden al caer.
                var hundido = Mathf.Sin(Mathf.Clamp01((finAterrizaje - Time.time) / SegundosDeAterrizaje) * Mathf.PI) * HundeAlCaer * golpeAlCaer;
                camara.SetPositionAndRotation(Ojos + mira * (vaiven * (1f - 0.75f * cerca)) + Vector3.down * hundido,
                    mira * Quaternion.Euler(0f, 0f, LadeaAlDeslizarse * Mathf.SmoothStep(0f, 1f, vistaDeslizandose)));
                return;
            }

            // Del cuello al hombro y de ahí hacia atrás, sin meterse en las paredes.
            var recto = Quaternion.Euler(0f, Giro, 0f);
            // Tumbado se mira desde algo más arriba, o solo se vería el suelo.
            var centro = Ojos + Vector3.up * (Hombro.y - Medidas.Ojos(Postura.DePie) + 0.4f * Mathf.SmoothStep(0f, 1f, vistaTumbado));
            var lado = recto * Vector3.right;
            var aparte = Physics.SphereCast(centro, 0.16f, lado, out var pared, Hombro.x, Capas.Mapa) ? pared.distance : Hombro.x;
            var hombro = centro + lado * aparte;
            var atras = mira * Vector3.back;
            var distancia = Mathf.Lerp(Distancia, DistanciaMira, cerca);
            var libre = Physics.SphereCast(hombro, 0.18f, atras, out pared, distancia, Capas.Mapa) ? pared.distance : distancia;
            // Al chocar se acerca de golpe; al quedar libre se aleja despacio.
            lejos = t == 0f ? libre : Mathf.Min(libre, lejos + t * 5f);
            camara.SetPositionAndRotation(hombro + atras * lejos, mira);
        }
    }
}
