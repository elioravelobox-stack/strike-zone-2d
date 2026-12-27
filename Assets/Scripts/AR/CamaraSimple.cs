using LightWars.Vision;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightWars.AR
{
    /// <summary>
    /// Vista de cámara para teléfonos sin ARCore: muestra la cámara trasera de fondo y gira la escena
    /// con el sensor del teléfono o, si no tiene o no funciona, siguiendo el movimiento de la imagen.
    /// No detecta el suelo ni cuánto camina el jugador.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CamaraSimple : MonoBehaviour
    {
        static readonly int Ganancia = Shader.PropertyToID("_Ganancia");
        const float Suavizado = 20f;
        const float GradosPorPantalla = 90f;

        // Lo que abarca el lado largo de la pantalla, parecido a lo que abarca la cámara de un teléfono.
        const float CampoDelLadoLargo = 62f;

        Camera camara;
        RawImage fondo;
        Material aclarado;
        CamaraTrasera trasera;
        readonly ComprobadorSensor comprobador = new();
        readonly GiroPorImagen giro = new();
        readonly MovimientoImagen movimiento = new();
        float rumboSensor;
        bool seguirGiro;
        bool encendida;

        /// <summary>Qué cámara se usa, si llega luz y con qué se mide el giro, para diagnosticar fallos.</summary>
        public string Descripcion => !encendida ? "" : !seguirGiro ? trasera.Descripcion
            : trasera.Descripcion + (GiraConImagen ? " · guía imagen" : comprobador.Fiable == true ? " · guía sensor" : " · guía sensor?");

        /// <summary>Mensaje para el jugador mientras la cámara no dé imagen. "" si todo va bien.</summary>
        public string Aviso => encendida ? trasera.Aviso : "";

        /// <summary>True si el teléfono no tiene un sensor de giro que funcione y se usa la imagen.</summary>
        public bool GiraConImagen { get; private set; }

        /// <summary>Pasa al siguiente nivel de brillo. Devuelve lo que debe decir el botón.</summary>
        public string SubirBrillo()
        {
            trasera.Claridad.SubirNivel();
            return NivelDeBrillo;
        }

        public string NivelDeBrillo => trasera.Claridad.NombreNivel;

        void Awake()
        {
            camara = GetComponent<Camera>();
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = Color.black;
            camara.nearClipPlane = 0.05f;
            camara.farClipPlane = 100f;
            CrearFondo();
        }

        /// <summary>Devuelve false si el teléfono no tiene cámara trasera.</summary>
        /// <param name="seguirGiro">Si hay objetos en la escena que deben quedarse en su sitio al girar.</param>
        public bool Encender(bool seguirGiro)
        {
            Apagar();
            // Con más detalle se reconoce a un rival más lejos; para practicar solo haría ir más lento al teléfono.
            trasera = CamaraTrasera.Abrir(masDetalle: !seguirGiro);
            if (trasera == null)
                return false;

            fondo.texture = trasera.Textura;
            this.seguirGiro = seguirGiro;
            movimiento.Reiniciar();
            if (seguirGiro)
                EncenderSensores();
            else
                transform.localRotation = Quaternion.identity;
            encendida = true;
            return true;
        }

        void EncenderSensores()
        {
            if (AttitudeSensor.current != null)
                InputSystem.EnableDevice(AttitudeSensor.current);
            if (Accelerometer.current != null)
                InputSystem.EnableDevice(Accelerometer.current);
            GiraConImagen = AttitudeSensor.current == null || comprobador.Fiable == false;
            giro.Empezar(transform.localRotation);
        }

        public void Apagar()
        {
            if (!encendida)
                return;

            encendida = false;
            fondo.enabled = false;
            fondo.texture = null;
            trasera.Cerrar();
            if (AttitudeSensor.current != null)
                InputSystem.DisableDevice(AttitudeSensor.current);
            if (Accelerometer.current != null)
                InputSystem.DisableDevice(Accelerometer.current);
        }

        /// <summary>Copia el centro de lo que se ve, derecho y ampliado. Devuelve false si aún no hay imagen.</summary>
        public bool FotografiarCentro(Color32[] destino, float zoom)
        {
            if (!encendida || !trasera.Confirmada || !trasera.Leer(out var pixeles))
                return false;

            Recorte.CuadrarCentro(pixeles, trasera.Ancho, trasera.Alto, trasera.Giro,
                trasera.EspejoVertical, destino, DetectorPersonas.Lado, zoom, promediar: true);
            return true;
        }

        /// <summary>
        /// Cuánto se movió la imagen desde la última llamada, en partes del cuadrado central: positivo a la derecha
        /// o hacia arriba. Null si no se pudo saber.
        /// </summary>
        public Vector2? MedirMovimiento()
        {
            if (!encendida || !trasera.Confirmada || !trasera.Leer(out var pixeles))
                return null;
            return movimiento.Medir(pixeles, trasera.Ancho, trasera.Alto, trasera.Giro, trasera.EspejoVertical,
                out var avance) ? avance : null;
        }

        void OnApplicationPause(bool enPausa)
        {
            // Android suelta la cámara al salir de la app.
            if (!encendida)
                return;
            if (enPausa)
                trasera.Pausar();
            else
                trasera.Reanudar();
        }

        void Update()
        {
            if (!encendida)
                return;
            trasera.Vigilar();
            AjustarFondo();
            // En las partidas no hay objetos que mantener en su sitio: el sensor no hace falta.
            if (seguirGiro)
                Girar();
        }

        void Girar()
        {
            var rumboAnterior = giro.Rumbo;
            // Una vez comprobado el sensor ya no hace falta gastar batería en analizar la imagen.
            if (GiraConImagen || comprobador.Fiable == null)
                VerImagen();

            if (GiraConImagen)
            {
                GirarConImagen();
                return;
            }

            var destino = OrientacionUnity(AttitudeSensor.current.attitude.ReadValue());
            transform.localRotation = Quaternion.Slerp(transform.localRotation, destino,
                1f - Mathf.Exp(-Suavizado * Time.unscaledDeltaTime));
            ComprobarSensor(destino, giro.Rumbo - rumboAnterior);
        }

        void ComprobarSensor(Quaternion orientacion, float gradosImagen)
        {
            var frente = orientacion * Vector3.forward;
            var rumbo = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
            var gradosSensor = Mathf.DeltaAngle(rumboSensor, rumbo);
            comprobador.Anotar(gradosSensor, gradosImagen, Time.unscaledTime);
            var aceleracion = Accelerometer.current?.acceleration.ReadValue() ?? Vector3.zero;
            if (aceleracion.sqrMagnitude > 0.1f)
                comprobador.Comparar(GiroPorImagen.InclinacionDe(aceleracion.normalized), -Mathf.Asin(Mathf.Clamp(frente.y, -1f, 1f)) * Mathf.Rad2Deg,
                    gradosSensor, Time.unscaledDeltaTime);
            rumboSensor = rumbo;
            if (comprobador.Fiable != false)
                return;

            Debug.LogWarning("El sensor de giro no responde: se usa la imagen de la cámara.");
            GiraConImagen = true;
            giro.Empezar(transform.localRotation);
        }

        void GirarConImagen()
        {
            if (Accelerometer.current != null)
                giro.Inclinar(Accelerometer.current.acceleration.ReadValue(), Time.unscaledTime, Time.unscaledDeltaTime);

            giro.Arrastrar(Arrastre() * (GradosPorPantalla / Screen.height));
            transform.localRotation = giro.Orientacion;
        }

        // Píxeles que se arrastraron todos los dedos: con uno se dispara y con otro se puede apuntar.
        static Vector2 Arrastre()
        {
            if (Touchscreen.current == null)
                return Pointer.current != null && Pointer.current.press.isPressed ? Pointer.current.delta.ReadValue() : Vector2.zero;
            var suma = Vector2.zero;
            foreach (var dedo in Touchscreen.current.touches)
            {
                if (dedo.press.isPressed)
                    suma += dedo.delta.ReadValue();
            }
            return suma;
        }

        void VerImagen()
        {
            if (!trasera.HayNueva || !trasera.Leer(out var pixeles))
                return;

            // Parte de la altura de la pantalla que ocupa el cuadrado central de la cámara.
            var (pantalla, escala) = MedirFondo();
            var parte = Mathf.Min(trasera.Ancho, trasera.Alto) * escala / pantalla.y;
            var campo = 2f * Mathf.Tan(camara.fieldOfView * 0.5f * Mathf.Deg2Rad) * parte;
            giro.VerImagen(pixeles, trasera.Ancho, trasera.Alto, trasera.Giro,
                trasera.EspejoVertical, campo, Time.unscaledTime);
        }

        /// <summary>
        /// Android usa ejes diestros (x este, y norte, z arriba) y Unity zurdos (y arriba).
        /// El giro de 90° hace que la cámara trasera mire al frente con el teléfono en vertical.
        /// </summary>
        public static Quaternion OrientacionUnity(Quaternion android) =>
            Quaternion.Euler(90f, 0f, 0f) * new Quaternion(android.x, android.y, -android.z, -android.w);

        // La cámara entrega la imagen girada respecto a la pantalla. Se endereza y se
        // amplía hasta cubrirla entera, sin deformarla.
        void AjustarFondo()
        {
            AjustarCampo();
            fondo.texture = trasera.Textura;
            fondo.enabled = trasera.Ancho > 0;
            aclarado.SetFloat(Ganancia, trasera.Claridad.Ganancia);
            if (!fondo.enabled)
                return;

            var rect = fondo.rectTransform;
            rect.sizeDelta = new Vector2(trasera.Ancho, trasera.Alto) * MedirFondo().escala;
            rect.localRotation = Quaternion.Euler(0f, 0f, -trasera.Giro);
            fondo.uvRect = trasera.EspejoVertical ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);
        }

        // Con el teléfono de lado, el lado largo es el ancho: así la escena se mueve igual que el fondo.
        void AjustarCampo()
        {
            var largo = Mathf.Tan(CampoDelLadoLargo * 0.5f * Mathf.Deg2Rad);
            camara.fieldOfView = 2f * Mathf.Rad2Deg * Mathf.Atan(largo * Mathf.Min(1f, (float)Screen.height / Screen.width));
        }

        // Tamaño del lienzo y cuánto hay que ampliar la imagen para cubrirlo.
        (Vector2 pantalla, float escala) MedirFondo()
        {
            var deLado = trasera.Giro % 180 != 0;
            var ancho = deLado ? trasera.Alto : trasera.Ancho;
            var alto = deLado ? trasera.Ancho : trasera.Alto;
            var pantalla = ((RectTransform)fondo.transform.parent).rect.size;
            return (pantalla, Mathf.Max(pantalla.x / ancho, pantalla.y / alto));
        }

        void CrearFondo()
        {
            var lienzo = new GameObject("FondoCamara", typeof(Canvas)).GetComponent<Canvas>();
            lienzo.transform.SetParent(transform, false);
            lienzo.renderMode = RenderMode.ScreenSpaceCamera;
            lienzo.worldCamera = camara;
            // Al fondo de la escena, para que los objetos 3D queden delante.
            lienzo.planeDistance = camara.farClipPlane * 0.95f;

            fondo = new GameObject("Video", typeof(RawImage)).GetComponent<RawImage>();
            fondo.transform.SetParent(lienzo.transform, false);
            fondo.raycastTarget = false;
            fondo.material = aclarado = new Material(Resources.Load<Shader>("AclararCamara"));
            fondo.enabled = false;
        }
    }
}
