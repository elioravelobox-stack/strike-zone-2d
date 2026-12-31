using System;
using System.Reflection;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Varias herramientas seguidas sin volver a abrir Unity: TAREAS="PrepararResplandor.Preparar,Nevado.Construir" y
    /// -executeMethod LightWars.EditorTools.Tareas.Hacer.
    /// </summary>
    public static class Tareas
    {
        public static void Hacer()
        {
            foreach (var tarea in Environment.GetEnvironmentVariable("TAREAS").Split(','))
            {
                var partes = tarea.Trim().Split('.');
                var metodo = Type.GetType("LightWars.EditorTools." + partes[0])?.GetMethod(partes[1], BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null)
                    ?? throw new ArgumentException("No existe " + tarea);
                UnityEngine.Debug.Log($"MAPA --- {tarea}");
                metodo.Invoke(null, null);
            }
        }
    }
}
