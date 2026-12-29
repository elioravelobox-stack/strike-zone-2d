using System.Collections.Generic;
using LightWars.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.Mapas
{
    /// <summary>El nombre de cada compañero de escuadra flotando sobre su cabeza, también cuando lo tapa una pared.</summary>
    public sealed class NombresEscuadra : MonoBehaviour
    {
        // De lejos se ven más pequeños y apagados, para que no estorben.
        const float Cerca = 6f;
        const float Lejos = 40f;

        readonly List<(Rival rival, RectTransform letrero, CanvasGroup grupo)> letreros = new();
        JugadorMapa jugador;

        public static NombresEscuadra Crear(Transform padre, JugadorMapa jugador)
        {
            var nombres = new GameObject("NombresEscuadra", typeof(RectTransform)).AddComponent<NombresEscuadra>();
            ConstructorUI.Estirar(nombres.gameObject, padre);
            // Por debajo de los demás letreros.
            nombres.transform.SetAsFirstSibling();
            nombres.jugador = jugador;
            return nombres;
        }

        public void Anadir(Rival rival, string gamertag, Color color)
        {
            var letrero = new GameObject("Nombre " + gamertag, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)letrero.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(420f, 40f);
            rect.pivot = new Vector2(0.5f, 0f);

            var marca = new GameObject("Marca", typeof(Image)).GetComponent<Image>();
            marca.rectTransform.SetParent(rect, false);
            (marca.rectTransform.anchorMin, marca.rectTransform.anchorMax) = (new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            marca.rectTransform.sizeDelta = Vector2.one * 15f;
            marca.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            (marca.color, marca.raycastTarget) = (color, false);

            var texto = new GameObject("Texto", typeof(Text), typeof(Outline)).GetComponent<Text>();
            ConstructorUI.Estirar(texto.gameObject, rect).offsetMin = new Vector2(0f, 12f);
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            (texto.text, texto.fontSize, texto.fontStyle, texto.alignment) = (gamertag, 28, FontStyle.Bold, TextAnchor.MiddleCenter);
            (texto.color, texto.raycastTarget, texto.verticalOverflow) = (Color.Lerp(color, Color.white, 0.35f), false, VerticalWrapMode.Overflow);
            var borde = texto.GetComponent<Outline>();
            (borde.effectColor, borde.effectDistance) = (new Color(0f, 0f, 0f, 0.8f), new Vector2(2f, -2f));
            letreros.Add((rival, rect, letrero.GetComponent<CanvasGroup>()));
        }

        void LateUpdate()
        {
            foreach (var (rival, letrero, grupo) in letreros)
            {
                var lugar = rival == null || !rival.Vivo || jugador == null ? Vector3.back : jugador.EnPantalla(rival.SobreLaCabeza);
                letrero.gameObject.SetActive(lugar.z > 0f);
                if (lugar.z <= 0f)
                    continue;
                letrero.position = new Vector3(lugar.x, lugar.y, 0f);
                var lejos = Mathf.InverseLerp(Cerca, Lejos, lugar.z);
                letrero.localScale = Vector3.one * Mathf.Lerp(1f, 0.72f, lejos);
                grupo.alpha = Mathf.Lerp(0.95f, 0.6f, lejos);
            }
        }
    }
}
