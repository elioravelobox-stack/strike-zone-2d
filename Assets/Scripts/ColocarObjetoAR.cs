using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ColocarObjetoAR : MonoBehaviour
{
    [Header("Componentes AR")]
    public ARRaycastManager raycastManager;
    public GameObject objeto3DPrefab;

    private GameObject objetoInstanciado;
    private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private static readonly List<RaycastResult> interfazTocada = new List<RaycastResult>();

    void Update()
    {
        // El proyecto usa solo el Input System nuevo: Input.GetTouch lanza una excepción.
        // Pointer cubre el dedo en el teléfono y el ratón en el editor.
        Pointer puntero = Pointer.current;
        if (puntero == null || !puntero.press.wasPressedThisFrame)
            return;

        Vector2 posicion = puntero.position.ReadValue();
        if (TocaInterfaz(posicion))
            return;

        if (raycastManager.Raycast(posicion, hits, TrackableType.PlaneWithinPolygon))
        {
            Pose poseImpacto = hits[0].pose;

            if (objetoInstanciado == null)
            {
                objetoInstanciado = Instantiate(objeto3DPrefab, poseImpacto.position, poseImpacto.rotation);
            }
            else
            {
                objetoInstanciado.transform.position = poseImpacto.position;
            }
        }
    }

    // Evita colocar el objeto al pulsar un botón o con el menú abierto.
    public static bool TocaInterfaz(Vector2 posicion)
    {
        EventSystem eventos = EventSystem.current;
        if (eventos == null)
            return false;

        eventos.RaycastAll(new PointerEventData(eventos) { position = posicion }, interfazTocada);
        return interfazTocada.Count > 0;
    }
}
