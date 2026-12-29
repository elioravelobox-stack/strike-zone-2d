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

            PonerVisor(raiz.transform, piezas, clave == "uzi" ? 0.02f : 0.06f);

            Debug.Log($"ARMA {clave} caja {Medir(piezas).min:F3} a {Medir(piezas).max:F3} boca {Boca(piezas):F3} " +
                $"piezas {string.Join(",", piezas.Select(p => p.name))} " +
                $"triángulos {piezas.Sum(p => p.GetComponent<MeshFilter>().sharedMesh.triangles.Length) / 3}");
            PrefabUtility.SaveAsPrefabAsset(raiz, Destino + clave + ".prefab");
            Object.DestroyImmediate(raiz);
        }

        // --- Visor de punto rojo ------------------------------------------------------

        // Medidas por dentro del marco, en metros.
        const float MedioAnchoVisor = 0.026f;
        const float MedioAltoVisor = 0.0205f;
        const float GruesoVisor = 0.003f;
        const float FondoVisor = 0.026f;

        /// <summary>El mismo en todas las armas, encima del cajón y por encima de sus miras de hierro.</summary>
        static void PonerVisor(Transform raiz, MeshRenderer[] piezas, float lugar)
        {
            var choques = piezas.Select(p => p.gameObject.AddComponent<MeshCollider>()).ToArray();
            Physics.SyncTransforms();
            float Techo(float z) => new[] { -0.008f, 0f, 0.008f }.Max(x =>
                Physics.Raycast(new Vector3(x, 1f, z), Vector3.down, out var toque, 2f) ? toque.point.y : -1f);
            var apoyo = Mathf.Max(Techo(lugar - 0.01f), Techo(lugar), Techo(lugar + 0.01f));
            var estorba = -1f;
            for (var z = lugar - 0.18f; z < Boca(piezas).z - 0.01f; z += 0.004f)
                estorba = Mathf.Max(estorba, Techo(z));
            foreach (var choque in choques)
                Object.DestroyImmediate(choque);

            var centro = Mathf.Max(apoyo + MedioAltoVisor + GruesoVisor + 0.006f, estorba + MedioAltoVisor * 0.75f);
            var visor = new GameObject("Visor").transform;
            visor.SetParent(raiz, false);
            visor.localPosition = new Vector3(0f, centro, lugar);
            Pieza(visor, "Marco", MallaDelMarco(), MaterialVisor("visor", false));
            // La base, desde el arma hasta el marco.
            var alto = centro - MedioAltoVisor - GruesoVisor - apoyo + 0.004f;
            var pie = Pieza(visor, "Pie", Resources.GetBuiltinResource<Mesh>("Cube.fbx"), MaterialVisor("visor", false));
            pie.localPosition = new Vector3(0f, -MedioAltoVisor - GruesoVisor - alto / 2f + 0.001f, 0f);
            pie.localScale = new Vector3(0.024f, alto, 0.05f);
            var lente = Pieza(visor, "Lente", Resources.GetBuiltinResource<Mesh>("Quad.fbx"), MaterialVisor("visor_lente", true));
            lente.localScale = new Vector3(MedioAnchoVisor * 2f, MedioAltoVisor * 2f, 1f);
            Debug.Log($"VISOR {raiz.name} apoyo {apoyo:F3} estorba {estorba:F3} centro {centro:F3}");
        }

        static Transform Pieza(Transform padre, string nombre, Mesh malla, Material material)
        {
            var pieza = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
            pieza.transform.SetParent(padre, false);
            pieza.GetComponent<MeshFilter>().sharedMesh = malla;
            var pintor = pieza.GetComponent<MeshRenderer>();
            (pintor.sharedMaterial, pintor.shadowCastingMode) = (material, ShadowCastingMode.Off);
            return pieza.transform;
        }

        // Un aro rectangular de esquinas redondeadas: por fuera, por dentro y los dos cantos.
        static Mesh MallaDelMarco()
        {
            const int PorEsquina = 5;
            const float Redondo = 0.007f;
            var borde = new List<Vector2>();
            for (var e = 0; e < 4; e++)
            for (var i = 0; i < PorEsquina; i++)
            {
                var a = (e + i / (PorEsquina - 1f)) * Mathf.PI / 2f;
                var esquina = new Vector2(e is 0 or 3 ? 1f : -1f, e < 2 ? 1f : -1f);
                borde.Add(Vector2.Scale(esquina, new Vector2(MedioAnchoVisor - Redondo, MedioAltoVisor - Redondo))
                    + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Redondo);
            }
            var (puntos, triangulos) = (new List<Vector3>(), new List<int>());
            void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var n = puntos.Count;
                puntos.AddRange(new[] { a, b, c, d });
                triangulos.AddRange(new[] { n, n + 2, n + 1, n, n + 3, n + 2 });
            }
            for (var i = 0; i < borde.Count; i++)
            {
                var (p, q) = (borde[i], borde[(i + 1) % borde.Count]);
                Vector2 Fuera(Vector2 v) => v + v.normalized * (GruesoVisor * 1.25f);
                Vector3 En(Vector2 v, float z) => new(v.x, v.y, z);
                const float D = FondoVisor / 2f;
                Cara(En(Fuera(p), -D), En(Fuera(p), D), En(Fuera(q), D), En(Fuera(q), -D));
                Cara(En(p, D), En(p, -D), En(q, -D), En(q, D));
                Cara(En(p, -D), En(Fuera(p), -D), En(Fuera(q), -D), En(q, -D));
                Cara(En(Fuera(p), D), En(p, D), En(q, D), En(Fuera(q), D));
            }
            var malla = new Mesh { name = "visor" };
            malla.SetVertices(puntos);
            malla.SetTriangles(triangulos, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            const string ruta = Origen + "visor.asset";
            var guardada = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            if (guardada == null)
            {
                AssetDatabase.CreateAsset(malla, ruta);
                return malla;
            }
            EditorUtility.CopySerialized(malla, guardada);
            return guardada;
        }

        static Material MaterialVisor(string nombre, bool cristal)
        {
            var material = cristal ? new Material(MaterialFuego()) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (cristal)
            {
                // Suma un reflejo azulado muy leve.
                material.SetTexture("_BaseMap", null);
                material.SetColor("_BaseColor", new Color(0.03f, 0.055f, 0.075f));
                return Guardar(material, nombre);
            }
            material.SetColor("_BaseColor", new Color(0.03f, 0.032f, 0.036f));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.35f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            return Guardar(material, nombre);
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
