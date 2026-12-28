using System;
using UnityEngine;

namespace LightWars.UI
{
    /// <summary>
    /// Música de los menús y la sala de espera. Se calla sola al empezar a jugar, y su volumen se elige en Ajustes.
    /// </summary>
    public sealed class MusicaLobby : MonoBehaviour
    {
        const float Volumen = 0.5f;
        const float SegundosDeFundido = 0.8f;

        AudioSource altavoz;
        Func<bool> enLobby;

        /// <param name="enLobby">Dice si ahora se ven los menús, y no la cámara.</param>
        public void Iniciar(Func<bool> enLobby)
        {
            this.enLobby = enLobby;
            altavoz = gameObject.AddComponent<AudioSource>();
            altavoz.clip = Resources.Load<AudioClip>("Musica/lobby");
            altavoz.loop = true;
            altavoz.spatialBlend = 0f;
            altavoz.volume = 0f;
            altavoz.playOnAwake = false;
        }

        void Update()
        {
            var destino = enLobby() ? Volumen * Preferencias.Musica : 0f;
            altavoz.volume = Mathf.MoveTowards(altavoz.volume, destino, Volumen / SegundosDeFundido * Time.unscaledDeltaTime);

            // En silencio se pausa, para no gastar batería durante la partida.
            if (altavoz.volume > 0f && !altavoz.isPlaying)
                altavoz.Play();
            else if (altavoz.volume == 0f && altavoz.isPlaying)
                altavoz.Pause();
        }
    }
}
