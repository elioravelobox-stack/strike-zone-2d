using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// El detector de personas corre en el procesador. Los shaders del paquete de IA solo sirven para
    /// correrlo en la tarjeta gráfica: compilarlos alarga mucho la compilación y engorda el APK.
    /// </summary>
    sealed class QuitarShadersIA : IPreprocessShaders, IPreprocessComputeShaders
    {
        // El primero de todos, para que ningún otro filtro trabaje sobre variantes que se van a descartar.
        public int callbackOrder => int.MinValue;

        public void OnProcessShader(Shader shader, ShaderSnippetData fragmento, IList<ShaderCompilerData> variantes)
        {
            if (EsDeIA(shader))
                variantes.Clear();
        }

        public void OnProcessComputeShader(ComputeShader shader, string funcion, IList<ShaderCompilerData> variantes)
        {
            if (EsDeIA(shader))
                variantes.Clear();
        }

        static bool EsDeIA(Object shader) =>
            AssetDatabase.GetAssetPath(shader).StartsWith("Packages/com.unity.ai.inference/");
    }
}
