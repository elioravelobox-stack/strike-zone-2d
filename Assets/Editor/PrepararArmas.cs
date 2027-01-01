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
    public static partial class PrepararArmas
    {
        const string Origen = "Assets/Modelos/Armas/";
        const string Destino = "Assets/Resources/Armas/";

        static readonly string[] Convertidas = { "vector", "mp5", "scar", "aug", "silencioso", "awp", "pesado", "tactico" };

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
            Montar("escopeta", "escopeta.obj", 0f, 1.1f, 0.325f, fuego, "Corredera", _ => "escopeta", null, 0.05f);
            Montar("ak47", "ak47.fbx", 90f, 0.88f, 0.3f, fuego, "Magazine",
                material => material.StartsWith("Ammunition") ? "ak47_cargador" : "ak47");
            Montar("m4", "m4.fbx", 180f, 0.84f, 0.3f, fuego, "Magazine", _ => "m4");
            Montar("escorpion", "escorpion.obj", 0f, 0.36f, 0.09f, fuego, "Cargador", _ => "escorpion");
            Montar("aguila", "aguila.fbx", 0f, 0.3f, 0.06f, fuego, "Magazine", _ => "aguila", AguilaEnSuFoto);
            Montar("francotirador", "francotirador.obj", 0f, 1.22f, 0.42f, fuego, "Cargador", _ => "francotirador", null, 0.19f, new Vector2(0f, 0f));

            // Las que pasan antes por Herramientas/armas/convertir.js ya vienen en metros y con la mano en su sitio.
            Montar("vector", "vector.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "vector");
            Montar("mp5", "mp5.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "mp5");
            Montar("scar", "scar.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "scar");
            Montar("silencioso", "silencioso.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "silencioso");
            Montar("aug", "aug.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "aug", null, 0f, new Vector2(-0.025f, 0.1f));
            Montar("awp", "awp.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "awp", null, 0f, new Vector2(-0.046f, 0.1f));
            Montar("pesado", "pesado.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "pesado", null, 0f, new Vector2(-0.056f, 0.148f));
            Montar("tactico", "tactico.obj", 0f, 0f, 0f, fuego, "Cargador", _ => "tactico", null, 0f, new Vector2(-0.087f, 0.122f));
            AssetDatabase.SaveAssets();
            PrepararAgarres.Preparar();
        }

        static void AjustarTextura(string ruta)
        {
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            var esRelieve = ruta.EndsWith("_relieve.png");
            importador.textureType = esRelieve ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importador.sRGBTexture = !esRelieve && !ruta.EndsWith("_metal.png");
            // Las que juntan dos fotos miden el doble de ancho.
            importador.GetSourceTextureWidthAndHeight(out var ancho, out var altura);
            var veces = Mathf.Max(1, ancho / altura);
            importador.maxTextureSize = 1024 * veces;
            // El color es lo que más se mira, y el relieve lo que da el detalle; el brillo aguanta la mitad de lado.
            // Medido: con 8x8, estos colores pierden mucho más que los demás.
            var delicado = new[] { "ak47_color", "uzi_color", "escorpion_color", "francotirador_color" }.Contains(Path.GetFileNameWithoutExtension(ruta))
                || Convertidas.Any(c => Path.GetFileName(ruta).StartsWith(c + "_"));
            var formato = delicado ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8;
            var lado = (ruta.EndsWith("_metal.png") ? 512 : 1024) * veces;
            var suyo = importador.GetPlatformTextureSettings("Android");
            var lista = suyo.overridden && suyo.format == formato && suyo.maxTextureSize == lado;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = lado, format = formato, compressionQuality = 100 });
            if (!lista)
                importador.SaveAndReimport();
        }

        /// <param name="alto">Lo que sube por encima de la mano, con su mira.</param>
        /// <param name="enSuFoto">Dónde cae cada material dentro de la foto común, cuando el modelo traía una por pieza.</param>
        /// <param name="largo">Cero si el modelo ya viene en metros y con la mano en el origen.</param>
        /// <param name="catalejo">Solo si trae su mira telescópica: dónde queda el cristal de atrás, (z, y). En cero, se busca.</param>
        static void Montar(string clave, string archivo, float giro, float largo, float culata, Material fuego,
            string parteMovil, Func<string, string> texturas, Func<string, Rect> enSuFoto = null, float alto = 0.1f, Vector2? catalejo = null)
        {
            var elegidas = Environment.GetEnvironmentVariable("ARMAS")?.Split(',');
            if (elegidas != null && !elegidas.Contains(clave))
                return;
            if (enSuFoto != null && AssetImporter.GetAtPath(Origen + archivo) is ModelImporter { isReadable: false } cerrado)
            {
                // Para juntar sus piezas hay que poder leerlas. Al juego solo van las mallas ya juntas.
                cerrado.isReadable = true;
                cerrado.SaveAndReimport();
            }
            var raiz = new GameObject(clave);
            var modelo = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Origen + archivo), raiz.transform);
            modelo.name = "Modelo";
            modelo.transform.localRotation = Quaternion.Euler(0f, giro, 0f) * modelo.transform.localRotation;

            var materiales = new Dictionary<string, Material>();
            if (enSuFoto != null)
                Fundir(modelo.transform, clave, enSuFoto);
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

            if (largo > 0f)
            {
                modelo.transform.localScale *= largo / Medir(piezas).size.z;
                // El origen queda en la empuñadura, para que el arma gire en la mano. La mira, a la misma altura en todas.
                var caja = Medir(piezas);
                modelo.transform.position -= new Vector3(caja.center.x, caja.max.y - alto, caja.min.z + culata);
            }

            var movil = piezas.First(p => p.name.StartsWith(parteMovil)).transform;
            Agrupar(raiz.transform, movil, parteMovil == "Corredera" ? "Corredera" : "Cargador");
            // La parte de arriba de la pistola, que va y viene con cada disparo.
            if (piezas.FirstOrDefault(p => p.name == "Carro") is { } carro)
                Agrupar(raiz.transform, carro.transform, "Carro");

            var destello = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(destello.GetComponent<Collider>());
            destello.name = "Fogonazo";
            destello.transform.SetParent(raiz.transform, false);
            destello.transform.position = Boca(piezas);
            destello.transform.localScale = Vector3.one * 0.32f;
            destello.GetComponent<MeshRenderer>().sharedMaterial = fuego;
            destello.SetActive(false);

            if (catalejo is { } cristal)
                PonerCatalejo(raiz.transform, piezas, cristal);
            else
                PonerVisor(raiz.transform, piezas, clave is "uzi" or "escorpion" or "mp5" ? 0.02f : clave == "aguila" ? 0.09f : 0.06f);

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

        /// <summary>Este fusil ya trae su mira telescópica: solo se apunta dónde queda el ojo.</summary>
        static void PonerCatalejo(Transform raiz, MeshRenderer[] piezas, Vector2 cristal)
        {
            var visor = new GameObject("Visor").transform;
            visor.SetParent(raiz, false);
            if (cristal == Vector2.zero)
            {
                // El tubo es lo más alto del arma; su lente trasera, lo que queda más atrás a esa altura.
                var techo = Medir(piezas).max.y;
                var tubo = Vertices(piezas).Where(v => v.y > techo - 0.05f).ToList();
                cristal = new Vector2(tubo.Min(v => v.z), (tubo.Max(v => v.y) + tubo.Min(v => v.y)) / 2f);
            }
            visor.localPosition = new Vector3(0f, cristal.y, cristal.x);
            Debug.Log($"VISOR {raiz.name} centro {visor.localPosition:F3}");
        }

        // --- Pistola ----------------------------------------------------------------------

        // Las siete fotos de la pistola van juntas en una: arriba el carro y el armazón; abajo las cachas y, en cuartos, lo demás.
        static Rect AguilaEnSuFoto(string material)
        {
            var m = material.ToLowerInvariant();
            return m.Contains("slide") ? new Rect(0f, 0.5f, 0.5f, 0.5f) : m.Contains("frame") ? new Rect(0.5f, 0.5f, 0.5f, 0.5f)
                : m.Contains("grip") ? new Rect(0f, 0f, 0.5f, 0.5f) : m.Contains("magazine") ? new Rect(0.5f, 0.25f, 0.25f, 0.25f)
                : m.Contains("barrel") ? new Rect(0.75f, 0.25f, 0.25f, 0.25f) : m.Contains("accessor") ? new Rect(0.5f, 0f, 0.25f, 0.25f)
                : new Rect(0.75f, 0f, 0.25f, 0.25f);
        }

        /// <summary>Junta las piezas sueltas en tres mallas, Cuerpo, Carro y Magazine, con un solo material.</summary>
        static void Fundir(Transform modelo, string clave, Func<string, Rect> enSuFoto)
        {
            var piezas = modelo.GetComponentsInChildren<Renderer>();
            var grupos = new Dictionary<string, List<CombineInstance>>();
            foreach (var pieza in piezas)
            {
                var materiales = pieza.sharedMaterials;
                Debug.Log($"ARMA {clave} trozo {pieza.name}: {string.Join(", ", materiales.Select(m => m == null ? "-" : m.name))} caja {pieza.bounds.min:F3} {pieza.bounds.max:F3}");
                var entera = pieza is SkinnedMeshRenderer conHuesos ? Quieta(conHuesos) : pieza.GetComponent<MeshFilter>().sharedMesh;
                for (var s = 0; s < entera.subMeshCount; s++)
                {
                    var nombre = materiales[Mathf.Min(s, materiales.Length - 1)] == null ? "" : materiales[Mathf.Min(s, materiales.Length - 1)].name;
                    var (n, sitio) = (nombre.ToLowerInvariant(), enSuFoto(nombre));
                    // Las balas van dentro del cargador: no se ven.
                    if (n.Contains("bullet"))
                        continue;
                    var malla = Object.Instantiate(entera);
                    malla.uv = malla.uv.Select(uv => new Vector2(sitio.x + Mathf.Repeat(uv.x, 1.0001f) * sitio.width, sitio.y + Mathf.Repeat(uv.y, 1.0001f) * sitio.height)).ToArray();
                    var grupo = n.Contains("slide") ? "Carro" : n.Contains("magazine") ? "Magazine" : "Cuerpo";
                    if (!grupos.TryGetValue(grupo, out var lista))
                        grupos[grupo] = lista = new List<CombineInstance>();
                    lista.Add(new CombineInstance
                    {
                        mesh = malla, subMeshIndex = s,
                        transform = modelo.worldToLocalMatrix * (pieza is SkinnedMeshRenderer { sharedMesh: { bindposeCount: > 0 } } ? Matrix4x4.identity : pieza.transform.localToWorldMatrix)
                    });
                }
            }
            foreach (Transform hijo in modelo.Cast<Transform>().ToArray())
                Object.DestroyImmediate(hijo.gameObject);
            foreach (var propio in modelo.GetComponents<Component>().Where(c => c is not Transform).OrderBy(c => c is MeshFilter).ToArray())
                Object.DestroyImmediate(propio);
            foreach (var (grupo, lista) in grupos)
            {
                var malla = Juntar(lista);
                malla.name = $"{clave}_{grupo}";
                Debug.Log($"ARMA {malla.name}: {malla.vertexCount} puntos, {malla.triangles.Length / 3} triángulos");
                MeshUtility.Optimize(malla);
                MeshUtility.SetMeshCompression(malla, ModelImporterMeshCompression.Medium);
                var ruta = $"{Origen}{malla.name}.asset";
                AssetDatabase.DeleteAsset(ruta);
                AssetDatabase.CreateAsset(malla, ruta);
                var pieza = new GameObject(grupo, typeof(MeshFilter), typeof(MeshRenderer));
                pieza.transform.SetParent(modelo, false);
                pieza.GetComponent<MeshFilter>().sharedMesh = malla;
            }
        }

        static Mesh Juntar(List<CombineInstance> trozos)
        {
            var (puntos, normales, tangentes, dibujo, triangulos) = (new List<Vector3>(), new List<Vector3>(), new List<Vector4>(), new List<Vector2>(), new List<int>());
            foreach (var trozo in trozos)
            {
                var (p, n, t, uv) = (trozo.mesh.vertices, trozo.mesh.normals, trozo.mesh.tangents, trozo.mesh.uv);
                var nuevo = new Dictionary<int, int>();
                foreach (var v in trozo.mesh.GetTriangles(trozo.subMeshIndex))
                {
                    if (!nuevo.TryGetValue(v, out var i))
                    {
                        nuevo[v] = i = puntos.Count;
                        puntos.Add(trozo.transform.MultiplyPoint3x4(p[v]));
                        normales.Add(trozo.transform.MultiplyVector(n[v]).normalized);
                        var g = trozo.transform.MultiplyVector(t[v]).normalized;
                        tangentes.Add(new Vector4(g.x, g.y, g.z, t[v].w));
                        dibujo.Add(uv[v]);
                    }
                    triangulos.Add(i);
                }
            }
            var malla = new Mesh();
            malla.SetVertices(puntos);
            malla.SetNormals(normales);
            malla.SetTangents(tangentes);
            malla.SetUVs(0, dibujo);
            malla.SetTriangles(triangulos, 0);
            return malla;
        }

        /// <summary>Una malla con huesos, tal como está ahora y medida en el mundo. Sin huesos, la misma que trae.</summary>
        static Mesh Quieta(SkinnedMeshRenderer piel)
        {
            var malla = piel.sharedMesh;
            if (malla.bindposeCount == 0)
                return malla;
            var huesos = piel.bones.Select((b, i) => b.localToWorldMatrix * malla.bindposes[i]).ToArray();
            var pesos = malla.boneWeights;
            Vector3 Mover(int v, Func<Matrix4x4, Vector3> con) => con(huesos[pesos[v].boneIndex0]) * pesos[v].weight0 + con(huesos[pesos[v].boneIndex1]) * pesos[v].weight1
                + con(huesos[pesos[v].boneIndex2]) * pesos[v].weight2 + con(huesos[pesos[v].boneIndex3]) * pesos[v].weight3;
            var (puntos, normales, tangentes) = (malla.vertices, malla.normals, malla.tangents);
            var copia = Object.Instantiate(malla);
            copia.vertices = puntos.Select((p, v) => Mover(v, m => m.MultiplyPoint3x4(p))).ToArray();
            copia.normals = normales.Select((n, v) => Mover(v, m => m.MultiplyVector(n)).normalized).ToArray();
            copia.tangents = tangentes.Select((t, v) => { var g = Mover(v, m => m.MultiplyVector(t)).normalized; return new Vector4(g.x, g.y, g.z, t.w); }).ToArray();
            copia.boneWeights = null;
            copia.bindposes = null;
            copia.RecalculateBounds();
            return copia;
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

        // El cuerpo de quien juega, que no se ve en primera persona, le echaría su sombra encima.
        internal static void SinSombraEncima(Material material)
        {
            material.SetFloat("_ReceiveShadows", 0f);
            material.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        }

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
            SinSombraEncima(material);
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
