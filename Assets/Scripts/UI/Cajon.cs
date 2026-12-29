using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Hoja que entra desde el borde izquierdo por encima de la pantalla. Tocando fuera de ella se cierra.</summary>
    public sealed class Cajon : MonoBehaviour
    {
        const float SegundosDeEntrada = 0.18f;
        // Lo que se alarga por la izquierda, para tapar también la zona de la cámara del teléfono.
        const float Sobra = 300f;

        RectTransform hoja;
        CanvasGroup sombra;

        /// <summary>Donde va lo que se quiera enseñar, en columna.</summary>
        public Transform Contenido => hoja;
        public bool Abierto => gameObject.activeSelf;

        public static Cajon Crear(Transform padre, string nombre, float ancho)
        {
            var cajon = new GameObject(nombre, typeof(RectTransform)).AddComponent<Cajon>();
            Estirar(cajon.gameObject, padre);

            var fuera = new GameObject("Fuera", typeof(Image), typeof(CanvasGroup), typeof(Button));
            Estirar(fuera, cajon.transform);
            fuera.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            fuera.GetComponent<Button>().transition = Selectable.Transition.None;
            fuera.GetComponent<Button>().onClick.AddListener(cajon.Cerrar);
            cajon.sombra = fuera.GetComponent<CanvasGroup>();

            var zona = Estirar(new GameObject("Zona", typeof(RectTransform)), cajon.transform);
            AjustarAZonaSegura(zona);
            cajon.hoja = (RectTransform)Contenedor(zona, "Hoja", vertical: true).transform;
            (cajon.hoja.anchorMin, cajon.hoja.anchorMax) = (Vector2.zero, new Vector2(0f, 1f));
            cajon.hoja.pivot = new Vector2(0f, 0.5f);
            cajon.hoja.sizeDelta = new Vector2(ancho, 0f);
            var grupo = cajon.hoja.GetComponent<VerticalLayoutGroup>();
            (grupo.padding, grupo.spacing) = (new RectOffset(44, 36, 36, 30), 16);

            var fondo = new GameObject("Fondo", typeof(Image), typeof(LayoutElement));
            fondo.GetComponent<LayoutElement>().ignoreLayout = true;
            Estirar(fondo, cajon.hoja).offsetMin = new Vector2(-Sobra, 0f);
            fondo.GetComponent<Image>().color = new Color(0.045f, 0.055f, 0.07f, 0.97f);
            var filo = new GameObject("Filo", typeof(Image));
            var raya = Estirar(filo, fondo.transform);
            (raya.anchorMin, raya.sizeDelta) = (new Vector2(1f, 0f), new Vector2(5f, 0f));
            filo.GetComponent<Image>().color = Acento;
            cajon.gameObject.SetActive(false);
            return cajon;
        }

        public void Abrir()
        {
            if (Abierto)
                return;
            gameObject.SetActive(true);
            StartCoroutine(Entrar());
        }

        public void Cerrar() => gameObject.SetActive(false);

        IEnumerator Entrar()
        {
            for (var t = 0f; t < 1f; t += Time.unscaledDeltaTime / SegundosDeEntrada)
            {
                Poner(1f - (1f - t) * (1f - t));
                yield return null;
            }
            Poner(1f);
        }

        void Poner(float cuanto)
        {
            hoja.anchoredPosition = new Vector2((cuanto - 1f) * hoja.sizeDelta.x, 0f);
            sombra.alpha = cuanto;
        }
    }

    /// <summary>Pestaña pegada al borde izquierdo: abre los amigos, y sin abrirlos ya cuenta si hay alguien o algo pendiente.</summary>
    public sealed class PestanaAmigos : MonoBehaviour
    {
        static readonly Color Pendiente = new(0.9f, 0.16f, 0.12f);

        Text detalle;
        Text numero;
        GameObject globo;

        public static PestanaAmigos Crear(Transform padre, ConstructorUI ui, System.Func<System.Threading.Tasks.Task> abrir)
        {
            var rotulo = ui.Boton(padre, "Amigos", Secundario, abrir);
            var boton = (RectTransform)rotulo.transform.parent;
            (boton.anchorMin, boton.anchorMax) = (new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            boton.pivot = new Vector2(0f, 0.5f);
            (boton.anchoredPosition, boton.sizeDelta) = (new Vector2(18f, 20f), new Vector2(230f, 260f));
            Franja(rotulo.rectTransform, 0.24f, 0.44f);

            var icono = new GameObject("Icono", typeof(Image)).GetComponent<Image>();
            Franja(Estirar(icono.gameObject, boton), 0.44f, 0.94f);
            (icono.sprite, icono.preserveAspect, icono.raycastTarget) = (Imagenes.Buscar("Iconos/amigos"), true, false);

            var pestana = boton.gameObject.AddComponent<PestanaAmigos>();
            pestana.detalle = ui.Texto(boton, "", 28, Conectado, 40, FontStyle.Bold);
            pestana.detalle.alignment = TextAnchor.MiddleCenter;
            Franja(Estirar(pestana.detalle.gameObject, boton), 0.05f, 0.25f);

            var globo = new GameObject("Pendientes", typeof(Image)).GetComponent<Image>();
            (globo.sprite, globo.color, globo.raycastTarget) = (Imagenes.Buscar("Iconos/circulo"), Pendiente, false);
            globo.rectTransform.SetParent(boton, false);
            globo.rectTransform.anchorMin = globo.rectTransform.anchorMax = Vector2.one;
            (globo.rectTransform.sizeDelta, globo.rectTransform.anchoredPosition) = (Vector2.one * 70f, new Vector2(-16f, -14f));
            pestana.numero = ui.Texto(globo.transform, "", 38, Color.white, 70, FontStyle.Bold);
            pestana.numero.alignment = TextAnchor.MiddleCenter;
            Estirar(pestana.numero.gameObject, globo.transform);
            pestana.globo = globo.gameObject;
            pestana.Contar(0, 0, 0);
            return pestana;
        }

        static void Franja(RectTransform rect, float desde, float hasta) =>
            (rect.anchorMin, rect.anchorMax) = (new Vector2(0f, desde), new Vector2(1f, hasta));

        /// <param name="solicitudes">Las que esperan su respuesta.</param>
        /// <param name="esperando">Amigos con una sala abierta.</param>
        public void Contar(int solicitudes, int enLinea, int esperando)
        {
            globo.SetActive(solicitudes > 0);
            numero.text = Mathf.Min(solicitudes, 99).ToString();
            detalle.text = esperando > 0 ? "Te esperan" : $"{enLinea} en línea";
            detalle.color = esperando > 0 ? Acento : enLinea > 0 ? Conectado : Apagado;
        }
    }
}
