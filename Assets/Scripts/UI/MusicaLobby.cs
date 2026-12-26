using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>
    /// Música de los menús y la sala de espera. Se calla sola al empezar a jugar,
    /// y el jugador puede apagarla con el botón, que recuerda lo elegido.
    /// </summary>
    public sealed class MusicaLobby : MonoBehaviour
    {
        const string PrefActivada = "lightwars_musica";
        const float Volumen = 0.5f;
        const float SegundosDeFundido = 0.8f;

        readonly List<Text> etiquetas = new();
        AudioSource altavoz;
        Func<bool> enLobby;

        public bool Activada { get; private set; }

        /// <param name="enLobby">Dice si ahora se ven los menús, y no la cámara.</param>
        public void Iniciar(Func<bool> enLobby)
        {
            this.enLobby = enLobby;
            Activada = PlayerPrefs.GetInt(PrefActivada, 1) == 1;
            altavoz = gameObject.AddComponent<AudioSource>();
            altavoz.clip = Resources.Load<AudioClip>("Musica/lobby");
            altavoz.loop = true;
            altavoz.spatialBlend = 0f;
            altavoz.volume = 0f;
            altavoz.playOnAwake = false;
        }

        public void CrearBoton(ConstructorUI ui, Transform padre)
        {
            etiquetas.Add(ui.Boton(padre, "Musica", ConstructorUI.Secundario, Alternar, ancho: 250, alto: 90));
            Rotular();
        }

        Task Alternar()
        {
            Activada = !Activada;
            PlayerPrefs.SetInt(PrefActivada, Activada ? 1 : 0);
            PlayerPrefs.Save();
            Rotular();
            return Task.CompletedTask;
        }

        void Rotular()
        {
            foreach (var etiqueta in etiquetas)
                etiqueta.text = Activada ? "Música: sí" : "Música: no";
        }

        void Update()
        {
            var destino = Activada && enLobby() ? Volumen : 0f;
            altavoz.volume = Mathf.MoveTowards(altavoz.volume, destino, Volumen / SegundosDeFundido * Time.unscaledDeltaTime);

            // En silencio se pausa, para no gastar batería durante la partida.
            if (altavoz.volume > 0f && !altavoz.isPlaying)
                altavoz.Play();
            else if (altavoz.volume == 0f && altavoz.isPlaying)
                altavoz.Pause();
        }
    }
}
