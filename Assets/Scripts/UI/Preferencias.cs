using UnityEngine;

namespace LightWars.UI
{
    public enum Graficos
    {
        Automaticos,
        Altos,
        Medios,
        Bajos
    }

    /// <summary>Lo que cada uno elige en Ajustes. Se guarda en su teléfono, no en su cuenta.</summary>
    public static class Preferencias
    {
        const string PrefMusica = "lightwars_volumen_musica";
        const string PrefEfectos = "lightwars_volumen_efectos";
        const string PrefGraficos = "lightwars_graficos";
        const string PrefCuadros = "lightwars_cuadros";
        // Antes de la pantalla de ajustes solo se podía encender o apagar.
        const string PrefMusicaAntigua = "lightwars_musica";

        /// <summary>De 0, apagada, a 1.</summary>
        public static float Musica
        {
            get => PlayerPrefs.GetFloat(PrefMusica, PlayerPrefs.GetInt(PrefMusicaAntigua, 1));
            set => Guardar(PrefMusica, value);
        }

        /// <summary>Disparos y recargas, de 0 a 1.</summary>
        public static float Efectos
        {
            get => PlayerPrefs.GetFloat(PrefEfectos, 1f);
            set => Guardar(PrefEfectos, value);
        }

        public static Graficos Graficos
        {
            get => (Graficos)PlayerPrefs.GetInt(PrefGraficos, 0);
            set
            {
                // Al volver a elegir, el modo automático empieza otra vez por la mejor calidad.
                PlayerPrefs.DeleteKey("lightwars_nivel_automatico");
                Guardar(PrefGraficos, (int)value);
            }
        }

        /// <summary>Imágenes por segundo en los mapas: 30 gasta menos batería y 60 se ve más fluido.</summary>
        public static int Cuadros
        {
            get => PlayerPrefs.GetInt(PrefCuadros, 60);
            set => Guardar(PrefCuadros, value);
        }

        static void Guardar(string clave, float valor)
        {
            PlayerPrefs.SetFloat(clave, valor);
            PlayerPrefs.Save();
        }

        static void Guardar(string clave, int valor)
        {
            PlayerPrefs.SetInt(clave, valor);
            PlayerPrefs.Save();
        }
    }
}
