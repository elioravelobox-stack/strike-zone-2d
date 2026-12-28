using LightWars.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightWars.Mapas
{
    /// <summary>
    /// Dibuja el mapa con los puntos que se eligieron en Ajustes o, si se dejó en automático, con menos cuando el teléfono no llega a
    /// moverse fluido. Los botones y los textos no pierden nitidez.
    /// </summary>
    public sealed class AjusteDeNitidez : MonoBehaviour
    {
        const float SegundosPorMedida = 2f;
        const float CuadrosMinimos = 38f;
        const float Minima = 0.5f;
        const float Paso = 0.1f;
        // Si bajar no lo hace al menos así de más rápido, el freno no está en los puntos y no vale la pena.
        const float MejoraMinima = 1.04f;

        UniversalRenderPipelineAsset dibujo;
        float normal;
        float inicio;
        float cuadrosAntes;
        int cuadros;
        bool anteriorLenta;
        bool terminado;

        void OnEnable()
        {
            dibujo = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            normal = dibujo.renderScale;
            terminado = Preferencias.Graficos != Graficos.Automaticos;
            dibujo.renderScale = normal * Preferencias.Graficos switch
            {
                Graficos.Medios => 0.75f,
                Graficos.Bajos => 0.55f,
                _ => 1f
            };
            Medir();
        }

        void OnDisable() => dibujo.renderScale = normal;

        void OnApplicationPause(bool pausado) => Medir();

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
                dibujo.renderScale += Paso;
                terminado = true;
                return;
            }
            cuadrosAntes = 0f;
            // Un tirón suelto, como el de abrir el mapa, no cuenta: hacen falta dos medidas lentas seguidas.
            var lenta = porSegundo < Mathf.Min(CuadrosMinimos, Preferencias.Cuadros * 0.8f);
            var seguidas = lenta && anteriorLenta;
            anteriorLenta = lenta;
            if (!seguidas || dibujo.renderScale < Minima + Paso * 0.5f)
                return;
            cuadrosAntes = porSegundo;
            dibujo.renderScale -= Paso;
        }
    }
}
