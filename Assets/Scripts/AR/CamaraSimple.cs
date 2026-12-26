using LightWars.Vision;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightWars.AR
{
    /// <summary>
    /// Vista de cámara para teléfonos sin ARCore: muestra la cámara trasera de fondo y gira
    /// la escena con el sensor del teléfono. No detecta el suelo ni cuánto camina el jugador.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CamaraSimple : MonoBehaviour
    {
        const float Suavizado = 20f;
        const float GradosPorPantalla = 90f;

        Camera camara;
        RawImage fondo;
        CamaraTrasera trasera;
        Vector2 giroManual;
        bool encendida;

        /// <summary>Qué cámara se usa y si llega luz, para diagnosticar fallos.</summary>
        public string Descripcion => encendida ? trasera.Descripcion : "";

        void Awake()
        {
            camara = GetComponent<Camera>();
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = Color.black;
            camara.fieldOfView = 62f;
            camara.nearClipPlane = 0.05f;
            camara.farClipPlane = 100f;
            CrearFondo();
        }

        /// <summary>Devuelve false si el teléfono no tiene cámara trasera.</summary>
        public bool Encender()
        {
            Apagar();
            trasera = CamaraTrasera.Abrir();
            if (trasera == null)
                return false;

            fondo.texture = trasera.Video;
            if (AttitudeSensor.current != null)
                InputSystem.EnableDevice(AttitudeSensor.current);
            encendida = true;
            return true;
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
        }

        /// <summary>Copia el cuadrado central de lo que se ve, derecho. Devuelve false si aún no hay imagen.</summary>
        public bool FotografiarCentro(Color32[] destino)
        {
            if (!encendida || !trasera.Leer(out var pixeles))
                return false;

            var video = trasera.Video;
            Recorte.CuadrarCentro(pixeles, video.width, video.height, video.videoRotationAngle,
                video.videoVerticallyMirrored, destino, DetectorPersonas.Lado);
            return true;
        }

        void OnApplicationPause(bool enPausa)
        {
            // Android suelta la cámara al salir de la app.
            if (!enPausa && encendida)
                trasera.Reanudar();
        }

        void Update()
        {
            if (!encendida)
                return;
            Girar();
            if (trasera.Vigilar())
                fondo.texture = trasera.Video;
            AjustarFondo();
        }

        void Girar()
        {
            var sensor = AttitudeSensor.current;
            if (sensor != null)
            {
                var destino = OrientacionUnity(sensor.attitude.ReadValue());
                transform.localRotation = Quaternion.Slerp(transform.localRotation, destino,
                    1f - Mathf.Exp(-Suavizado * Time.unscaledDeltaTime));
                return;
            }

            // Sin sensor de giro se mira alrededor arrastrando el dedo.
            var puntero = Pointer.current;
            if (puntero == null || !puntero.press.isPressed)
                return;
            giroManual += puntero.delta.ReadValue() * (GradosPorPantalla / Screen.height);
            giroManual.y = Mathf.Clamp(giroManual.y, -85f, 85f);
            transform.localRotation = Quaternion.Euler(giroManual.y, -giroManual.x, 0f);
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
            var video = trasera.Video;
            fondo.enabled = video.width >= 100;
            if (!fondo.enabled)
                return;

            var giro = video.videoRotationAngle;
            var deLado = giro % 180 != 0;
            var tamano = new Vector2(video.width, video.height);
            var visible = deLado ? new Vector2(tamano.y, tamano.x) : tamano;
            var pantalla = ((RectTransform)fondo.transform.parent).rect.size;

            var rect = fondo.rectTransform;
            rect.sizeDelta = tamano * Mathf.Max(pantalla.x / visible.x, pantalla.y / visible.y);
            rect.localRotation = Quaternion.Euler(0f, 0f, -giro);
            fondo.uvRect = video.videoVerticallyMirrored ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);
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
            fondo.enabled = false;
        }
    }
}
