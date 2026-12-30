using System;
using LightWars.Backend;
using LightWars.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.Voz
{
    /// <summary>Los botones de hablar y de no oír a nadie. Se ven igual en la sala de espera y en la partida.</summary>
    public sealed class BotonesVoz : MonoBehaviour
    {
        static readonly Color Abierto = new(0.16f, 0.62f, 0.32f, 0.85f);
        static readonly Color Cerrado = new(0.72f, 0.16f, 0.13f, 0.7f);

        Image micro;
        Image altavoz;
        Action<string> avisar;

        /// <param name="micro">Null si el jugador lo quitó de sus controles, como el otro.</param>
        /// <param name="avisar">Muestra por qué no se pudo encender el micrófono.</param>
        public static void Poner(GameObject donde, Image micro, Image altavoz, Action<string> avisar)
        {
            var botones = donde.AddComponent<BotonesVoz>();
            (botones.micro, botones.altavoz, botones.avisar) = (micro, altavoz, avisar);
            if (micro != null)
                micro.gameObject.AddComponent<Button>().onClick.AddListener(botones.Hablar);
            if (altavoz != null)
                altavoz.gameObject.AddComponent<Button>().onClick.AddListener(() => ControlVoz.Actual.Silenciar(!ControlVoz.Actual.Silenciados));
            botones.Update();
        }

        async void Hablar()
        {
            try
            {
                var problema = await ControlVoz.Actual.CambiarMicrofonoAsync();
                if (this != null && problema != null)
                    avisar(problema);
            }
            catch (Exception e)
            {
                // Un micrófono que falla no puede estropear la partida.
                Debug.LogException(e);
                if (this != null)
                    avisar("El micrófono de este teléfono no responde.");
            }
        }

        void Update()
        {
            var voz = ControlVoz.Actual;
            var hay = voz != null && voz.Disponible;
            if (micro != null)
            {
                micro.gameObject.SetActive(hay);
                Pintar(micro, hay && voz.Encendido ? "microfono" : "microfono_no", !hay || !voz.Encendido ? BotonRedondo.Relleno : Abierto, hay && voz.Encendido ? "ACTIVO" : "HABLAR");
                // Crece un poco mientras lo oyen, para saber que sale la voz.
                micro.transform.Find("Icono").localScale = Vector3.one * (hay && voz.Hablando ? 1.18f + 0.08f * Mathf.Sin(Time.unscaledTime * 12f) : 1f);
            }
            if (altavoz == null)
                return;
            altavoz.gameObject.SetActive(hay);
            Pintar(altavoz, "altavoz", hay && voz.Silenciados ? Cerrado : BotonRedondo.Relleno, hay && voz.Silenciados ? "SIN VOZ" : "VOCES");
        }

        static void Pintar(Image boton, string icono, Color fondo, string rotulo)
        {
            boton.color = fondo;
            boton.transform.Find("Icono").GetComponent<Image>().sprite = Imagenes.Buscar("Iconos/" + icono);
            boton.GetComponentInChildren<Text>().text = rotulo;
        }
    }

    /// <summary>Un micrófono pequeño que aparece junto al nombre de quien habla.</summary>
    public sealed class MarcaVoz : MonoBehaviour
    {
        Image marca;
        JugadorSala jugador;

        public static void Poner(Transform placa, JugadorSala jugador)
        {
            var marca = new GameObject("Habla", typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
            marca.GetComponent<LayoutElement>().ignoreLayout = true;
            (marca.sprite, marca.color, marca.raycastTarget) = (Imagenes.Buscar("Iconos/microfono"), ConstructorUI.Conectado, false);
            marca.rectTransform.SetParent(placa, false);
            // A caballo sobre la esquina de la izquierda: en la otra va la marca de listo.
            marca.rectTransform.anchorMin = marca.rectTransform.anchorMax = new Vector2(0f, 1f);
            (marca.rectTransform.sizeDelta, marca.rectTransform.anchoredPosition) = (Vector2.one * 64f, new Vector2(24f, 0f));
            var control = placa.gameObject.AddComponent<MarcaVoz>();
            (control.marca, control.jugador) = (marca, jugador);
            control.Update();
        }

        void Update() => marca.enabled = ControlVoz.Actual != null && ControlVoz.Actual.Disponible && ControlVoz.Actual.Habla(jugador);
    }
}
