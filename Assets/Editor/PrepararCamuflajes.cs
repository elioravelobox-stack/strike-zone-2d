using System.IO;
using System.Threading.Tasks;
using LightWars.Combate;
using UnityEditor;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>Crea los dibujos (Assets/Modelos/Camuflajes) y los materiales (Assets/Resources/Camuflajes) de los camuflajes.</summary>
    public static class PrepararCamuflajes
    {
        const string Origen = "Assets/Modelos/Camuflajes/";
        const string Destino = "Assets/Resources/Camuflajes/";
        const int Lado = 512;

        /// <summary>Cómo es cada uno. En las parejas, primero el dibujo y después su parte especial: el oro o lo que se enciende.</summary>
        static void DarAspecto(Material m)
        {
            void Poner(float metros, float fuerza, Vector2 metal, Vector2 brillo, Vector2 luz, float late, float fondo, Color filo)
            {
                m.SetFloat("_Metros", metros);
                m.SetFloat("_Fuerza", fuerza);
                m.SetVector("_Metal", metal);
                m.SetVector("_Brillo", brillo);
                m.SetVector("_Luz", luz);
                m.SetFloat("_Late", late);
                m.SetFloat("_Fondo", fondo);
                m.SetColor("_Filo", filo);
            }
            switch (m.name)
            {
                case "jade":
                    Poner(0.17f, 1.05f, new(0f, 1f), new(0.85f, 0.85f), new(0.05f, 0.1f), 0f, 0f, new Color(0.15f, 0.5f, 0.35f));
                    m.SetFloat("_Hondo", 1.5f);
                    break;
                case "obsidiana":
                    Poner(0.26f, 1.15f, new(0.15f, 1f), new(0.95f, 0.85f), new(0.08f, 0.15f), 0f, 0f, new Color(0.35f, 0.2f, 0.65f));
                    break;
                case "hielo":
                    Poner(0.24f, 1f, new(0f, 0f), new(0.95f, 0.9f), new(0.06f, 0.75f), 0.35f, 0f, new Color(0.35f, 0.75f, 1f));
                    m.SetFloat("_Hondo", 2.1f);
                    break;
                case "magma":
                    Poner(0.24f, 1.1f, new(0f, 0f), new(0.35f, 0.3f), new(0f, 1.25f), 0.7f, 0f, new Color(0.45f, 0.1f, 0.02f));
                    break;
                case "dragon":
                    Poner(0.2f, 1.1f, new(0.35f, 1f), new(0.8f, 0.85f), new(0.04f, 0.1f), 0f, 0f, new Color(0.6f, 0.15f, 0.05f));
                    break;
                case "galaxia":
                    Poner(0.42f, 0.7f, new(0.2f, 0f), new(0.92f, 0.95f), new(0.3f, 1.3f), 0.3f, 0.05f, new Color(0.3f, 0.22f, 0.75f));
                    m.SetFloat("_Hondo", 3.1f);
                    break;
            }
        }

        [MenuItem("LightWars/Preparar camuflajes")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            foreach (var camuflaje in CatalogoCamuflajes.Todos)
            {
                var ruta = Origen + camuflaje.Clave + ".png";
                Dibujar(camuflaje.Clave, ruta);
                var material = new Material(Shader.Find("LightWars/ArmaMitica")) { name = camuflaje.Clave };
                material.SetTexture("_Patron", AssetDatabase.LoadAssetAtPath<Texture2D>(ruta));
                DarAspecto(material);
                Guardar(material);
            }
            Guardar(new Material(Shader.Find("LightWars/FotoCamuflada")) { name = "foto" });
            AssetDatabase.SaveAssets();
        }

        static void Dibujar(string clave, string ruta)
        {
            var puntos = new Color[Lado * Lado];
            Parallel.For(0, Lado, y =>
            {
                for (var x = 0; x < Lado; x++)
                    puntos[y * Lado + x] = DibujosCamuflaje.Pintar(clave, (x + 0.5f) / Lado, (y + 0.5f) / Lado);
            });
            var textura = new Texture2D(Lado, Lado, TextureFormat.RGBA32, false);
            textura.SetPixels(puntos);
            File.WriteAllBytes(ruta, textura.EncodeToPNG());
            Object.DestroyImmediate(textura);
            AssetDatabase.ImportAsset(ruta);

            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            // La cuarta cifra no es transparencia.
            importador.alphaIsTransparency = false;
            importador.wrapMode = TextureWrapMode.Repeat;
            importador.anisoLevel = 4;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = Lado, format = TextureImporterFormat.ASTC_6x6 });
            importador.SaveAndReimport();
        }

        static void Guardar(Material nuevo)
        {
            var ruta = Destino + nuevo.name + ".mat";
            var guardado = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (guardado == null)
                AssetDatabase.CreateAsset(nuevo, ruta);
            else
                EditorUtility.CopySerialized(nuevo, guardado);
        }
    }
}
