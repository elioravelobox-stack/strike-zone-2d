using System.Collections.Generic;
using System.Linq;
using LightWars.Combate;
using LightWars.Mapas;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightWars.UI
{
    /// <summary>
    /// Un personaje en 3D que posa donde nadie lo ve y la cámara que lo pasa a una imagen, para enseñarlo en el menú con su arma y sus
    /// efectos en movimiento. Se guardan al dejar de usarse: volver a sacar el mismo no cuesta nada.
    /// </summary>
    public sealed class Maniqui : MonoBehaviour
    {
        /// <summary>Lo que abarca la imagen, en metros, y a qué altura empieza.</summary>
        public const float Alto = 2.26f, Ancho = 2.1f, Desde = -0.12f;
        const float Angulo = 18f;
        const float Separacion = 12f;
        const int GuardadosComoMucho = 6;
        // En una sala llena se turnan: cada uno se mueve algo menos fluido, y el teléfono no se calienta.
        const int PorCuadro = 3;
        const float GiroDelCuerpo = -20f;
        static readonly Vector3 Lejos = new(0f, -300f, 0f);

        static readonly List<Maniqui> todos = new();

        Camera camara;
        Muneco muneco;
        (string personaje, string arma, DatosCamuflaje camuflaje, Color? color) lleva;
        bool ocupado;

        public RenderTexture Imagen { get; private set; }

        /// <param name="lineas">Alto de la imagen, en píxeles.</param>
        public static Maniqui Tomar(DatosPersonaje personaje, DatosArma arma, DatosCamuflaje camuflaje, Color? color, int lineas)
        {
            var pedido = (personaje.Modelo, arma.Clave, camuflaje, color);
            var libres = todos.Where(m => !m.ocupado).ToArray();
            var uno = libres.FirstOrDefault(m => m.lleva == pedido) ?? libres.FirstOrDefault() ?? Nuevo();
            uno.ocupado = true;
            uno.gameObject.SetActive(true);
            uno.Ajustar(lineas);
            if (uno.muneco == null || uno.lleva != pedido)
            {
                if (uno.muneco != null)
                    Destroy(uno.muneco.gameObject);
                uno.muneco = Muneco.Crear(personaje.Modelo, arma, camuflaje, color, true);
                uno.muneco.transform.SetParent(uno.transform, false);
                uno.muneco.transform.localRotation = Quaternion.Euler(0f, GiroDelCuerpo, 0f);
                uno.muneco.Posar();
                uno.lleva = pedido;
            }
            uno.Tapado = false;
            uno.camara.enabled = true;
            return uno;
        }

        /// <summary>Si hay otra pantalla encima: no hace falta dibujarlo.</summary>
        public bool Tapado { get; set; }

        public void Soltar()
        {
            ocupado = false;
            gameObject.SetActive(false);
            if (todos.Count(m => !m.ocupado) > GuardadosComoMucho)
                Quitar();
        }

        /// <summary>Quita los que no se están viendo.</summary>
        public static void Vaciar()
        {
            foreach (var uno in todos.Where(m => !m.ocupado).ToArray())
                uno.Quitar();
        }

        void Quitar()
        {
            todos.Remove(this);
            Destroy(gameObject);
        }

        static Maniqui Nuevo()
        {
            var uno = new GameObject("Maniqui").AddComponent<Maniqui>();
            var hueco = 0;
            while (todos.Any(m => m.transform.position.x == hueco * Separacion))
                hueco++;
            uno.transform.position = Lejos + Vector3.right * (hueco * Separacion);
            todos.Add(uno);
            var camara = uno.camara = new GameObject("Camara").AddComponent<Camera>();
            camara.transform.SetParent(uno.transform, false);
            var distancia = Alto / 2f / Mathf.Tan(Angulo / 2f * Mathf.Deg2Rad);
            camara.transform.SetLocalPositionAndRotation(new Vector3(0f, Desde + Alto / 2f, distancia), Quaternion.Euler(0f, 180f, 0f));
            (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane) = (Angulo, distancia - 2f, distancia + 2f);
            (camara.clearFlags, camara.backgroundColor, camara.allowHDR, camara.depth) = (CameraClearFlags.SolidColor, Color.clear, false, -50f);
            var datos = camara.GetUniversalAdditionalCameraData();
            (datos.renderShadows, datos.renderPostProcessing) = (false, false);
            return uno;
        }

        void Ajustar(int lineas)
        {
            if (Imagen != null && Imagen.height == lineas)
                return;
            camara.targetTexture = null;
            if (Imagen != null)
                Imagen.Release();
            Destroy(Imagen);
            Imagen = new RenderTexture(Mathf.RoundToInt(lineas * Ancho / Alto), lineas, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Maniqui" };
            camara.targetTexture = Imagen;
        }

        void LateUpdate()
        {
            if (Tapado)
            {
                camara.enabled = false;
                return;
            }
            Mapa.AlumbrarMenu();
            var activos = todos.FindAll(m => m.ocupado && !m.Tapado);
            var turnos = Mathf.CeilToInt(activos.Count / (float)PorCuadro);
            camara.enabled = turnos <= 1 || (Time.frameCount + activos.IndexOf(this)) % turnos == 0;
        }

        void OnDestroy()
        {
            todos.Remove(this);
            if (Imagen != null)
                Imagen.Release();
            Destroy(Imagen);
        }
    }
}
