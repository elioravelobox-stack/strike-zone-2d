using LightWars.Combate;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>Cartel que sale unos segundos al ganar un arma o un personaje, también encima de la cámara.</summary>
    public sealed class AvisoPremio : MonoBehaviour
    {
        const float Segundos = 5f;

        GameObject cartel;
        Text texto;
        float fin;

        public void Construir(ConstructorUI ui, ControlProgreso progreso)
        {
            cartel = new GameObject("Premio", typeof(Canvas), typeof(CanvasScaler));
            cartel.transform.SetParent(transform, false);
            var lienzo = cartel.GetComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 100;
            cartel.AddComponent<EscalaLienzo>();

            var fondo = new GameObject("Fondo", typeof(Image)).GetComponent<Image>();
            fondo.transform.SetParent(cartel.transform, false);
            fondo.color = new Color(0.75f, 0.5f, 0.05f, 0.95f);
            fondo.raycastTarget = false;
            var rect = fondo.rectTransform;
            // En la mitad de abajo, para no tapar el resultado ni la mira.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.32f);
            rect.sizeDelta = new Vector2(900f, 190f);

            texto = ui.Texto(fondo.transform, "", 48, Color.white, 190, FontStyle.Bold);
            texto.alignment = TextAnchor.MiddleCenter;
            texto.resizeTextForBestFit = true;
            texto.resizeTextMinSize = 24;
            texto.resizeTextMaxSize = 48;
            ConstructorUI.Estirar(texto.gameObject, fondo.transform);
            cartel.SetActive(false);

            progreso.AlGanarArma += arma => Anunciar($"¡Arma nueva: {arma.Nombre}!");
            progreso.AlGanarPersonaje += personaje => Anunciar($"¡Personaje nuevo: {personaje.Nombre}!");
        }

        void Anunciar(string premio)
        {
            // Lo que se gana a la vez cabe en el mismo aviso.
            texto.text = cartel.activeSelf ? texto.text + "\n" + premio : premio;
            cartel.SetActive(true);
            fin = Time.unscaledTime + Segundos;
        }

        void Update()
        {
            if (cartel.activeSelf && Time.unscaledTime >= fin)
                cartel.SetActive(false);
        }
    }
}
