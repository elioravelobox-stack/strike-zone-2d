using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Cuerpo de quien juega: camina, salta, se agacha, choca con el mapa y lleva la cámara en primera o tercera persona.</summary>
    public sealed class Caminante : MonoBehaviour
    {
        public const float Alto = 1.8f;
        public const float Radio = 0.34f;
        /// <summary>Altura de los ojos sobre los pies.</summary>
        public const float OjosDePie = 1.62f;
        public const float OjosAgachado = 1.04f;
        const float AltoAgachado = 1.2f;
        const float SegundosParaAgacharse = 0.16f;
        const float Velocidad = 4.4f;
        const float FrenoAgachado = 0.5f;
        // Sube 1,25 m: alcanza para una caja o un murete, no para un muro.
        const float Impulso = 7.1f;
        // Vale pulsar un poco antes de tocar el suelo o justo después de dejarlo.
        const float MargenDeSalto = 0.12f;
        // De lado y hacia atrás se va algo más despacio.
        const float FrenoDeEspaldas = 0.8f;
        const float Gravedad = 20f;
        const float Tope = 75f;
        const float AnguloPrimera = 62f;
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
        float altoOjos = OjosDePie;
        float finSalto;
        float ultimoSuelo;
        float lejos;
        float zancada;
        bool terceraPersona;
        float enfoque;
        float finAterrizaje;
        float golpeAlCaer;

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
        public bool Agachado { get; private set; }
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

        /// <summary>Agachado, el primer toque solo levanta.</summary>
        public void Saltar()
        {
            if (Agachado)
                Agacharse(false);
            else
                finSalto = Time.time + MargenDeSalto;
        }

        /// <summary>Debajo de algo bajo no se levanta.</summary>
        public void Agacharse(bool agachado)
        {
            if (agachado == Agachado || !agachado && !CabeDePie())
                return;
            Agachado = agachado;
            PonerAlto(agachado ? AltoAgachado : Alto);
        }

        bool CabeDePie()
        {
            var pie = transform.position;
            return !Physics.CheckCapsule(pie + Vector3.up * (AltoAgachado - Radio), pie + Vector3.up * (Alto - Radio + 0.04f), Radio * 0.9f, Capas.Mapa);
        }

        public void Colocar(Transform inicio)
        {
            // Con el cuerpo encendido no se deja mover de golpe.
            cuerpo.enabled = false;
            transform.position = inicio.position + Vector3.up * 0.05f;
            cuerpo.enabled = true;
            (Giro, Altura, caida, marcha) = (inicio.eulerAngles.y, 0f, 0f, Vector3.zero);
            (Agachado, altoOjos, finSalto, ultimoSuelo) = (false, OjosDePie, 0f, Time.time);
            (Apuntando, enfoque, finAterrizaje) = (false, 0f, 0f);
            PonerAlto(Alto);
            SeguirConCamara(0f);
        }

        /// <param name="paso">Palanca, de -1 a 1.</param>
        /// <param name="giro">Grados que se movió la vista en este fotograma.</param>
        public void Mover(Vector2 paso, Vector2 giro)
        {
            var t = Mathf.Min(Time.deltaTime, 0.1f);
            Girar(giro);

            var rapidez = Velocidad * Mathf.Lerp(FrenoDeEspaldas, 1f, Mathf.InverseLerp(-0.2f, 0.7f, paso.y)) * (Agachado ? FrenoAgachado : 1f)
                * Mathf.Lerp(1f, FrenoAlApuntar, enfoque);
            enfoque = Mathf.MoveTowards(enfoque, Apuntando && !SinMira ? 1f : 0f, t / SegundosParaApuntar);
            // Arranca y frena en una décima, sin patinar. En el aire apenas se puede cambiar de rumbo.
            marcha = Vector3.MoveTowards(marcha, transform.rotation * new Vector3(paso.x, 0f, paso.y) * rapidez, t * (EnElAire ? 12f : 40f));
            Caer(t);
            altoOjos = Mathf.MoveTowards(altoOjos, Agachado ? OjosAgachado : OjosDePie, t * (OjosDePie - OjosAgachado) / SegundosParaAgacharse);
            SeguirConCamara(t);
        }

        void Caer(float t)
        {
            if (cuerpo.isGrounded && caida <= 0f)
            {
                if (EnElAire && caida < -3f)
                    (golpeAlCaer, finAterrizaje) = (Mathf.Clamp01(-caida / 9f), Time.time + SegundosDeAterrizaje);
                ultimoSuelo = Time.time;
            }
            if (Time.time < finSalto && !EnElAire)
                // Ya está en el aire: no vale volver a saltar hasta tocar el suelo.
                (caida, finSalto, ultimoSuelo) = (Impulso, 0f, float.MinValue);
            else
                caida = cuerpo.isGrounded && caida < 0f ? -2f : caida - Gravedad * t;
            // Los escalones se suben andando; en el aire no hay que trepar por las paredes.
            cuerpo.stepOffset = EnElAire ? 0.08f : 0.36f;
            var tocado = cuerpo.Move((marcha + Vector3.up * caida) * t);
            if (caida > 0f && (tocado & CollisionFlags.Above) != 0)
                caida = 0f;
        }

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
            lente.fieldOfView = desdeFuera ? Mathf.Lerp(AnguloTercera, AnguloTerceraMira, cerca) : Mathf.Lerp(AnguloPrimera, AnguloDeMira, cerca);
            if (!desdeFuera)
            {
                // Un leve vaivén al andar, que casi desaparece al apuntar.
                var rapidez = EnElAire ? 0f : marcha.magnitude / Velocidad;
                zancada += t * 10.5f * rapidez;
                var vaiven = new Vector3(Mathf.Sin(zancada * 0.5f) * 0.014f, Mathf.Abs(Mathf.Cos(zancada * 0.5f)) * 0.024f, 0f) * rapidez;
                // Las rodillas ceden al caer.
                var hundido = Mathf.Sin(Mathf.Clamp01((finAterrizaje - Time.time) / SegundosDeAterrizaje) * Mathf.PI) * HundeAlCaer * golpeAlCaer;
                camara.SetPositionAndRotation(Ojos + mira * (vaiven * (1f - 0.75f * cerca)) + Vector3.down * hundido, mira);
                return;
            }

            // Del cuello al hombro y de ahí hacia atrás, sin meterse en las paredes.
            var recto = Quaternion.Euler(0f, Giro, 0f);
            var centro = Ojos + Vector3.up * (Hombro.y - OjosDePie);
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
