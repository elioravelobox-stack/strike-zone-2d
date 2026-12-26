using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace LightWars.AR
{
    /// <summary>
    /// Abre la vista de cámara. Usa ARCore en los teléfonos compatibles y,
    /// en los demás, la cámara normal con el sensor de giro (<see cref="CamaraSimple"/>).
    /// </summary>
    public sealed class VistaAR : MonoBehaviour
    {
        const float SegundosParaDecidir = 5f;

        [SerializeField] GameObject sesionAR;
        [SerializeField] GameObject origenAR;
        [SerializeField] CamaraSimple camaraSimple;

        bool? usaARCore;
        Combate.Combate combate;

        void Awake() => combate = gameObject.AddComponent<Combate.Combate>();

        /// <summary>Devuelve null si se abrió, o el mensaje para el jugador si no se pudo.</summary>
        public async Task<string> AbrirAsync()
        {
            if (!await PedirPermisoAsync())
                return "Da permiso a la cámara para usar la vista AR.";

            usaARCore ??= await ARCoreListoAsync();
            Debug.Log("Vista AR con " + (usaARCore.Value ? "ARCore" : "cámara y sensor de giro"));

            if (!usaARCore.Value && !camaraSimple.Encender())
                return "No se encontró la cámara trasera.";

            camaraSimple.gameObject.SetActive(!usaARCore.Value);
            sesionAR.SetActive(usaARCore.Value);
            origenAR.SetActive(usaARCore.Value);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Tocar la pantalla ahora dispara; colocar objetos queda apagado durante el combate.
            var colocador = origenAR.GetComponent<ColocarObjetoAR>();
            colocador.enabled = false;
            var camara = usaARCore.Value
                ? origenAR.GetComponentInChildren<Camera>()
                : camaraSimple.GetComponent<Camera>();
            combate.Iniciar(camara, colocador.objeto3DPrefab.GetComponent<MeshRenderer>().sharedMaterial);
            return null;
        }

        public void Cerrar()
        {
            combate.Detener();
            sesionAR.SetActive(false);
            origenAR.SetActive(false);
            camaraSimple.Apagar();
            camaraSimple.gameObject.SetActive(true);
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
        }

        Task<bool> ARCoreListoAsync()
        {
            var respuesta = new TaskCompletionSource<bool>();
            StartCoroutine(ComprobarARCore(respuesta));
            return respuesta.Task;
        }

        // Solo cuenta si ya está listo. No se pide instalarlo: en un teléfono no compatible,
        // Play Store lo rechaza, y la cámara simple funciona igual.
        IEnumerator ComprobarARCore(TaskCompletionSource<bool> respuesta)
        {
            StartCoroutine(ARSession.CheckAvailability());
            var limite = Time.unscaledTime + SegundosParaDecidir;
            while (ARSession.state is ARSessionState.None or ARSessionState.CheckingAvailability
                   && Time.unscaledTime < limite)
                yield return null;

            respuesta.SetResult(ARSession.state == ARSessionState.Ready);
        }

        static Task<bool> PedirPermisoAsync()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Permission.Camera))
                return Task.FromResult(true);

            var respuesta = new TaskCompletionSource<bool>();
            var avisos = new PermissionCallbacks();
            avisos.PermissionGranted += _ => respuesta.TrySetResult(true);
            avisos.PermissionDenied += _ => respuesta.TrySetResult(false);
            avisos.PermissionRequestDismissed += _ => respuesta.TrySetResult(false);
            Permission.RequestUserPermission(Permission.Camera, avisos);
            return respuesta.Task;
#else
            return Task.FromResult(true);
#endif
        }
    }
}
