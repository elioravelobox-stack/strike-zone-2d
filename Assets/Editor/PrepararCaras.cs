using System;
using System.IO;
using System.Linq;
using LightWars.Combate;
using LightWars.Mapas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>Hace los retratos de la pantalla Personajes (Resources/Caras) con las mismas figuras 3D de la partida.</summary>
    public static class PrepararCaras
    {
        const string Destino = "Assets/Resources/Caras/";
        const int Ancho = 176, Alto = 256, Muestras = 3;

        [MenuItem("LightWars/Preparar caras")]
        public static void Preparar()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Directory.CreateDirectory(Destino);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Mapa.AlumbrarMenu();
            var camara = new GameObject("Camara").AddComponent<Camera>();
            (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane, camara.allowHDR) = (20f, 0.05f, 20f, false);
            (camara.clearFlags, camara.backgroundColor, camara.aspect) = (CameraClearFlags.SolidColor, Color.clear, Ancho / (float)Alto);
            var elegidos = Environment.GetEnvironmentVariable("OPS")?.Split(',');
            foreach (var personaje in CatalogoPersonajes.Todos.Where(p => elegidos == null || elegidos.Contains(p.Clave)))
            {
                var muneco = Muneco.Crear(personaje.Clave, CatalogoArmas.Buscar("uzi"), null, null, true);
                muneco.transform.rotation = Quaternion.Euler(0f, -24f, 0f);
                muneco.Posar();
                foreach (var aura in muneco.GetComponentsInChildren<Aura>())
                    aura.Visible = false;
                Posar(muneco);
                var cabeza = muneco.GetComponentsInChildren<Transform>().First(t => t.name == "Head").position;
                // Un poco desde abajo, que impone más.
                camara.transform.position = cabeza + new Vector3(0f, -0.06f, 2.05f);
                camara.transform.rotation = Quaternion.LookRotation(cabeza + new Vector3(0f, 0.02f, 0f) - camara.transform.position);
                Guardar(camara, Destino + personaje.Clave + ".png");
                Object.DestroyImmediate(muneco.gameObject);
            }
            Debug.Log("MIL caras listas");
        }

        /// <summary>Deja a un muñeco como quedaría en el juego sin tener que darle a reproducir.</summary>
        internal static void Posar(Muneco muneco)
        {
            var animador = muneco.GetComponent<Animator>();
            animador.Rebind();
            animador.Update(0.4f);
            typeof(Muneco).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(muneco, null);
        }

        static void Guardar(Camera camara, string ruta)
        {
            var (ancho, alto) = (Ancho * Muestras, Alto * Muestras);
            var destino = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camara.targetTexture = destino;
            camara.Render();
            camara.Render();
            RenderTexture.active = destino;
            var grande = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            grande.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            var puntos = grande.GetPixels();
            var foto = new Texture2D(Ancho, Alto, TextureFormat.RGBA32, false);
            for (var y = 0; y < Alto; y++)
            for (var x = 0; x < Ancho; x++)
            {
                var suma = Color.clear;
                for (var j = 0; j < Muestras; j++)
                for (var i = 0; i < Muestras; i++)
                    suma += puntos[(y * Muestras + j) * ancho + x * Muestras + i];
                // El borde sale mezclado con el fondo negro: se le devuelve su color.
                var a = suma.a;
                foto.SetPixel(x, y, a > 0.01f ? new Color(suma.r / a, suma.g / a, suma.b / a, a / (Muestras * Muestras)) : Color.clear);
            }
            File.WriteAllBytes(ruta, foto.EncodeToPNG());
            camara.targetTexture = null;
            RenderTexture.active = null;
            foreach (var objeto in new Object[] { grande, foto, destino })
                Object.DestroyImmediate(objeto);
            AssetDatabase.ImportAsset(ruta);
            var i2 = (TextureImporter)AssetImporter.GetAtPath(ruta);
            (i2.alphaIsTransparency, i2.wrapMode, i2.mipmapEnabled, i2.npotScale) = (true, TextureWrapMode.Clamp, false, TextureImporterNPOTScale.None);
            i2.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 256, format = TextureImporterFormat.ASTC_6x6 });
            i2.SaveAndReimport();
        }

        /// <summary>Solo los míticos, con sus fotos.</summary>
        public static void Miticos()
        {
            PrepararMilitares.MiticosYRetratos();
            Preparar();
        }

        /// <summary>Todos los personajes desde cero, con sus fotos para revisarlos.</summary>
        public static void Todo()
        {
            PrepararMunecos.Preparar();
            PrepararMilitares.Retratos();
            Preparar();
        }
    }
}
