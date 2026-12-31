using System.Collections.Generic;
using System.Linq;
using LightWars.Combate;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>Cartel que sale unos segundos al ganar un arma, un personaje, un camuflaje o un chaleco, también encima de la cámara.</summary>
    public sealed class AvisoPremio : MonoBehaviour
    {
        const float Segundos = 5f;
        const int Caben = 4;

        readonly List<string> premios = new();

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
            progreso.AlGanarCamuflaje += camuflaje => Anunciar($"¡Camuflaje nuevo: {camuflaje.Nombre}!");
            progreso.AlGanarChaleco += chaleco => Anunciar($"¡Chaleco nuevo: {chaleco.Nombre}!");
        }

        void Anunciar(string premio)
        {
            // Lo que se gana a la vez cabe en el mismo aviso.
            if (!cartel.activeSelf)
                premios.Clear();
            premios.Add(premio);
            texto.text = string.Join("\n", premios.Count <= Caben ? premios : premios.Take(Caben - 1).Append($"y {premios.Count - Caben + 1} premios más"));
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
