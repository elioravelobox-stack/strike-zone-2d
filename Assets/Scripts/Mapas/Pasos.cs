using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Las pisadas de un personaje. Las de los demás se oyen solo de cerca y por el lado del que vienen; agachado casi no suenan.
    /// </summary>
    public sealed class Pasos
    {
        const int Variantes = 4;
        const float MetrosCorriendo = 1.62f;
        const float MetrosAndando = 1.05f;
        // A partir de aquí se corre, en metros por segundo.
        const float Carrera = 2.9f;
        // Con la palanca a tope: la zancada es más larga y se oye más lejos.
        const float ATope = 5.2f;
        const float MetrosATope = 2.05f;
        /// <summary>Más allá no se oyen, en metros.</summary>
        public const float Alcance = 18f;
        const float AlcanceATope = 24f;
        const float AlcanceAgachado = 5f;
        const float VolumenPropio = 0.22f;

        static readonly Dictionary<string, AudioClip[]> grabados = new();
        /// <summary>De qué es el suelo del mapa abierto: con qué nombre empiezan sus sonidos.</summary>
        public static string Suelo { get; set; } = "piedra";

        readonly AudioSource altavoz;
        readonly AudioClip[] sonidos;
        readonly bool propio;
        float recorrido;
        int anterior;
        bool desliza;

        public Pasos(GameObject cuerpo, bool propio)
        {
            this.propio = propio;
            altavoz = cuerpo.AddComponent<AudioSource>();
            altavoz.playOnAwake = false;
            altavoz.spatialBlend = propio ? 0f : 1f;
            altavoz.rolloffMode = AudioRolloffMode.Linear;
            (altavoz.minDistance, altavoz.maxDistance, altavoz.dopplerLevel) = (1.5f, Alcance, 0f);
            if (!grabados.TryGetValue(Suelo, out sonidos))
            {
                sonidos = new AudioClip[Variantes];
                for (var i = 0; i < Variantes; i++)
                    sonidos[i] = Resources.Load<AudioClip>($"Sonidos/paso_{Suelo}_{i + 1}");
                grabados[Suelo] = sonidos;
            }
        }

        /// <param name="metros">Lo que avanzó en este fotograma.</param>
        /// <param name="rapidez">En metros por segundo.</param>
        public void Andar(float metros, float rapidez, Postura postura)
        {
            if (postura == Postura.Deslizandose)
            {
                // Un solo roce largo contra el suelo, al empezar.
                if (!desliza)
                    Sonar(1.1f, Alcance, 0.62f);
                desliza = true;
                return;
            }
            desliza = false;
            if (rapidez < 0.5f)
            {
                // Que el primer paso al arrancar suene pronto.
                recorrido = MetrosAndando * 0.6f;
                return;
            }
            recorrido += metros;
            var (corre, aTope, bajo) = (rapidez > Carrera, rapidez > ATope, postura != Postura.DePie);
            if (recorrido < (aTope ? MetrosATope : corre ? MetrosCorriendo : MetrosAndando))
                return;
            recorrido = 0f;
            Sonar(bajo ? 0.3f : aTope ? 1.2f : corre ? 1f : 0.6f, bajo ? AlcanceAgachado : aTope ? AlcanceATope : Alcance);
        }

        /// <summary>Toca el suelo después de un salto.</summary>
        public void Caer() => Sonar(1.25f, Alcance);

        void Sonar(float fuerza, float alcance, float tono = 1f)
        {
            // Nunca la misma dos veces seguidas.
            anterior = (anterior + Random.Range(1, Variantes)) % Variantes;
            altavoz.maxDistance = alcance;
            altavoz.pitch = Random.Range(0.93f, 1.07f) * tono;
            altavoz.PlayOneShot(sonidos[anterior], Mathf.Min(fuerza, 1.25f) * (propio ? VolumenPropio : 0.9f) * UI.Preferencias.Efectos);
        }
    }
}
