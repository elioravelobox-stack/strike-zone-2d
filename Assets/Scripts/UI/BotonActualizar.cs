using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>
    /// Botón flotante que aparece en los menús cuando hay una versión nueva. La descarga sin salir de la app y
    /// abre el instalador de Android, que pide permiso al jugador y solo acepta un APK con la misma firma.
    /// </summary>
    public sealed class BotonActualizar : MonoBehaviour
    {
        /// <summary>Lo escribe Herramientas/publicar.sh en cada versión.</summary>
        const string UrlVersion =
            "https://raw.githubusercontent.com/elioravelobox-stack/strike-zone-2d/apk/version.json";
        const float SegundosEntreConsultas = 600f;

        [Serializable]
        sealed class VersionPublicada
        {
            public string version;
            public string apk;
            public long bytes;
        }

        Func<bool> enLobby;
        GameObject lienzo;
        Text etiqueta;
        VersionPublicada nueva;
        UnityWebRequest descarga;
        float proximaConsulta;

        static string Carpeta => Path.Combine(Application.temporaryCachePath, "actualizacion");

        /// <param name="enLobby">Dice si ahora se ven los menús, y no la cámara.</param>
        public void Iniciar(ConstructorUI ui, Func<bool> enLobby)
        {
            this.enLobby = enLobby;
            CrearBoton(ui);
        }

        void Update()
        {
            var visible = enLobby();
            lienzo.SetActive(visible && nueva != null);
            if (descarga != null)
                etiqueta.text = $"Descargando {Mathf.FloorToInt(descarga.downloadProgress * 100f)} %";
            else if (visible && nueva == null && Time.unscaledTime >= proximaConsulta)
                Consultar();
        }

        // Si falla no se avisa: sin conexión el juego ya muestra sus propios errores, y se repite más tarde.
        async void Consultar()
        {
            proximaConsulta = Time.unscaledTime + SegundosEntreConsultas;
            using var peticion = UnityWebRequest.Get(UrlVersion);
            peticion.timeout = 15;
            await peticion.SendWebRequest();
            if (this == null || peticion.result != UnityWebRequest.Result.Success)
                return;

            var publicada = JsonUtility.FromJson<VersionPublicada>(peticion.downloadHandler.text);
            if (new Version(publicada.version) > new Version(Application.version))
            {
                nueva = publicada;
                etiqueta.text = "Actualizar a " + nueva.version;
            }
            else if (Directory.Exists(Carpeta))
            {
                // Ya está al día: el APK con el que se actualizó sobra.
                Directory.Delete(Carpeta, true);
            }
        }

        async void Actualizar()
        {
            if (descarga != null)
                return;

            var ruta = Path.Combine(Carpeta, $"JuegoAR-{nueva.version}.apk");
            try
            {
                if (!EstaCompleto(ruta))
                    await DescargarAsync(ruta);
                if (this == null)
                    return;
                etiqueta.text = "Instalar " + nueva.version;
                AbrirInstalador(ruta);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                    etiqueta.text = "Falló: reintentar";
            }
        }

        async Task DescargarAsync(string ruta)
        {
            Directory.CreateDirectory(Carpeta);
            var suspension = Screen.sleepTimeout;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            using var peticion = new UnityWebRequest(nueva.apk, UnityWebRequest.kHttpVerbGET,
                new DownloadHandlerFile(ruta) { removeFileOnAbort = true }, null);
            descarga = peticion;
            try
            {
                await peticion.SendWebRequest();
                if (peticion.result != UnityWebRequest.Result.Success)
                    throw new IOException("No se pudo descargar la versión nueva: " + peticion.error);
            }
            finally
            {
                descarga = null;
                Screen.sleepTimeout = suspension;
            }
            if (!EstaCompleto(ruta))
                throw new IOException("La descarga llegó incompleta.");
        }

        bool EstaCompleto(string ruta)
        {
            var archivo = new FileInfo(ruta);
            return archivo.Exists && archivo.Length == nueva.bytes;
        }

        static void AbrirInstalador(string ruta)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            const int permitirLectura = 1; // Intent.FLAG_GRANT_READ_URI_PERMISSION
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var actividad = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var archivo = new AndroidJavaObject("java.io.File", ruta);
            using var proveedor = new AndroidJavaClass("androidx.core.content.FileProvider");
            // La autoridad y las carpetas permitidas están en Plugins/Android/Actualizador.androidlib.
            using var uri = proveedor.CallStatic<AndroidJavaObject>("getUriForFile", actividad,
                Application.identifier + ".actualizador", archivo);
            using var intento = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
            intento.Call<AndroidJavaObject>("setDataAndType", uri, "application/vnd.android.package-archive").Dispose();
            intento.Call<AndroidJavaObject>("addFlags", permitirLectura).Dispose();
            actividad.Call("startActivity", intento);
#else
            Debug.Log("Aquí se abriría el instalador de Android con " + ruta);
#endif
        }

        // Tiene su propio lienzo para flotar sobre cualquier menú y seguir activo mientras otra acción espera a la red.
        void CrearBoton(ConstructorUI ui)
        {
            lienzo = new GameObject("Actualizar", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            lienzo.transform.SetParent(transform, false);
            var capa = lienzo.GetComponent<Canvas>();
            capa.renderMode = RenderMode.ScreenSpaceOverlay;
            capa.sortingOrder = 50;
            var escala = lienzo.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1080, 1920);

            var zona = new GameObject("Zona", typeof(RectTransform));
            ConstructorUI.AjustarAZonaSegura(ConstructorUI.Estirar(zona, lienzo.transform));

            var fondo = new GameObject("Boton", typeof(Image), typeof(Button), typeof(Shadow));
            fondo.transform.SetParent(zona.transform, false);
            fondo.GetComponent<Image>().color = new Color(0.1f, 0.6f, 0.3f);
            fondo.GetComponent<Button>().onClick.AddListener(Actualizar);
            fondo.GetComponent<Shadow>().effectDistance = new Vector2(6f, -6f);
            var rect = (RectTransform)fondo.transform;
            // Encima de los botones de abajo del menú.
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-50f, 480f);
            rect.sizeDelta = new Vector2(460f, 130f);

            etiqueta = ui.Texto(fondo.transform, "", 40, Color.white, 130, FontStyle.Bold);
            etiqueta.alignment = TextAnchor.MiddleCenter;
            ConstructorUI.Estirar(etiqueta.gameObject, fondo.transform);
            lienzo.SetActive(false);
        }
    }
}
