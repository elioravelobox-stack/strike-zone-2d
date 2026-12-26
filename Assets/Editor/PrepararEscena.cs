using LightWars.AR;
using LightWars.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Pone PantallaCuentas y VistaAR en la escena abierta y desactiva la interfaz anterior.
    /// No borra nada y se puede deshacer con Ctrl+Z.
    /// </summary>
    public static class PrepararEscena
    {
        static readonly string[] InterfazAnterior = { "Canvas", "ControladorSupabase" };

        [MenuItem("LightWars/Preparar escena")]
        public static void Preparar()
        {
            var escena = EditorSceneManager.GetActiveScene();
            Undo.SetCurrentGroupName("Preparar escena LightWars");

            foreach (var objeto in escena.GetRootGameObjects())
            {
                if (System.Array.IndexOf(InterfazAnterior, objeto.name) < 0 || !objeto.activeSelf)
                    continue;
                Undo.RecordObject(objeto, "Desactivar interfaz anterior");
                objeto.SetActive(false);
                Debug.Log($"Desactivado: {objeto.name}");
            }

            if (Object.FindAnyObjectByType<PantallaCuentas>() == null)
            {
                var pantalla = new GameObject("PantallaCuentas", typeof(PantallaCuentas));
                Undo.RegisterCreatedObjectUndo(pantalla, "Crear PantallaCuentas");
                Debug.Log("Creado: PantallaCuentas");
            }

            if (Object.FindAnyObjectByType<VistaAR>() == null)
                CrearVistaAR();

            EditorSceneManager.MarkSceneDirty(escena);
            Debug.Log("Escena lista. Guarda con Ctrl+S y pulsa Play.");
        }

        // ARCore arranca apagado: VistaAR lo enciende solo en teléfonos compatibles.
        static void CrearVistaAR()
        {
            var sesion = Object.FindAnyObjectByType<ARSession>(FindObjectsInactive.Include).gameObject;
            var origen = Object.FindAnyObjectByType<ColocarObjetoAR>(FindObjectsInactive.Include).gameObject;

            var vista = new GameObject("VistaAR", typeof(VistaAR));
            var camara = new GameObject("CamaraSimple", typeof(Camera), typeof(AudioListener), typeof(CamaraSimple));
            camara.tag = "MainCamera";
            camara.transform.SetParent(vista.transform, false);
            Undo.RegisterCreatedObjectUndo(vista, "Crear VistaAR");

            var datos = new SerializedObject(vista.GetComponent<VistaAR>());
            datos.FindProperty("sesionAR").objectReferenceValue = sesion;
            datos.FindProperty("origenAR").objectReferenceValue = origen;
            datos.FindProperty("camaraSimple").objectReferenceValue = camara.GetComponent<CamaraSimple>();
            datos.ApplyModifiedProperties();

            Undo.RecordObjects(new Object[] { sesion, origen }, "Apagar ARCore al inicio");
            sesion.SetActive(false);
            origen.SetActive(false);
            Debug.Log("Creado: VistaAR");
        }

        [MenuItem("LightWars/Preparar escena", validate = true)]
        static bool PuedePreparar() => !Application.isPlaying;
    }
}
