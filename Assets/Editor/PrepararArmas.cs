using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Monta los modelos de Assets/Modelos/Armas en prefabs listos para el juego (Assets/Resources/Armas).
    /// Solo hay que repetirlo desde el menú si cambia un modelo, una textura o una medida de aquí.
    /// </summary>
    public static class PrepararArmas
    {
        const string Origen = "Assets/Modelos/Armas/";
        const string Destino = "Assets/Resources/Armas/";
        const float AltoSobreLaMano = 0.1f;

        [MenuItem("LightWars/Preparar armas")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            AssetDatabase.Refresh();
            foreach (var ruta in Directory.GetFiles(Origen, "*.png"))
                AjustarTextura(ruta);
            var fuego = MaterialFuego();

            // Largo en metros, como las armas de verdad, y cuánto queda la culata por detrás de la mano.
            Montar("rifle", "rifle.obj", 0f, 1.02f, 0.38f, fuego, "Cargador", _ => "rifle");
            Montar("uzi", "uzi.obj", 0f, 0.36f, 0.1f, fuego, "Cargador", _ => "uzi");
            Montar("escopeta", "escopeta.obj", 0f, 1.1f, 0.4f, fuego, "Corredera", _ => "escopeta");
            Montar("ak47", "ak47.fbx", 90f, 0.88f, 0.3f, fuego, "Magazine",
                material => material.StartsWith("Ammunition") ? "ak47_cargador" : "ak47");
            Montar("m4", "m4.fbx", 180f, 0.84f, 0.3f, fuego, "Magazine", _ => "m4");
            AssetDatabase.SaveAssets();
        }

        static void AjustarTextura(string ruta)
        {
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            var esRelieve = ruta.EndsWith("_relieve.png");
            importador.textureType = esRelieve ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importador.sRGBTexture = !esRelieve && !ruta.EndsWith("_metal.png");
            importador.maxTextureSize = 1024;
            // El color es lo que más se mira; el brillo y el relieve aguantan la mitad de datos.
            var formato = ruta.EndsWith("_color.png") ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = formato });
            importador.SaveAndReimport();
        }

        static void Montar(string clave, string archivo, float giro, float largo, float culata, Material fuego,
            string parteMovil, Func<string, string> texturas)
        {
            var raiz = new GameObject(clave);
            var modelo = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Origen + archivo), raiz.transform);
            modelo.name = "Modelo";
            modelo.transform.localRotation = Quaternion.Euler(0f, giro, 0f) * modelo.transform.localRotation;

            var materiales = new Dictionary<string, Material>();
            var piezas = modelo.GetComponentsInChildren<MeshRenderer>();
            foreach (var pieza in piezas)
            {
                pieza.sharedMaterials = pieza.sharedMaterials.Select(m =>
                {
                    var textura = texturas(m == null ? "" : m.name);
                    if (!materiales.TryGetValue(textura, out var material))
                        materiales[textura] = material = MaterialArma(textura);
                    return material;
                }).ToArray();
                pieza.shadowCastingMode = ShadowCastingMode.Off;
            }

            var caja = Medir(piezas);
            modelo.transform.localScale *= largo / caja.size.z;
            // El origen queda en la empuñadura, para que el arma gire en la mano. La mira, a la misma altura en todas.
            caja = Medir(piezas);
            modelo.transform.position -= new Vector3(caja.center.x, caja.max.y - AltoSobreLaMano, caja.min.z + culata);

            var movil = piezas.First(p => p.name.StartsWith(parteMovil)).transform;
            Agrupar(raiz.transform, movil, parteMovil == "Corredera" ? "Corredera" : "Cargador");

            var destello = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(destello.GetComponent<Collider>());
            destello.name = "Fogonazo";
            destello.transform.SetParent(raiz.transform, false);
            destello.transform.position = Boca(piezas);
            destello.transform.localScale = Vector3.one * 0.32f;
            destello.GetComponent<MeshRenderer>().sharedMaterial = fuego;
            destello.SetActive(false);

            Debug.Log($"ARMA {clave} caja {Medir(piezas).min:F3} a {Medir(piezas).max:F3} boca {Boca(piezas):F3} " +
                $"piezas {string.Join(",", piezas.Select(p => p.name))} " +
                $"triángulos {piezas.Sum(p => p.GetComponent<MeshFilter>().sharedMesh.triangles.Length) / 3}");
            PrefabUtility.SaveAsPrefabAsset(raiz, Destino + clave + ".prefab");
            Object.DestroyImmediate(raiz);
        }

        // Deja la pieza dentro de un nodo sin giro ni escala, para moverla en las direcciones del arma.
        static void Agrupar(Transform raiz, Transform pieza, string nombre)
        {
            var grupo = new GameObject(nombre).transform;
            grupo.SetParent(raiz, false);
            pieza.SetParent(grupo, true);
        }

        static Bounds Medir(IEnumerable<MeshRenderer> piezas)
        {
            var vertices = Vertices(piezas);
            var caja = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertice in vertices)
                caja.Encapsulate(vertice);
            return caja;
        }

        // La punta del cañón: el centro de lo que queda más adelante.
        static Vector3 Boca(IEnumerable<MeshRenderer> piezas)
        {
            var vertices = Vertices(piezas);
            var punta = vertices.Max(v => v.z);
            var borde = vertices.Where(v => v.z > punta - 0.004f).ToList();
            return new Vector3(borde.Average(v => v.x), borde.Average(v => v.y), punta + 0.01f);
        }

        static List<Vector3> Vertices(IEnumerable<MeshRenderer> piezas) => piezas
            .SelectMany(p => p.GetComponent<MeshFilter>().sharedMesh.vertices.Select(p.transform.TransformPoint)).ToList();

        static Material MaterialArma(string nombre)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", Textura(nombre + "_color"));
            material.SetTexture("_MetallicGlossMap", Textura(nombre + "_metal"));
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Smoothness", 1f);
            var relieve = Textura(nombre + "_relieve");
            if (relieve != null)
            {
                material.SetTexture("_BumpMap", relieve);
                material.EnableKeyword("_NORMALMAP");
            }
            // Algunos modelos tienen piezas de una sola cara.
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            return Guardar(material, nombre);
        }

        static Material MaterialFuego()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            material.SetTexture("_BaseMap", Textura("fogonazo"));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return Guardar(material, "fogonazo");
        }

        static Texture2D Textura(string nombre) => AssetDatabase.LoadAssetAtPath<Texture2D>(Origen + nombre + ".png");

        static Material Guardar(Material nuevo, string nombre)
        {
            var ruta = Origen + nombre + ".mat";
            var guardado = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (guardado == null)
            {
                AssetDatabase.CreateAsset(nuevo, ruta);
                return nuevo;
            }
            nuevo.name = nombre;
            EditorUtility.CopySerialized(nuevo, guardado);
            return guardado;
        }
    }
}
