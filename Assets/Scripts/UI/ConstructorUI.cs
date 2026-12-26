using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>Crea los textos, campos y botones de la app con un mismo estilo.</summary>
    public sealed class ConstructorUI
    {
        public static readonly Color Fondo = new(0.05f, 0.07f, 0.11f);
        public static readonly Color Tarjeta = new(0.11f, 0.14f, 0.21f);
        public static readonly Color Acento = new(0.05f, 0.45f, 0.75f);
        public static readonly Color Secundario = new(0.24f, 0.28f, 0.37f);
        public static readonly Color Apagado = new(0.62f, 0.67f, 0.76f);
        public static readonly Color Conectado = new(0.35f, 0.85f, 0.5f);

        readonly Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly EjecutorUI ejecutor;

        public ConstructorUI(EjecutorUI ejecutor) => this.ejecutor = ejecutor;

        // Deja libres la cámara frontal y la barra de gestos.
        public static void AjustarAZonaSegura(RectTransform rect)
        {
            var segura = Screen.safeArea;
            rect.anchorMin = new Vector2(segura.xMin / Screen.width, segura.yMin / Screen.height);
            rect.anchorMax = new Vector2(segura.xMax / Screen.width, segura.yMax / Screen.height);
        }

        public static RectTransform Estirar(GameObject objeto, Transform padre)
        {
            objeto.transform.SetParent(padre, false);
            var rect = (RectTransform)objeto.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static GameObject Contenedor(Transform padre, string nombre, bool vertical, float alto = -1)
        {
            var objeto = new GameObject(nombre, typeof(RectTransform), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<LayoutElement>().preferredHeight = alto;

            HorizontalOrVerticalLayoutGroup grupo = vertical
                ? objeto.AddComponent<VerticalLayoutGroup>()
                : objeto.AddComponent<HorizontalLayoutGroup>();
            grupo.spacing = 20;
            grupo.childControlWidth = grupo.childControlHeight = true;
            grupo.childForceExpandWidth = vertical;
            grupo.childForceExpandHeight = false;
            grupo.childAlignment = vertical ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            return objeto;
        }

        public static Transform ListaDesplazable(Transform padre)
        {
            var marco = new GameObject("Lista", typeof(RectTransform), typeof(Image), typeof(RectMask2D),
                typeof(ScrollRect), typeof(LayoutElement));
            marco.transform.SetParent(padre, false);
            marco.GetComponent<Image>().color = Color.clear;
            marco.GetComponent<LayoutElement>().flexibleHeight = 1;

            var contenido = Contenedor(marco.transform, "Contenido", vertical: true);
            contenido.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = (RectTransform)contenido.transform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = Vector2.zero;

            var scroll = marco.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.content = rect;
            return contenido.transform;
        }

        public Text Texto(Transform padre, string contenido, int tamano, Color color, float alto,
            FontStyle estilo = FontStyle.Normal)
        {
            var objeto = new GameObject("Texto", typeof(Text), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<LayoutElement>().preferredHeight = alto;
            var texto = objeto.GetComponent<Text>();
            texto.font = fuente;
            texto.text = contenido;
            texto.fontSize = tamano;
            texto.fontStyle = estilo;
            texto.color = color;
            texto.alignment = TextAnchor.MiddleLeft;
            texto.supportRichText = false;
            texto.raycastTarget = false;
            return texto;
        }

        public InputField Campo(Transform padre, string pista, InputField.ContentType tipo)
        {
            var objeto = new GameObject(pista, typeof(Image), typeof(InputField), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<Image>().color = Tarjeta;
            objeto.GetComponent<LayoutElement>().preferredHeight = 110;

            var texto = Texto(objeto.transform, "", 40, Color.white, 110);
            var ejemplo = Texto(objeto.transform, pista, 40, Apagado, 110);
            foreach (var t in new[] { texto, ejemplo })
            {
                var rect = Estirar(t.gameObject, objeto.transform);
                rect.offsetMin = new Vector2(28, 0);
                rect.offsetMax = new Vector2(-28, 0);
            }

            var campo = objeto.GetComponent<InputField>();
            campo.textComponent = texto;
            campo.placeholder = ejemplo;
            campo.contentType = tipo;
            return campo;
        }

        /// <summary>Sin ancho, ocupa el que quede libre. Devuelve su texto, por si hay que cambiarlo.</summary>
        public Text Boton(Transform padre, string etiqueta, Color color, Func<Task> accion, float ancho = -1, float alto = 110)
        {
            var objeto = new GameObject(etiqueta, typeof(Image), typeof(Button), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<Image>().color = color;
            var medidas = objeto.GetComponent<LayoutElement>();
            medidas.preferredHeight = alto;
            medidas.preferredWidth = ancho;
            medidas.flexibleWidth = ancho < 0 ? 1 : 0;

            var texto = Texto(objeto.transform, etiqueta, 36, Color.white, alto, FontStyle.Bold);
            texto.alignment = TextAnchor.MiddleCenter;
            Estirar(texto.gameObject, objeto.transform);

            objeto.GetComponent<Button>().onClick.AddListener(() => ejecutor.Ejecutar(accion));
            return texto;
        }

        /// <summary>Tarjeta con un nombre, un detalle y botones a la derecha. Devuelve su fondo.</summary>
        public Image Fila(Transform padre, string nombre, string detalle, Color colorDetalle,
            params (string texto, Color color, Func<Task> accion)[] botones)
        {
            var fila = Contenedor(padre, "Fila", vertical: false, alto: 130);
            var fondo = fila.AddComponent<Image>();
            fondo.color = Tarjeta;
            fila.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(28, 20, 15, 15);

            var textos = Contenedor(fila.transform, "Textos", vertical: true, alto: 100);
            textos.GetComponent<LayoutElement>().flexibleWidth = 1;
            var columna = textos.GetComponent<VerticalLayoutGroup>();
            columna.spacing = 0;
            columna.childAlignment = TextAnchor.MiddleLeft;
            Texto(textos.transform, nombre, 38, Color.white, 52);
            if (detalle != "")
                Texto(textos.transform, detalle, 28, colorDetalle, 40);

            foreach (var (texto, color, accion) in botones)
                Boton(fila.transform, texto, color, accion, ancho: 210, alto: 100);
            return fondo;
        }
    }
}
