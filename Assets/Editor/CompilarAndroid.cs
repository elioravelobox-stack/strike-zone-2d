using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;

namespace LightWars.EditorTools
{
    /// <summary>Deja el proyecto listo para AR en Android y compila Builds/JuegoAR.apk.</summary>
    public static class CompilarAndroid
    {
        const string Escena = "Assets/Scenes/SampleScene.unity";
        const string Salida = "Builds/JuegoAR.apk";
        // GitHub no guarda archivos más grandes dentro de git. Si se pasa, Herramientas/publicar.sh usa su almacén de archivos grandes,
        // que tiene un cupo de descargas al mes: conviene no llegar.
        const long BytesComoMucho = 100L * 1024 * 1024;
        const string IdPlantilla = "com.UnityTechnologies.URPBlank";
        const string IdJuego = "com.elioravelobox.juegoar";

        static readonly string[] Renderers =
        {
            "Assets/Settings/Mobile_Renderer.asset",
            "Assets/Settings/PC_Renderer.asset"
        };

        [MenuItem("LightWars/Compilar APK")]
        public static void DesdeMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (Compilar())
                EditorUtility.RevealInFinder(Salida);
        }

        /// <summary>Para Unity.exe -batchmode -executeMethod.</summary>
        public static void DesdeConsola()
        {
            try
            {
                EditorApplication.Exit(Compilar() ? 0 : 1);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(2);
            }
        }

        static bool Compilar()
        {
            Configurar();

            Directory.CreateDirectory(Path.GetDirectoryName(Salida));
            var reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Escena },
                locationPathName = Salida,
                target = BuildTarget.Android,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { QuitarAppUI.Marca }
            });

            var r = reporte.summary;
            Debug.Log($"RESULTADO_APK {r.result} errores={r.totalErrors} MB={r.totalSize / 1048576} minutos={r.totalTime.TotalMinutes:F1}");
            if (r.result != BuildResult.Succeeded)
                return false;
            var sobra = new FileInfo(Salida).Length - BytesComoMucho;
            if (sobra > 0)
                Debug.LogWarning($"RESULTADO_APK pasa en {sobra} bytes de lo que cabe en git: irá al almacén de archivos grandes de GitHub");
            return true;
        }

        static void Configurar()
        {
            var android = NamedBuildTarget.Android;
            if (PlayerSettings.GetApplicationIdentifier(android) == IdPlantilla)
                PlayerSettings.SetApplicationIdentifier(android, IdJuego);

            // Siempre de lado, desde que se abre. Da igual hacia qué lado se tumbe el teléfono, aunque tenga el giro bloqueado.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.autoRotationBehavior = AndroidAutoRotationBehavior.Sensor;
            // Opcional: la app también se instala y funciona en teléfonos sin ARCore.
            var arcore = ARCoreSettings.GetOrCreateSettings();
            arcore.requirement = ARCoreSettings.Requirement.Optional;
            arcore.depth = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arcore);

            // ARMv7 cubre los teléfonos económicos con Android de 32 bits.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            // Con Vulkan, ARCore exige Android 10. OpenGL ES 3 permite llegar hasta Android 8.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            // Genera menos código C++: compila antes y con menos memoria.
            PlayerSettings.SetIl2CppCodeGeneration(android, Il2CppCodeGeneration.OptimizeSize);
            EditorUserBuildSettings.buildAppBundle = false;

            foreach (var ruta in Renderers)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ruta);
                // Dibuja la imagen de la cámara detrás de la escena. Sin ella el fondo sale negro.
                AgregarFeature<ARBackgroundRendererFeature>(renderer);
                // Solo hace falta con Vulkan; queda puesta por si se vuelve a activar.
                AgregarFeature<ARCommandBufferSupportRendererFeature>(renderer);
            }

            var escena = EditorSceneManager.OpenScene(Escena);
            PrepararEscena.Preparar();
            EditorSceneManager.SaveScene(escena);
            AssetDatabase.SaveAssets();
        }

        // Mismo procedimiento que el botón "Add Renderer Feature" de URP.
        static void AgregarFeature<T>(ScriptableRendererData renderer) where T : ScriptableRendererFeature
        {
            if (renderer.rendererFeatures.Exists(f => f is T))
                return;

            var feature = ScriptableObject.CreateInstance<T>();
            feature.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(feature, renderer);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);

            var datos = new SerializedObject(renderer);
            var lista = datos.FindProperty("m_RendererFeatures");
            lista.arraySize++;
            lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = feature;
            var mapa = datos.FindProperty("m_RendererFeatureMap");
            mapa.arraySize++;
            mapa.GetArrayElementAtIndex(mapa.arraySize - 1).longValue = id;
            datos.ApplyModifiedProperties();

            EditorUtility.SetDirty(renderer);
            Debug.Log($"Añadido {typeof(T).Name} a {renderer.name}");
        }
    }
}
