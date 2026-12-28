using System;
using System.Collections;
using System.Threading.Tasks;
using LightWars.Combate;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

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

        void Awake()
        {
            combate = gameObject.AddComponent<Combate.Combate>();
            combate.Diagnostico = () => camaraSimple.Descripcion;
            combate.AvisoDeCamara = () => camaraSimple.Aviso;
            combate.SinSensorDeGiro = () => usaARCore == false && camaraSimple.GiraConImagen;
        }

        /// <summary>Práctica con drones. Devuelve null si se abrió, o el mensaje para el jugador si no se pudo.</summary>
        public async Task<string> AbrirAsync(DatosArma arma, DatosCamuflaje camuflaje, DatosPersonaje personaje, Action alDerribar)
        {
            if (!await PermisoCamara.PedirAsync())
                return PermisoCamara.Aviso;

            usaARCore ??= await ARCoreListoAsync();
            Debug.Log("Vista AR con " + (usaARCore.Value ? "ARCore" : "cámara y sensor de giro"));

            if (!usaARCore.Value && !camaraSimple.Encender(seguirGiro: true))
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
            combate.Iniciar(camara, MaterialBase, arma, camuflaje, personaje, alDerribar);
            // ARCore ya ajusta la luz por su cuenta.
            if (!usaARCore.Value)
                combate.PonerBrillo(camaraSimple.NivelDeBrillo, camaraSimple.SubirBrillo);
            return null;
        }

        /// <summary>
        /// Cámara para una partida entre amigos. Usa siempre la cámara simple, igual en todos los teléfonos:
        /// a los rivales se les reconoce por la imagen, no por su posición.
        /// </summary>
        public async Task<string> AbrirPartidaAsync()
        {
            if (!await PermisoCamara.PedirAsync())
                return PermisoCamara.Aviso;
            // Al rival se le ve en la propia imagen: aquí no hay objetos que mantener en su sitio.
            if (!camaraSimple.Encender(seguirGiro: false))
                return "No se encontró la cámara trasera.";
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            return null;
        }

        public CamaraSimple CamaraPartida => camaraSimple;
        public Material MaterialBase =>
            origenAR.GetComponent<ColocarObjetoAR>().objeto3DPrefab.GetComponent<MeshRenderer>().sharedMaterial;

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
    }
}
