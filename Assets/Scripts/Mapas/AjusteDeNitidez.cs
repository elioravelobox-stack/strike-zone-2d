using LightWars.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightWars.Mapas
{
    /// <summary>
    /// Dibuja el mapa con la nitidez que se eligió en Ajustes o, si se dejó en automático, con la mejor que el teléfono aguanta sin
    /// perder fluidez. La que encuentra se recuerda para la próxima partida. Los botones y los textos no pierden nitidez.
    /// </summary>
    public sealed class AjusteDeNitidez : MonoBehaviour
    {
        const string PrefNivel = "lightwars_nivel_automatico";
        const float SegundosPorMedida = 2f;
        const float CuadrosMinimos = 38f;
        // Más líneas que estas no se notan en una pantalla de teléfono, y cuestan mucho.
        const float LineasComoMucho = 1080f;
        // Si bajar no lo hace al menos así de más rápido, el freno no está en los puntos y no vale la pena.
        const float MejoraMinima = 1.04f;

        /// <summary>Todo lo que cambia de un nivel a otro.</summary>
        readonly struct Nivel
        {
            /// <summary>Parte de los puntos de la pantalla.</summary>
            public readonly float Puntos;
            /// <summary>Muestras por punto en los bordes.</summary>
            public readonly int Bordes;
            public readonly bool Relieve;
            /// <summary>Parte de las partículas que se dibuja.</summary>
            public readonly float Particulas;
            /// <summary>Veces que se dejan las texturas a la mitad.</summary>
            public readonly int Recorte;
            /// <summary>Metros hasta los que un personaje se ve con todo su detalle.</summary>
            public readonly float Detalle;

            public Nivel(float puntos, int bordes, bool relieve, float particulas, int recorte, float detalle) =>
                (Puntos, Bordes, Relieve, Particulas, Recorte, Detalle) = (puntos, bordes, relieve, particulas, recorte, detalle);
        }

        // De más a menos. Alta, Media y Baja tienen que distinguirse a simple vista: los de en medio son para el automático.
        static readonly Nivel[] Niveles =
        {
            new(1f, 4, true, 1f, 0, 18f), new(1f, 2, true, 1f, 0, 14f), new(0.85f, 2, true, 0.7f, 0, 14f), new(0.72f, 2, true, 0.5f, 0, 11f),
            new(0.65f, 1, false, 0.4f, 1, 9f), new(0.52f, 1, false, 0.2f, 1, 7f), new(0.45f, 1, false, 0.1f, 1, 5f)
        };
        const int NivelMedio = 3;
        const int NivelBajo = 5;

        UniversalRenderPipelineAsset dibujo;
        float puntosNormales;
        int bordesNormales;
        int recorteNormal;
        int nivel;
        float inicio;
        float cuadrosAntes;
        int cuadros;
        bool anteriorLenta;
        bool terminado;

        /// <summary>En qué anda el modo automático en este teléfono, para contarlo en Ajustes.</summary>
        public static string Automatico
        {
            get
            {
                var nivel = PlayerPrefs.GetInt(PrefNivel, 0);
                return nivel < NivelMedio - 1 ? "Alta" : nivel < NivelBajo - 1 ? "Media" : "Baja";
            }
        }

        void OnEnable()
        {
            dibujo = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            (puntosNormales, bordesNormales, recorteNormal) = (dibujo.renderScale, dibujo.msaaSampleCount, QualitySettings.globalTextureMipmapLimit);
            terminado = Preferencias.Graficos != Graficos.Automaticos;
            Poner(Preferencias.Graficos switch
            {
                Graficos.Altos => 0,
                Graficos.Medios => NivelMedio,
                Graficos.Bajos => NivelBajo,
                _ => Mathf.Clamp(PlayerPrefs.GetInt(PrefNivel, 0), 0, Niveles.Length - 1)
            });
            Medir();
        }

        void OnDisable()
        {
            (dibujo.renderScale, dibujo.msaaSampleCount) = (puntosNormales, bordesNormales);
            QualitySettings.globalTextureMipmapLimit = recorteNormal;
            Combate.Aura.Cantidad = 1f;
        }

        void OnApplicationPause(bool pausado) => Medir();

        void Poner(int nivel)
        {
            this.nivel = nivel;
            var datos = Niveles[nivel];
            dibujo.renderScale = datos.Puntos * Mathf.Min(1f, LineasComoMucho / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)));
            dibujo.msaaSampleCount = datos.Bordes;
            Combate.Aura.Cantidad = datos.Particulas;
            Mapa.ConRelieve = datos.Relieve;
            Muneco.Lejos = datos.Detalle;
            // Cambiarlo obliga a cargar otra vez las texturas: solo cuando toca.
            if (QualitySettings.globalTextureMipmapLimit != datos.Recorte)
                QualitySettings.globalTextureMipmapLimit = datos.Recorte;
        }

        void Recordar(int nivel)
        {
            Poner(nivel);
            PlayerPrefs.SetInt(PrefNivel, nivel);
        }

        void Medir() => (inicio, cuadros) = (Time.unscaledTime, 0);

        void Update()
        {
            if (terminado)
                return;
            cuadros++;
            var segundos = Time.unscaledTime - inicio;
            if (segundos < SegundosPorMedida)
                return;
            var porSegundo = cuadros / segundos;
            Medir();
            if (cuadrosAntes > 0f && porSegundo < cuadrosAntes * MejoraMinima)
            {
                Recordar(nivel - 1);
                terminado = true;
                return;
            }
            cuadrosAntes = 0f;
            // Un tirón suelto, como el de abrir el mapa, no cuenta: hacen falta dos medidas lentas seguidas.
            var lenta = porSegundo < Mathf.Min(CuadrosMinimos, Preferencias.Cuadros * 0.8f);
            var seguidas = lenta && anteriorLenta;
            anteriorLenta = lenta;
            if (!seguidas || nivel == Niveles.Length - 1)
                return;
            cuadrosAntes = porSegundo;
            Recordar(nivel + 1);
        }
    }
}
