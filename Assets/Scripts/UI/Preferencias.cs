using UnityEngine;

namespace LightWars.UI
{
    public enum Graficos
    {
        Automaticos,
        Altos,
        Medios,
        Bajos,
        Maximos
    }

    /// <summary>Lo que se puede cambiar por separado en los gráficos de los mapas.</summary>
    public enum Gusto
    {
        Sombras,
        Resplandor,
        Relieve,
        Particulas,
        Texturas,
        Bordes,
        Resolucion,
        Colores
    }

    /// <summary>Lo que cada uno elige en Ajustes. Se guarda en su teléfono, no en su cuenta.</summary>
    public static class Preferencias
    {
        const string PrefMusica = "lightwars_volumen_musica";
        const string PrefEfectos = "lightwars_volumen_efectos";
        const string PrefVoces = "lightwars_volumen_voces";
        const string PrefGraficos = "lightwars_graficos";
        const string PrefGusto = "lightwars_grafico_";
        const string PrefCuadros = "lightwars_cuadros";
        const string PrefSensibilidad = "lightwars_sensibilidad";
        const string PrefSensibilidadMira = "lightwars_sensibilidad_mira";
        const string PrefSensibilidadPalanca = "lightwars_sensibilidad_palanca";
        // De un extremo de la barra al centro, y del centro al otro, se multiplica por esto.
        const float VecesDeSensibilidad = 3f;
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

        /// <summary>Los compañeros que hablan por el micrófono, de 0 a 1.</summary>
        public static float Voces
        {
            get => PlayerPrefs.GetFloat(PrefVoces, 1f);
            set => Guardar(PrefVoces, value);
        }

        public static Graficos Graficos
        {
            get => (Graficos)PlayerPrefs.GetInt(PrefGraficos, 0);
            set
            {
                // Al volver a elegir, el modo automático empieza otra vez por la mejor calidad.
                PlayerPrefs.DeleteKey("lightwars_nivel_automatico");
                PlayerPrefs.DeleteKey(Mapas.AjusteDeNitidez.PrefNivel);
                Guardar(PrefGraficos, (int)value);
            }
        }

        /// <summary>Lo elegido por separado: -1 si va según la calidad y, de 0 en adelante, de menos a más.</summary>
        public static int Leer(Gusto gusto) => PlayerPrefs.GetInt(PrefGusto + gusto, -1);

        public static void Poner(Gusto gusto, int valor) => Guardar(PrefGusto + gusto, valor);

        /// <summary>Imágenes por segundo en los mapas: 30 gasta menos batería y 60 se ve más fluido.</summary>
        public static int Cuadros
        {
            get => PlayerPrefs.GetInt(PrefCuadros, 60);
            set => Guardar(PrefCuadros, value);
        }

        /// <summary>Cuánto gira la vista al arrastrar el dedo, de 0 a 1. En 0.5 está como viene.</summary>
        public static float Sensibilidad
        {
            get => PlayerPrefs.GetFloat(PrefSensibilidad, 0.5f);
            set => Guardar(PrefSensibilidad, value);
        }

        /// <summary>Lo mismo con el ojo en la mira, además de lo que ya frena el arma.</summary>
        public static float SensibilidadMira
        {
            get => PlayerPrefs.GetFloat(PrefSensibilidadMira, 0.5f);
            set => Guardar(PrefSensibilidadMira, value);
        }

        /// <summary>Cuánto hay que mover la palanca para ir a tope, de 0, mucho, a 1, muy poco.</summary>
        public static float SensibilidadPalanca
        {
            get => PlayerPrefs.GetFloat(PrefSensibilidadPalanca, 0.5f);
            set => Guardar(PrefSensibilidadPalanca, value);
        }

        /// <summary>Por cuánto multiplica una barra de sensibilidad: de la tercera parte al triple.</summary>
        public static float Veces(float sensibilidad) => Mathf.Pow(VecesDeSensibilidad, 2f * Mathf.Clamp01(sensibilidad) - 1f);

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
