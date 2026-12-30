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
        public static readonly Color Tarjeta = new(0.06f, 0.07f, 0.08f, 0.74f);
        public static readonly Color Acento = new(0.98f, 0.74f, 0.16f, 0.96f);
        public static readonly Color Secundario = new(0.2f, 0.22f, 0.23f, 0.88f);
        public static readonly Color Apagado = new(0.76f, 0.77f, 0.74f);
        public static readonly Color Conectado = new(0.35f, 0.85f, 0.5f);
        /// <summary>La opción que está puesta, entre varias.</summary>
        public static readonly Color Elegida = new(0.62f, 0.45f, 0.08f, 0.95f);

        readonly Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly EjecutorUI ejecutor;

        public ConstructorUI(EjecutorUI ejecutor) => this.ejecutor = ejecutor;

        public static void AjustarAZonaSegura(RectTransform rect) => rect.gameObject.AddComponent<ZonaSegura>();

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
            // Los textos claros llevan sombra para leerse bien sobre el paisaje.
            if (color.grayscale > 0.4f)
            {
                var sombra = objeto.AddComponent<Shadow>();
                sombra.effectColor = new Color(0f, 0f, 0f, 0.85f);
                sombra.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return texto;
        }

        public InputField Campo(Transform padre, string pista, InputField.ContentType tipo)
        {
            var objeto = new GameObject(pista, typeof(Image), typeof(InputField), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            Imagenes.DarForma(objeto.GetComponent<Image>());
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

        /// <summary>Le da un ancho que no cambia con lo que lleve dentro, salvo que no quepa.</summary>
        public static void FijarAncho(GameObject objeto, float ancho)
        {
            var medidas = objeto.GetComponent<LayoutElement>();
            medidas.preferredWidth = ancho;
            medidas.flexibleWidth = 0;
        }

        /// <summary>Sin ancho, ocupa el que quede libre. Devuelve su texto, por si hay que cambiarlo.</summary>
        public Text Boton(Transform padre, string etiqueta, Color color, Func<Task> accion, float ancho = -1, float alto = 110)
        {
            var objeto = new GameObject(etiqueta, typeof(Image), typeof(Button), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            Imagenes.DarForma(objeto.GetComponent<Image>());
            objeto.GetComponent<Image>().color = color;
            var medidas = objeto.GetComponent<LayoutElement>();
            medidas.preferredHeight = alto;
            medidas.preferredWidth = ancho;
            medidas.flexibleWidth = ancho < 0 ? 1 : 0;

            // Letras oscuras sobre los botones claros.
            var texto = Texto(objeto.transform, etiqueta, 36, color.grayscale > 0.5f ? Fondo : Color.white, alto, FontStyle.Bold);
            texto.alignment = TextAnchor.MiddleCenter;
            Estirar(texto.gameObject, objeto.transform);

            objeto.GetComponent<Button>().onClick.AddListener(() => ejecutor.Ejecutar(accion));
            return texto;
        }

        /// <summary>Barra de 0 a 1 que se arrastra con el dedo.</summary>
        public Slider Deslizador(Transform padre, float valor, Action<float> alCambiar)
        {
            var barra = new GameObject("Barra", typeof(RectTransform), typeof(LayoutElement), typeof(Slider)).GetComponent<Slider>();
            barra.transform.SetParent(padre, false);
            var medidas = barra.GetComponent<LayoutElement>();
            (medidas.flexibleWidth, medidas.preferredHeight) = (1, 100);
            const float Bola = 62f;
            RectTransform Raya(string nombre, Transform dentro, Color color)
            {
                var raya = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
                (raya.color, raya.raycastTarget) = (color, false);
                return Estirar(raya.gameObject, dentro);
            }
            // La bola no se sale por los extremos.
            var recorrido = Estirar(new GameObject("Recorrido", typeof(RectTransform)), barra.transform);
            (recorrido.offsetMin, recorrido.offsetMax) = (new Vector2(Bola / 2f, 0f), new Vector2(-Bola / 2f, 0f));
            // Transparente, para poder tocar en cualquier parte y no solo en la bola.
            Raya("Toque", barra.transform, Color.clear).GetComponent<Image>().raycastTarget = true;
            var fondo = Raya("Fondo", recorrido, new Color(1f, 1f, 1f, 0.22f));
            (fondo.anchorMin, fondo.anchorMax, fondo.sizeDelta) = (new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 14f));
            var lleno = Raya("Lleno", fondo, Acento);
            // El sitio de la bola se estira con la fila; ella no, para que siga siendo redonda.
            var sitio = Estirar(new GameObject("Sitio", typeof(RectTransform)), recorrido);
            sitio.sizeDelta = new Vector2(Bola, 0f);
            var bola = Raya("Bola", sitio, Color.white);
            bola.GetComponent<Image>().sprite = Imagenes.Buscar("Iconos/circulo");
            (bola.anchorMin, bola.anchorMax, bola.sizeDelta) = (Vector2.one / 2f, Vector2.one / 2f, Vector2.one * Bola);
            (barra.fillRect, barra.handleRect) = (lleno, sitio);
            barra.targetGraphic = bola.GetComponent<Image>();
            barra.value = valor;
            barra.onValueChanged.AddListener(nuevo => alCambiar(nuevo));
            return barra;
        }

        /// <summary>Botón circular de "salir" en la esquina de arriba a la izquierda, sobre la cámara.</summary>
        public void BotonDeSalida(Transform zona, string etiqueta, Func<Task> accion)
        {
            var circulo = BotonRedondo.Crear(zona, etiqueta, "salir", 140f);
            var rect = circulo.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(40f, -36f);
            circulo.gameObject.AddComponent<Button>().onClick.AddListener(() => ejecutor.Ejecutar(accion));
        }

        /// <summary>Marca verde en la esquina de arriba a la derecha.</summary>
        /// <param name="bajar">Con 0 queda a caballo sobre el borde de arriba.</param>
        public static void Marca(Transform tarjeta, float lado, float bajar = 0f)
        {
            var marca = new GameObject("Listo", typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
            marca.GetComponent<LayoutElement>().ignoreLayout = true;
            marca.sprite = Imagenes.Buscar("Iconos/listo");
            marca.color = Conectado;
            marca.raycastTarget = false;
            marca.rectTransform.SetParent(tarjeta, false);
            marca.rectTransform.anchorMin = marca.rectTransform.anchorMax = new Vector2(1f, 1f);
            marca.rectTransform.sizeDelta = Vector2.one * lado;
            marca.rectTransform.anchoredPosition = new Vector2(-24f, 0f) - new Vector2(bajar * 0.3f, bajar);
        }

        /// <summary>Tarjeta con un nombre, un detalle y botones a la derecha. Devuelve su fondo.</summary>
        public Image Fila(Transform padre, string nombre, string detalle, Color colorDetalle,
            params (string texto, Color color, Func<Task> accion)[] botones)
        {
            var fila = Contenedor(padre, "Fila", vertical: false, alto: 130);
            var fondo = fila.AddComponent<Image>();
            Imagenes.DarForma(fondo);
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
