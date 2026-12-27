using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace LightWars.EditorTools
{
    /// <summary>
    /// El paquete App UI llega con el de IA y solo lo usan sus ventanas del editor. Aquí se deja fuera del APK su librería
    /// nativa; su código lo quita <see cref="Marca"/>, que es como lo previó el propio paquete.
    /// </summary>
    sealed class QuitarAppUI : IPreprocessBuildWithReport
    {
        public const string Marca = "APP_UI_EDITOR_ONLY";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            foreach (var pieza in PluginImporter.GetImporters(report.summary.platform))
            {
                if (pieza.assetPath.StartsWith("Packages/com.unity.dt.app-ui/") && pieza.isNativePlugin)
                    pieza.SetIncludeInBuildDelegate(_ => false);
            }
        }
    }
}
