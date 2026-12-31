using System;
using LightWars.Combate;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>
    /// Las dos armas de la partida: arriba, en grande, la que lleva en la mano y las flechas para cambiarla; debajo, la que tomó del piso y las
    /// balas que le quedan. Al tocarla se cambia de una a otra.
    /// </summary>
    public sealed class TarjetaArmas : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public const float Ancho = 300f;
        const float Alto = 168f;
        static readonly Color Clara = new(0.86f, 0.88f, 0.87f, 0.62f);
        static readonly Color ClaraTocada = new(1f, 0.78f, 0.32f, 0.8f);
        static readonly Color Oscura = new(0.03f, 0.04f, 0.05f, 0.42f);
        static readonly Color Tinta = new(0.05f, 0.06f, 0.07f, 0.92f);
        static readonly Color SinArma = new(1f, 1f, 1f, 0.45f);

        Image grande, silueta, flechas, pequena, otra;
        Text balas;
        Action alCambiar;
        float finTocada;

        public static TarjetaArmas Crear(Transform padre, PiezaMando sitio, Action alCambiar)
        {
            var rect = Muestra(padre);
            sitio.Colocar(rect);
            Ajustar(rect, sitio.tamano);
            var tarjeta = rect.GetComponent<TarjetaArmas>();
            tarjeta.alCambiar = alCambiar;
            return tarjeta;
        }

        /// <summary>La tarjeta suelta, con dos armas de ejemplo. Es la que se arrastra en Ajustes.</summary>
        public static RectTransform Muestra(Transform padre)
        {
            var fondo = new GameObject("Armas", typeof(Image)).GetComponent<Image>();
            fondo.transform.SetParent(padre, false);
            // Transparente, pero recibe el toque en toda la tarjeta.
            fondo.color = Color.clear;
            var tarjeta = fondo.gameObject.AddComponent<TarjetaArmas>();
            tarjeta.Construir();
            tarjeta.Mostrar(CatalogoArmas.Todas[0], CatalogoArmas.Todas[1], CatalogoArmas.Todas[1].Cargador);
            return fondo.rectTransform;
        }

        /// <summary>Se dibuja siempre a la misma medida y se agranda entera.</summary>
        public static void Ajustar(RectTransform rect, float ancho)
        {
            rect.sizeDelta = new Vector2(ancho, ancho * Alto / Ancho);
            var dentro = (RectTransform)rect.Find("Dentro");
            dentro.localScale = Vector3.one * (ancho / Ancho);
        }

        /// <param name="segunda">Null si solo lleva una.</param>
        public void Mostrar(DatosArma enMano, DatosArma segunda, int balasDeSegunda)
        {
            silueta.sprite = Silueta(enMano);
            otra.enabled = segunda != null;
            if (segunda != null)
                otra.sprite = Silueta(segunda);
            balas.text = segunda == null ? "Pasa sobre un arma" : balasDeSegunda.ToString();
            balas.fontSize = segunda == null ? 20 : 32;
            balas.alignment = segunda == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
            balas.color = segunda == null ? SinArma : Color.white;
            flechas.color = segunda == null ? new Color(Tinta.r, Tinta.g, Tinta.b, 0.25f) : Tinta;
        }

        static Sprite Silueta(DatosArma arma) => Imagenes.Buscar("Siluetas/" + arma.Clave);

        void Construir()
        {
            var dentro = new GameObject("Dentro", typeof(RectTransform)).GetComponent<RectTransform>();
            dentro.SetParent(transform, false);
            dentro.sizeDelta = new Vector2(Ancho, Alto);
            grande = Pieza(dentro, "Grande", Clara, new Vector2(0f, 32f), new Vector2(Ancho, 104f));
            Imagenes.DarForma(grande);
            silueta = Pieza(grande.transform, "Silueta", Tinta, new Vector2(-28f, 0f), new Vector2(212f, 88f));
            silueta.preserveAspect = true;
            flechas = Pieza(grande.transform, "Flechas", Tinta, new Vector2(112f, 0f), Vector2.one * 58f);
            flechas.sprite = Imagenes.Buscar("Iconos/cambiar");
            pequena = Pieza(dentro, "Pequena", Oscura, new Vector2(-32f, -54f), new Vector2(Ancho - 64f, 58f));
            Imagenes.DarForma(pequena);
            otra = Pieza(pequena.transform, "Silueta", new Color(1f, 1f, 1f, 0.9f), new Vector2(-36f, 0f), new Vector2(130f, 48f));
            otra.preserveAspect = true;
            balas = new GameObject("Balas", typeof(Text)).GetComponent<Text>();
            var rect = ConstructorUI.Estirar(balas.gameObject, pequena.transform);
            (rect.offsetMin, rect.offsetMax) = (new Vector2(14f, 0f), new Vector2(-18f, 0f));
            (balas.font, balas.fontStyle, balas.raycastTarget) = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), FontStyle.Bold, false);
        }

        static Image Pieza(Transform padre, string nombre, Color color, Vector2 donde, Vector2 tamano)
        {
            var pieza = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            pieza.rectTransform.SetParent(padre, false);
            (pieza.rectTransform.anchoredPosition, pieza.rectTransform.sizeDelta) = (donde, tamano);
            (pieza.color, pieza.raycastTarget) = (color, false);
            return pieza;
        }

        public void OnPointerDown(PointerEventData datos)
        {
            if (alCambiar == null)
                return;
            finTocada = Time.unscaledTime + 0.15f;
            alCambiar();
        }

        // Hace falta para que el toque no pase a la zona de mirar.
        public void OnPointerUp(PointerEventData datos) { }

        void Update() => grande.color = Time.unscaledTime < finTocada ? ClaraTocada : Clara;
    }
}
