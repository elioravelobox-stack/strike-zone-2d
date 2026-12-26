using UnityEngine;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>
    /// Mantiene el tamaño de botones y textos en todos los teléfonos: el lado corto de la pantalla mide siempre 1080.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class EscalaLienzo : MonoBehaviour
    {
        const float LadoCorto = 1080f;

        CanvasScaler escala;

        void Awake()
        {
            escala = GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            Update();
        }

        void Update() => escala.scaleFactor = Mathf.Min(Screen.width, Screen.height) / LadoCorto;
    }

    /// <summary>Deja libres la cámara frontal y la barra de gestos, estén donde estén al girar el teléfono.</summary>
    public sealed class ZonaSegura : MonoBehaviour
    {
        void Awake() => Update();

        void Update()
        {
            var rect = (RectTransform)transform;
            var segura = Screen.safeArea;
            rect.anchorMin = new Vector2(segura.xMin / Screen.width, segura.yMin / Screen.height);
            rect.anchorMax = new Vector2(segura.xMax / Screen.width, segura.yMax / Screen.height);
        }
    }
}
