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
        const float DistanciaObjeto = 2f;
        const float Suavizado = 20f;
        const float GradosPorPantalla = 90f;

        Camera camara;
        RawImage fondo;
        WebCamTexture video;
        GameObject prefab;
        GameObject objeto;
        Vector2 giroManual;
        bool encendida;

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
        public bool Encender(GameObject prefabObjeto)
        {
            video = AbrirCamaraTrasera();
            if (video == null)
                return false;

            prefab = prefabObjeto;
            fondo.texture = video;
            video.Play();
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
            video.Stop();
            Destroy(video);
            if (AttitudeSensor.current != null)
                InputSystem.DisableDevice(AttitudeSensor.current);
            if (objeto != null)
                Destroy(objeto);
        }

        void OnApplicationPause(bool enPausa)
        {
            // Android suelta la cámara al salir de la app.
            if (!enPausa && encendida)
                video.Play();
        }

        void Update()
        {
            if (!encendida)
                return;
            Girar();
            AjustarFondo();
            ColocarObjeto();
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
            // Hasta el primer fotograma, Unity informa un tamaño provisional de 16x16.
            if (video.width < 100)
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
            fondo.enabled = true;
        }

        void ColocarObjeto()
        {
            var puntero = Pointer.current;
            if (puntero == null || !puntero.press.wasPressedThisFrame)
                return;
            var posicion = puntero.position.ReadValue();
            if (ColocarObjetoAR.TocaInterfaz(posicion))
                return;

            var punto = camara.ScreenPointToRay(posicion).GetPoint(DistanciaObjeto);
            if (objeto == null)
                objeto = Instantiate(prefab, punto, Quaternion.identity);
            else
                objeto.transform.position = punto;
        }

        static WebCamTexture AbrirCamaraTrasera()
        {
            foreach (var dispositivo in WebCamTexture.devices)
            {
                if (!dispositivo.isFrontFacing)
                    return new WebCamTexture(dispositivo.name, 1280, 720, 30);
            }
            return null;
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
