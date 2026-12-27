using System;
using UnityEngine;

namespace LightWars.AR
{
    /// <summary>
    /// Decide cuánto hay que aclarar la imagen de la cámara para que se vea bien. Muchas cámaras sencillas
    /// la entregan casi negra dentro de casa, por mucho brillo que tenga la pantalla.
    /// </summary>
    public sealed class Claridad
    {
        const string PrefNivel = "lightwars_brillo";

        // Con más, solo se vería el ruido de la cámara.
        const float GananciaMaxima = 16f;
        const float Suavizado = 3f;

        // Cómo de claro debe quedar lo que se ve, de 0 a 1, en cada nivel del botón de brillo.
        static readonly float[] Objetivos = { 0.38f, 0.52f, 0.66f };
        static readonly string[] Nombres = { "BRILLO", "BRILLO +", "BRILLO ++" };

        int nivel = Mathf.Clamp(PlayerPrefs.GetInt(PrefNivel, 0), 0, Objetivos.Length - 1);

        /// <summary>Tono medio de la imagen tal como la entrega la cámara, de 0 a 1. Negativo si aún no se midió.</summary>
        public float Tono { get; private set; } = -1f;

        /// <summary>Para el shader AclararCamara: 1 deja la imagen como está.</summary>
        public float Ganancia { get; private set; } = 1f;

        public string NombreNivel => Nombres[nivel];

        public void SubirNivel()
        {
            nivel = (nivel + 1) % Objetivos.Length;
            PlayerPrefs.SetInt(PrefNivel, nivel);
        }

        /// <summary>Empieza de nuevo, por ejemplo al cambiar de cámara.</summary>
        public void Olvidar() => Tono = -1f;

        public void Medir(Color32[] imagen)
        {
            var primera = Tono < 0f;
            Tono = TonoDe(imagen);
            if (primera)
                Ganancia = GananciaPara(Tono, Objetivos[nivel]);
        }

        /// <summary>Llamar en cada fotograma: el cambio es gradual, como el de nuestros ojos.</summary>
        public void Actualizar(float segundos)
        {
            if (Tono >= 0f)
                Ganancia = Mathf.Lerp(Ganancia, GananciaPara(Tono, Objetivos[nivel]), 1f - Mathf.Exp(-Suavizado * segundos));
        }

        /// <summary>
        /// El valor central de los brillos, tomando uno de cada 997 píxeles. No es la media porque una ventana
        /// o una bombilla la subirían, aunque todo lo demás se viera negro.
        /// </summary>
        public static float TonoDe(Color32[] imagen)
        {
            Span<int> cuantos = stackalloc int[256];
            var total = 0;
            for (var i = 0; i < imagen.Length; i += 997)
            {
                cuantos[Mathf.Max(imagen[i].r, Mathf.Max(imagen[i].g, imagen[i].b))]++;
                total++;
            }

            var brillo = 0;
            for (var vistos = cuantos[0]; vistos * 2 < total; vistos += cuantos[brillo])
                brillo++;
            return brillo / 255f;
        }

        /// <summary>La ganancia que lleva ese tono al objetivo. Nunca oscurece.</summary>
        public static float GananciaPara(float tono, float objetivo)
        {
            tono = Mathf.Max(tono, 0.002f);
            return tono >= objetivo ? 1f
                : Mathf.Min(objetivo * (1f - tono) / (tono * (1f - objetivo)), GananciaMaxima);
        }

        /// <summary>La misma cuenta que hace el shader: sube mucho lo oscuro y casi nada lo claro.</summary>
        public static float Aclarar(float valor, float ganancia) => valor * ganancia / (1f + valor * (ganancia - 1f));
    }
}
