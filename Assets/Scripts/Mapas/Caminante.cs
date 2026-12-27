using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Cuerpo de quien juega: camina, choca con el mapa, sube escaleras y lleva la cámara en primera o tercera persona.</summary>
    public sealed class Caminante : MonoBehaviour
    {
        public const float Alto = 1.8f;
        public const float Radio = 0.34f;
        const float AltoOjos = 1.62f;
        const float Velocidad = 4.4f;
        // De lado y hacia atrás se va algo más despacio.
        const float FrenoDeEspaldas = 0.8f;
        const float Gravedad = 20f;
        const float Tope = 75f;
        const float AnguloPrimera = 62f;
        const float AnguloTercera = 55f;
        // Detrás del hombro derecho.
        static readonly Vector3 Hombro = new(0.62f, 1.68f, 0f);
        const float Distancia = 2.7f;

        CharacterController cuerpo;
        Transform camara;
        Camera lente;
        Vector3 marcha;
        float caida;
        float lejos;
        float zancada;
        bool terceraPersona;

        public float Giro { get; private set; }
        public float Altura { get; private set; }
        /// <summary>En metros por segundo, sin contar las caídas.</summary>
        public Vector3 Marcha => marcha;
        public Vector3 Ojos => transform.position + Vector3.up * AltoOjos;

        public bool TerceraPersona
        {
            get => terceraPersona;
            set
            {
                terceraPersona = value;
                lente.fieldOfView = value ? AnguloTercera : AnguloPrimera;
                SeguirConCamara(0f);
            }
        }

        public static Caminante Crear(Camera lente)
        {
            var caminante = new GameObject("Caminante") { layer = Capas.NumeroJugadores }.AddComponent<Caminante>();
            caminante.lente = lente;
            caminante.camara = lente.transform;
            var cuerpo = caminante.cuerpo = caminante.gameObject.AddComponent<CharacterController>();
            cuerpo.height = Alto;
            cuerpo.radius = Radio;
            cuerpo.center = Vector3.up * (Alto / 2f + 0.02f);
            cuerpo.stepOffset = 0.36f;
            cuerpo.slopeLimit = 48f;
            cuerpo.skinWidth = 0.03f;
            // Los jugadores se atraviesan: así nadie queda atascado ni tapa una puerta.
            Physics.IgnoreLayerCollision(Capas.NumeroJugadores, Capas.NumeroJugadores);
            return caminante;
        }

        public void Colocar(Transform inicio)
        {
            // Con el cuerpo encendido no se deja mover de golpe.
            cuerpo.enabled = false;
            transform.position = inicio.position + Vector3.up * 0.05f;
            cuerpo.enabled = true;
            (Giro, Altura, caida, marcha) = (inicio.eulerAngles.y, 0f, 0f, Vector3.zero);
            SeguirConCamara(0f);
        }

        /// <param name="paso">Palanca, de -1 a 1.</param>
        /// <param name="giro">Grados que se movió la vista en este fotograma.</param>
        public void Mover(Vector2 paso, Vector2 giro)
        {
            var t = Mathf.Min(Time.deltaTime, 0.1f);
            Girar(giro);

            var rapidez = Velocidad * Mathf.Lerp(FrenoDeEspaldas, 1f, Mathf.InverseLerp(-0.2f, 0.7f, paso.y));
            // Arranca y frena en una décima, sin patinar.
            marcha = Vector3.MoveTowards(marcha, transform.rotation * new Vector3(paso.x, 0f, paso.y) * rapidez, t * 40f);
            caida = cuerpo.isGrounded && caida < 0f ? -2f : caida - Gravedad * t;
            cuerpo.Move((marcha + Vector3.up * caida) * t);
            SeguirConCamara(t);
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
            if (!terceraPersona)
            {
                // Un leve vaivén al andar.
                var rapidez = marcha.magnitude / Velocidad;
                zancada += t * 10.5f * rapidez;
                var vaiven = new Vector3(Mathf.Sin(zancada * 0.5f) * 0.014f, Mathf.Abs(Mathf.Cos(zancada * 0.5f)) * 0.024f, 0f) * rapidez;
                camara.SetPositionAndRotation(Ojos + mira * vaiven, mira);
                return;
            }

            // Del cuello al hombro y de ahí hacia atrás, sin meterse en las paredes.
            var recto = Quaternion.Euler(0f, Giro, 0f);
            var centro = transform.position + Vector3.up * Hombro.y;
            var lado = recto * Vector3.right;
            var aparte = Physics.SphereCast(centro, 0.16f, lado, out var pared, Hombro.x, Capas.Mapa) ? pared.distance : Hombro.x;
            var hombro = centro + lado * aparte;
            var atras = mira * Vector3.back;
            var libre = Physics.SphereCast(hombro, 0.18f, atras, out pared, Distancia, Capas.Mapa) ? pared.distance : Distancia;
            // Al chocar se acerca de golpe; al quedar libre se aleja despacio.
            lejos = t == 0f ? libre : Mathf.Min(libre, lejos + t * 5f);
            camara.SetPositionAndRotation(hombro + atras * lejos, mira);
        }
    }
}
