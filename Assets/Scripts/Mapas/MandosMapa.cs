using LightWars.Combate;
using LightWars.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.Mapas
{
    /// <summary>
    /// Palanca para caminar, a la izquierda o donde la haya puesto cada uno, y el resto de la pantalla para girar la vista. Va por
    /// debajo de los botones de <see cref="HudCombate"/>.
    /// </summary>
    public sealed class MandosMapa : MonoBehaviour
    {
        // Medidas del pomo respecto a la palanca.
        const float Pomo = 0.43f;
        const float Recorrido = 0.35f;
        // Ancho de la parte de la pantalla donde se puede poner el pulgar para caminar.
        const float ParteDeCaminar = 0.42f;
        // Un roce no hace caminar.
        const float Holgura = 0.12f;
        // Arrastrar el dedo una pantalla de alto gira esto.
        const float GradosPorAlto = 135f;

        RectTransform palanca;
        RectTransform pomo;
        RectTransform zona;
        PiezaMando sitio;
        Vector2 giro;

        /// <summary>Hacia dónde camina, respecto a la vista: de -1 a 1 a los lados y hacia delante.</summary>
        public Vector2 Paso { get; private set; }

        public static MandosMapa Crear(HudCombate hud)
        {
            var mandos = new GameObject("MandosMapa", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).AddComponent<MandosMapa>();
            mandos.Construir(hud);
            return mandos;
        }

        /// <summary>Grados que se giró la vista desde la última vez: a los lados y hacia arriba.</summary>
        public Vector2 TomarGiro()
        {
            var tomado = giro;
            giro = Vector2.zero;
            return tomado;
        }

        void Construir(HudCombate hud)
        {
            var lienzo = GetComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = -1;
            gameObject.AddComponent<EscalaLienzo>();

            Zona("Mirar", 0f, 1f).AlArrastrar = (_, delta) => Girar(delta);
            sitio = Mandos.Uno("palanca");
            var caminar = sitio.derecha ? Zona("Caminar", 1f - ParteDeCaminar, 1f) : Zona("Caminar", 0f, ParteDeCaminar);
            caminar.AlTocar = Empezar;
            caminar.AlArrastrar = (lugar, _) => Empujar(lugar);
            caminar.AlSoltar = Soltar;

            zona = ConstructorUI.Estirar(new GameObject("Zona", typeof(RectTransform)), transform);
            ConstructorUI.AjustarAZonaSegura(zona);
            (palanca, pomo) = Dibujar(zona, sitio.tamano);
            Soltar();

            // Con el pulgar en el gatillo también se puede seguir al rival.
            hud.AlArrastrarGatillo(Girar);
        }

        /// <summary>La palanca con su pomo, igual en la partida que en Ajustes.</summary>
        public static (RectTransform palanca, RectTransform pomo) Dibujar(Transform padre, float tamano)
        {
            var palanca = Circulo("Palanca", padre, tamano, "circulo", new Color(0.03f, 0.04f, 0.05f, 0.22f));
            Circulo("Aro", palanca, tamano, "aro", new Color(1f, 1f, 1f, 0.4f));
            return (palanca, Circulo("Pomo", palanca, tamano * Pomo, "circulo", new Color(1f, 1f, 1f, 0.5f)));
        }

        void Girar(Vector2 pixeles) => giro += pixeles * (GradosPorAlto / Screen.height);

        // La palanca aparece donde cae el pulgar.
        void Empezar(Vector2 lugar)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(zona, lugar, null, out var punto);
            var margen = Vector2.one * (sitio.tamano / 2f);
            palanca.anchorMin = palanca.anchorMax = Vector2.zero;
            palanca.anchoredPosition = Vector2.Max(Vector2.Min(punto - zona.rect.min, zona.rect.size - margen), margen);
            Empujar(lugar);
        }

        void Empujar(Vector2 lugar)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(palanca, lugar, null, out var punto);
            var recorrido = sitio.tamano * Recorrido;
            var empuje = Vector2.ClampMagnitude(punto / recorrido, 1f);
            pomo.anchoredPosition = empuje * recorrido;
            // Casi a tope ya corre del todo, para no tener que estirar el dedo.
            Paso = empuje.normalized * Mathf.InverseLerp(Holgura, 0.85f, empuje.magnitude);
        }

        void Soltar()
        {
            Paso = Vector2.zero;
            if (palanca == null)
                return;
            sitio.Colocar(palanca);
            pomo.anchoredPosition = Vector2.zero;
        }

        // Transparente, pero recibe los toques.
        ZonaTactil Zona(string nombre, float desde, float hasta)
        {
            var imagen = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            var rect = ConstructorUI.Estirar(imagen.gameObject, transform);
            rect.anchorMin = new Vector2(desde, 0f);
            // Por la parte de arriba siempre se mira.
            rect.anchorMax = new Vector2(hasta, hasta - desde < 1f ? sitio.arriba ? 1f : 0.75f : 1f);
            imagen.color = Color.clear;
            return imagen.gameObject.AddComponent<ZonaTactil>();
        }

        static RectTransform Circulo(string nombre, Transform padre, float diametro, string dibujo, Color color)
        {
            var imagen = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            imagen.rectTransform.SetParent(padre, false);
            imagen.rectTransform.sizeDelta = Vector2.one * diametro;
            imagen.sprite = Imagenes.Buscar("Iconos/" + dibujo);
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen.rectTransform;
        }
    }
}
