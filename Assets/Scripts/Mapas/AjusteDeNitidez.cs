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

        // Parte de los puntos de la pantalla y muestras por punto en los bordes, de más a menos.
        static readonly (float puntos, int bordes)[] Niveles =
        {
            (1f, 4), (1f, 2), (0.85f, 2), (0.75f, 1), (0.65f, 1), (0.55f, 1), (0.45f, 1)
        };
        const int NivelMedio = 2;
        const int NivelBajo = 5;

        UniversalRenderPipelineAsset dibujo;
        float puntosNormales;
        int bordesNormales;
        int nivel;
        float inicio;
        float cuadrosAntes;
        int cuadros;
        bool anteriorLenta;
        bool terminado;

        void OnEnable()
        {
            dibujo = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            (puntosNormales, bordesNormales) = (dibujo.renderScale, dibujo.msaaSampleCount);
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
            Combate.Aura.Cantidad = 1f;
        }

        void OnApplicationPause(bool pausado) => Medir();

        void Poner(int nivel)
        {
            this.nivel = nivel;
            var (puntos, bordes) = Niveles[nivel];
            dibujo.renderScale = puntos * Mathf.Min(1f, LineasComoMucho / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)));
            dibujo.msaaSampleCount = bordes;
            Combate.Aura.Cantidad = nivel < NivelMedio ? 1f : nivel < NivelBajo ? 0.6f : 0.35f;
            Mapa.ConRelieve = nivel < NivelBajo - 1;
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
