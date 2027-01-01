using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        const int Lado = 512, LadoMetal = 1024;

        /// <summary>De qué está hecho cada uno: cómo se parte el metal, sus colores y cómo se porta la luz que lleva dentro.</summary>
        sealed class Aspecto
        {
            public string corte;
            // El metal, la luz del fondo, la viva, lo que se enciende al disparar y el filo que coge de canto.
            public Color metal, honda, viva, ojos, filo;
            public float metros = 0.2f, metrosHumo = 0.24f, grieta = 0.1f, hueco = 0.85f, relieve = 0.8f, brasa = 0.14f, corre = 0.028f, metalico = 0.85f, chispa, latido;
            public int ladoHumo = 512;
        }

        static readonly Dictionary<string, Aspecto> Aspectos = new()
        {
            ["jade"] = new() { corte = "glifos", metros = 0.19f, grieta = 0.1f, hueco = 0.45f, relieve = 1.1f, corre = 0.012f, metalico = 0.5f, metal = new(0.06f, 0.078f, 0.068f), honda = new(0f, 0.09f, 0.035f), viva = new(0.13f, 1.05f, 0.38f), ojos = new(0.7f, 1.6f, 0.6f), filo = new(0.03f, 0.12f, 0.05f) },
            ["obsidiana"] = new() { corte = "facetas", metros = 0.3f, metrosHumo = 0.3f, grieta = 0.07f, hueco = 0.55f, relieve = 1.3f, brasa = 0.1f, corre = 0.016f, metal = new(0.03f, 0.026f, 0.042f), honda = new(0.05f, 0f, 0.14f), viva = new(0.55f, 0.16f, 1.25f), ojos = new(1.2f, 0.8f, 1.7f), filo = new(0.16f, 0.08f, 0.28f) },
            ["hielo"] = new() { corte = "facetas", metros = 0.22f, grieta = 0.12f, hueco = 1f, relieve = 1f, corre = 0.006f, metalico = 0.6f, metal = new(0.07f, 0.09f, 0.11f), honda = new(0f, 0.05f, 0.16f), viva = new(0.3f, 0.85f, 1.35f), ojos = new(1.1f, 1.4f, 1.7f), filo = new(0.14f, 0.26f, 0.36f) },
            ["magma"] = new() { corte = "corteza", metros = 0.2f, grieta = 0.13f, hueco = 0.55f, relieve = 1.2f, brasa = 0.2f, corre = 0.022f, metalico = 0.25f, metal = new(0.06f, 0.05f, 0.048f), honda = new(0.16f, 0.012f, 0f), viva = new(1.3f, 0.4f, 0.04f), ojos = new(1.7f, 1.1f, 0.4f), filo = new(0.1f, 0.03f, 0.01f) },
            ["dragon"] = new() { corte = "escamas", metros = 0.16f, metrosHumo = 0.22f, grieta = 0.1f, hueco = 0.75f, relieve = 1.1f, corre = 0.02f, metal = new(0.085f, 0.022f, 0.024f), honda = new(0.13f, 0.012f, 0f), viva = new(1.2f, 0.55f, 0.08f), ojos = new(1.7f, 1.15f, 0.25f), filo = new(0.18f, 0.04f, 0.03f) },
            ["galaxia"] = new() { corte = "remolino", metros = 0.3f, metrosHumo = 0.28f, grieta = 0.11f, hueco = 0.95f, corre = 0.014f, metal = new(0.042f, 0.042f, 0.062f), honda = new(0.03f, 0.03f, 0.24f), viva = new(0.9f, 0.32f, 1.1f), ojos = new(1.3f, 1.5f, 1.8f), filo = new(0.07f, 0.08f, 0.24f) },
            ["anima"] = new() { corte = "placas", ladoHumo = 1024, metal = new(0.055f, 0.058f, 0.066f), honda = new(0.005f, 0.07f, 0.11f), viva = new(0.22f, 1.15f, 1f), ojos = new(0.9f, 1.5f, 1.4f), filo = new(0.03f, 0.14f, 0.16f) },
            ["rayo"] = new() { corte = "vetas", metros = 0.26f, metrosHumo = 0.3f, grieta = 0.07f, hueco = 0.5f, relieve = 0.6f, corre = 0.07f, chispa = 1f, metal = new(0.058f, 0.058f, 0.066f), honda = new(0.02f, 0.03f, 0.13f), viva = new(1.1f, 0.8f, 0.26f), ojos = new(1.8f, 1.5f, 0.8f), filo = new(0.13f, 0.1f, 0.04f) },
            ["nucleo"] = new() { corte = "panal", metros = 0.17f, grieta = 0.065f, hueco = 0.5f, relieve = 1f, corre = 0.1f, latido = 1f, metal = new(0.066f, 0.07f, 0.06f), honda = new(0.03f, 0.08f, 0f), viva = new(0.42f, 0.95f, 0.05f), ojos = new(1f, 1.5f, 0.35f), filo = new(0.06f, 0.1f, 0.02f) },
            ["huesos"] = new() { corte = "huesos", metros = 0.2f, grieta = 0.045f, hueco = 0.42f, relieve = 1.3f, brasa = 0.07f, corre = 0.01f, metalico = 0.05f, metal = new(0.2f, 0.17f, 0.13f), honda = new(0.13f, 0.01f, 0f), viva = new(1.25f, 0.3f, 0.03f), ojos = new(1.8f, 0.9f, 0.25f), filo = new(0.05f, 0.03f, 0.02f) },
            ["vacio"] = new() { corte = "remolino", metros = 0.2f, metrosHumo = 0.26f, grieta = 0.09f, hueco = 1f, corre = 0.05f, brasa = 0.1f, metal = new(0.022f, 0.022f, 0.028f), honda = new(0.008f, 0.008f, 0.03f), viva = new(0.66f, 0.64f, 1.05f), ojos = new(1.6f, 1.55f, 1.8f), filo = new(0.3f, 0.28f, 0.44f) },
            ["eclipse"] = new() { corte = "tajos", metros = 0.24f, metrosHumo = 0.26f, grieta = 0.1f, hueco = 0.55f, relieve = 0.9f, corre = 0.012f, metal = new(0.048f, 0.034f, 0.037f), honda = new(0.12f, 0f, 0.008f), viva = new(1.25f, 0.05f, 0.05f), ojos = new(1.8f, 0.5f, 0.35f), filo = new(0.24f, 0.02f, 0.03f) }
        };

        static Material Hacer(string clave)
        {
            var suyo = Aspectos[clave];
            var (metal, humo, muestra) = ($"{Origen}metal_{suyo.corte}.png", $"{Origen}{clave}_humo.png", $"{Origen}{clave}.png");
            if (!File.Exists(metal))
                Dibujar(DibujosCamuflaje.Metal(suyo.corte), metal, LadoMetal, false);
            Dibujar(DibujosCamuflaje.Dentro(clave), humo, suyo.ladoHumo, false);
            var m = new Material(Shader.Find("LightWars/ArmaEpica")) { name = clave };
            m.SetTexture("_Placas", AssetDatabase.LoadAssetAtPath<Texture2D>(metal));
            m.SetTexture("_Humo", AssetDatabase.LoadAssetAtPath<Texture2D>(humo));
            foreach (var (cual, color) in new[] { ("_Oscuro", suyo.metal), ("_Honda", suyo.honda), ("_Viva", suyo.viva), ("_Ojos", suyo.ojos), ("_Filo", suyo.filo) })
                m.SetColor(cual, color);
            foreach (var (cual, cuanto) in new[] { ("_Metros", suyo.metros), ("_MetrosHumo", suyo.metrosHumo), ("_Grieta", suyo.grieta), ("_Hueco", suyo.hueco), ("_Relieve", suyo.relieve), ("_Brasa", suyo.brasa), ("_Corre", suyo.corre), ("_Metal", suyo.metalico), ("_Chispa", suyo.chispa), ("_Latido", suyo.latido) })
                m.SetFloat(cual, cuanto);
            Dibujar(DibujosCamuflaje.Muestra(m, suyo.corte, clave), muestra, Lado, true);
            m.SetTexture("_Patron", AssetDatabase.LoadAssetAtPath<Texture2D>(muestra));
            return m;
        }

        [MenuItem("LightWars/Preparar camuflajes")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            var elegidos = System.Environment.GetEnvironmentVariable("CAMU")?.Split(',');
            foreach (var camuflaje in CatalogoCamuflajes.Todos.Where(c => elegidos == null || elegidos.Contains(c.Clave)))
                Guardar(Hacer(camuflaje.Clave));
            Guardar(new Material(Shader.Find("LightWars/FotoCamuflada")) { name = "foto" });
            AssetDatabase.SaveAssets();
        }

        static void Dibujar(System.Func<float, float, Color> pintar, string ruta, int lado, bool deColor)
        {
            var puntos = new Color[lado * lado];
            Parallel.For(0, lado, y =>
            {
                for (var x = 0; x < lado; x++)
                    puntos[y * lado + x] = pintar((x + 0.5f) / lado, (y + 0.5f) / lado);
            });
            var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
            textura.SetPixels(puntos);
            File.WriteAllBytes(ruta, textura.EncodeToPNG());
            Object.DestroyImmediate(textura);
            AssetDatabase.ImportAsset(ruta);

            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            // La cuarta cifra no es transparencia.
            importador.alphaIsTransparency = false;
            importador.sRGBTexture = deColor;
            importador.maxTextureSize = lado;
            importador.wrapMode = TextureWrapMode.Repeat;
            importador.anisoLevel = 4;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = lado, format = deColor ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4 });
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
