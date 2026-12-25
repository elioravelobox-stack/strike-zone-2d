using LightWars.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Pone PantallaCuentas en la escena abierta y desactiva la interfaz anterior.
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

            EditorSceneManager.MarkSceneDirty(escena);
            Debug.Log("Escena lista. Guarda con Ctrl+S y pulsa Play.");
        }

        [MenuItem("LightWars/Preparar escena", validate = true)]
        static bool PuedePreparar() => !Application.isPlaying;
    }
}
