using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightWars.EditorTools
{
    /// <summary>El halo de lo que deslumbra y las esquinas algo más oscuras, para la calidad máxima (AjusteDeNitidez).</summary>
    public static class PrepararResplandor
    {
        const string Ruta = "Assets/Resources/Efectos/Resplandor.asset";

        [MenuItem("LightWars/Mapas/Resplandor")]
        public static void Preparar()
        {
            AssetDatabase.DeleteAsset(Ruta);
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, Ruta);
            T Poner<T>() where T : VolumeComponent
            {
                var pieza = perfil.Add<T>();
                pieza.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(pieza, perfil);
                return pieza;
            }
            var halo = Poner<Bloom>();
            halo.threshold.Override(1f);
            halo.intensity.Override(0.55f);
            halo.scatter.Override(0.66f);
            halo.clamp.Override(12f);
            halo.highQualityFiltering.Override(false);
            halo.maxIterations.Override(5);
            var esquinas = Poner<Vignette>();
            esquinas.intensity.Override(0.2f);
            esquinas.smoothness.Override(0.55f);
            // Cada material sale ya con sus colores terminados.
            Poner<Tonemapping>().mode.Override(TonemappingMode.None);
            EditorUtility.SetDirty(perfil);
            foreach (var material in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Modelos/Armas" }).Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))))
            {
                if (material.shader.name != "Universal Render Pipeline/Lit")
                    continue;
                PrepararArmas.SinSombraEncima(material);
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
