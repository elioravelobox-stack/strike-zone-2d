using System;
using LightWars.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LightWars.Combate
{
    /// <summary>Mira, munición, marcador y botones de disparo y recarga.</summary>
    public sealed class HudCombate : MonoBehaviour
    {
        const float SegundosDeMarca = 0.12f;

        static readonly Color Acento = new(0.05f, 0.45f, 0.75f, 0.85f);
        static readonly Color EnLaMira = new(1f, 0.75f, 0.1f);
        static readonly Color Oscuro = new(0.1f, 0.13f, 0.19f, 0.8f);

        Font fuente;
        RectTransform zona;
        Text municion;
        Text nombreArma;
        Text ayuda;
        Text marcador;
        Image[] mira;
        BotonMantener gatillo;
        Text rival;
        Text diagnostico;
        float finMarca;
        bool hayRival;

        public Action AlRecargar { get; set; }
        public bool Disparando => gatillo.Pulsado;

        public void MarcarImpacto() => finMarca = Time.time + SegundosDeMarca;

        /// <summary>Marca la mira cuando hay un rival en ella. Null o "" si no hay ninguno.</summary>
        public void MostrarRival(string nombre)
        {
            hayRival = !string.IsNullOrEmpty(nombre);
            rival.text = nombre;
        }

        /// <summary>Datos de cámara y detector, solo mientras el juego está en pruebas.</summary>
        public void MostrarDiagnostico(string datos) => diagnostico.text = datos;

        public void MostrarArma(string nombre) => nombreArma.text = nombre;

        /// <summary>Consejo para el jugador en la parte alta. "" para quitarlo.</summary>
        public void MostrarAyuda(string texto) => ayuda.text = texto;

        public void Mostrar(int balas, int cargador, bool recargando, string puntos)
        {
            municion.text = recargando ? "Recargando..." : $"{balas} / {cargador}";
            marcador.text = puntos;
            var color = Time.time < finMarca ? Color.red : hayRival ? EnLaMira : Color.white;
            foreach (var trazo in mira)
                trazo.color = color;
        }

        void Awake()
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var lienzo = gameObject.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            gameObject.AddComponent<EscalaLienzo>();
            gameObject.AddComponent<GraphicRaycaster>();
            zona = ConstructorUI.Estirar(new GameObject("Zona", typeof(RectTransform)), transform);
            ConstructorUI.AjustarAZonaSegura(zona);

            var centro = new Vector2(0.5f, 0.5f);
            mira = new[]
            {
                Rectangulo("MiraIzquierda", centro, new Vector2(-34, 0), new Vector2(32, 5), Color.white),
                Rectangulo("MiraDerecha", centro, new Vector2(34, 0), new Vector2(32, 5), Color.white),
                Rectangulo("MiraArriba", centro, new Vector2(0, 34), new Vector2(5, 32), Color.white),
                Rectangulo("MiraAbajo", centro, new Vector2(0, -34), new Vector2(5, 32), Color.white),
                Rectangulo("MiraPunto", centro, Vector2.zero, new Vector2(6, 6), Color.white)
            };

            var abajoDerecha = new Vector2(1, 0);
            gatillo = Boton("DISPARAR", abajoDerecha, new Vector2(-190, 260), new Vector2(280, 280), Acento);
            var recarga = Boton("RECARGAR", abajoDerecha, new Vector2(-490, 190), new Vector2(240, 140), Oscuro);
            recarga.AlPulsar = () => AlRecargar?.Invoke();

            municion = Texto(Rectangulo("Municion", abajoDerecha, new Vector2(-190, 450), new Vector2(300, 70), Oscuro), "", 42);
            nombreArma = Texto(Rectangulo("NombreArma", abajoDerecha, new Vector2(-190, 512), new Vector2(300, 50), Oscuro), "", 32);
            ayuda = Texto(Rectangulo("Ayuda", centro, new Vector2(0, 420), new Vector2(980, 160), Color.clear), "", 38);
            rival = Texto(Rectangulo("Rival", centro, new Vector2(0, -90), new Vector2(500, 50), Color.clear), "", 34);
            rival.color = EnLaMira;
            diagnostico = Texto(Rectangulo("Diagnostico", new Vector2(0, 0), new Vector2(500, 30), new Vector2(960, 36), Color.clear), "", 24);
            diagnostico.alignment = TextAnchor.MiddleLeft;
            marcador = Texto(Rectangulo("Marcador", new Vector2(1, 1), new Vector2(-190, -150), new Vector2(300, 80), Oscuro), "", 42);
        }

        Image Rectangulo(string nombre, Vector2 ancla, Vector2 posicion, Vector2 tamano, Color color)
        {
            var imagen = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            var rect = imagen.rectTransform;
            // La mira va en el centro exacto de la pantalla, que es hacia donde apunta la cámara.
            rect.SetParent(ancla == new Vector2(0.5f, 0.5f) ? transform : zona, false);
            rect.anchorMin = rect.anchorMax = ancla;
            rect.anchoredPosition = posicion;
            rect.sizeDelta = tamano;
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen;
        }

        BotonMantener Boton(string texto, Vector2 ancla, Vector2 posicion, Vector2 tamano, Color color)
        {
            var imagen = Rectangulo(texto, ancla, posicion, tamano, color);
            imagen.raycastTarget = true;
            Texto(imagen, texto, 36);
            return imagen.gameObject.AddComponent<BotonMantener>();
        }

        Text Texto(Image fondo, string contenido, int tamano)
        {
            var texto = new GameObject("Texto", typeof(Text)).GetComponent<Text>();
            var rect = texto.rectTransform;
            rect.SetParent(fondo.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            texto.font = fuente;
            texto.fontSize = tamano;
            texto.fontStyle = FontStyle.Bold;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.color = Color.white;
            texto.text = contenido;
            texto.raycastTarget = false;
            return texto;
        }
    }

    /// <summary>Botón que informa si se mantiene pulsado, para el disparo continuo.</summary>
    public sealed class BotonMantener : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Pulsado { get; private set; }
        public Action AlPulsar { get; set; }

        public void OnPointerDown(PointerEventData datos)
        {
            Pulsado = true;
            AlPulsar?.Invoke();
        }

        public void OnPointerUp(PointerEventData datos) => Pulsado = false;

        void OnDisable() => Pulsado = false;
    }
}
