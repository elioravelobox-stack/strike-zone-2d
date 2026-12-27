using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LightWars.Mapas
{
    /// <summary>
    /// Parte de la pantalla que sigue a un solo dedo, para que caminar, mirar y disparar vayan cada uno por su lado.
    /// </summary>
    public sealed class ZonaTactil : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        const int Ninguno = int.MinValue;
        int dedo = Ninguno;

        public Action<Vector2> AlTocar { get; set; }
        /// <summary>Lugar del dedo y cuánto se movió, en píxeles.</summary>
        public Action<Vector2, Vector2> AlArrastrar { get; set; }
        public Action AlSoltar { get; set; }

        // Sin esto los primeros píxeles se pierden y la vista arranca a tirones.
        public void OnInitializePotentialDrag(PointerEventData datos) => datos.useDragThreshold = false;

        public void OnPointerDown(PointerEventData datos)
        {
            if (dedo != Ninguno)
                return;
            dedo = datos.pointerId;
            AlTocar?.Invoke(datos.position);
        }

        public void OnDrag(PointerEventData datos)
        {
            if (datos.pointerId == dedo)
                AlArrastrar?.Invoke(datos.position, datos.delta);
        }

        public void OnPointerUp(PointerEventData datos)
        {
            if (datos.pointerId == dedo)
                Soltar();
        }

        // Si entra una llamada o se cambia de aplicación, el teléfono no avisa de que se levantó el dedo.
        void OnApplicationFocus(bool enUso)
        {
            if (!enUso)
                Soltar();
        }

        void OnDisable() => Soltar();

        void Soltar()
        {
            if (dedo == Ninguno)
                return;
            dedo = Ninguno;
            AlSoltar?.Invoke();
        }
    }
}
