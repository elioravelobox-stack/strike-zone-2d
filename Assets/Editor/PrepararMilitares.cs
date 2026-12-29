using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Mapas;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Une un cuerpo de la biblioteca Rocketbox (Assets/Modelos/Militares/LEEME.txt) al esqueleto del soldado, para que use las mismas
    /// animaciones, y junta sus fotos en una sola imagen. De él solo se quedan las manos y los antebrazos: son los que se ven en
    /// primera persona con los personajes que no traen guantes propios. Lo demás de aquí lo usan los legendarios.
    /// </summary>
    public static partial class PrepararMilitares
    {
        const string Taller = "Assets/Modelos/Militares/";
        const string Destino = "Assets/Resources/Munecos/";
        // Las fotos originales pesan mucho: se bajan aparte y no van con el proyecto.
        const string Fotos = "PruebasPC/rocketbox/";
        const string Soldado = "Assets/Modelos/Soldado/soldado.fbx";
        const int CarasDeLejos = 5200;
        const int AnchoFinal = 2048;
        const int AltoFinal = 1024;

        /// <summary>Tonos de una tela, de lo más oscuro a lo más claro de su dibujo.</summary>
        sealed class Tonos
        {
            readonly Color[] colores;
            public Tonos(params int[] rgb) =>
                colores = rgb.Select(c => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255)).Select(c => ((Color)c).linear).ToArray();

            public Color De(float claro)
            {
                var x = Mathf.Clamp01(claro) * (colores.Length - 1);
                var i = Mathf.Min((int)x, colores.Length - 2);
                return Color.Lerp(colores[i], colores[i + 1], Mathf.SmoothStep(0f, 1f, x - i));
            }
        }

        sealed class Militar
        {
            public string clave, modelo, prefijo;
            public Tonos tela, chaleco, guantes, botas;
            public Color borde;
            public float tenido = 0.9f;
            public bool gorra;
        }

        static readonly Militar[] Todos =
        {
            new() { clave = "manos", modelo = "Military_Male_03", prefijo = "sm004", tela = new(0x1b1f14, 0x39432a, 0x5c4c33, 0x8f8462),
                chaleco = new(0x15170f, 0x3b3f2c, 0x646850), guantes = new(0x0d0e0d, 0x2b2d29, 0x4b4d46), botas = new(0x1a130d, 0x4a3826, 0x7d6549), borde = new Color(0.9f, 0.75f, 0.45f) }
        };

        // De él son los guantes de los legendarios.
        static readonly Militar DeLosGuantesDe = new() { modelo = "Military_Male_01", prefijo = "sm002" };

        [MenuItem("LightWars/Preparar manos")]
        public static void Preparar()
        {
            var control = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Destino + "muneco.controller");
            var elegidos = Environment.GetEnvironmentVariable("OPS")?.Split(',');
            foreach (var militar in Todos.Where(m => elegidos == null || elegidos.Contains(m.clave)))
            {
                Armar(militar, control);
                SoloLasManos(militar.clave);
            }
            AssetDatabase.SaveAssets();
        }

        // Desde qué altura del antebrazo se guarda: Brazos.cs enseña algo menos.
        const float DesdeElAntebrazo = 0.42f;

        /// <summary>Tira el cuerpo y deja las manos, con el trozo de imagen que usan.</summary>
        static void SoloLasManos(string clave)
        {
            var ruta = $"{Destino}{clave}.prefab";
            var raiz = PrefabUtility.LoadPrefabContents(ruta);
            var muneco = raiz.GetComponent<Muneco>();
            muneco.Partes(out var piel, out _, out var derecho, out var izquierdo);
            var (malla, huesos) = (piel.sharedMesh, piel.bones);
            var (puntos, pesos, uv, triangulos) = (malla.vertices, malla.boneWeights, malla.uv, malla.triangles);
            var fotos = new[] { "_colores", "_relieve" }.Select(f => Leer($"{Taller}{clave}{f}.png")).ToArray();
            const int lado = 256;
            var (colores, relieve) = (new Color[lado * 2 * lado], new Color[lado * 2 * lado]);
            var quedan = new List<int>();
            foreach (var (brazo, cual) in new[] { (derecho, 0), (izquierdo, 1) })
            {
                Vector3 EnReposo(Transform hueso) => malla.bindposes[Array.IndexOf(huesos, hueso)].inverse.GetColumn(3);
                var (codo, eje) = (EnReposo(brazo[1]), EnReposo(brazo[2]) - EnReposo(brazo[1]));
                var suyos = new HashSet<int>(Enumerable.Range(0, huesos.Length).Where(h => huesos[h].IsChildOf(brazo[1])));
                bool Suyo(int v) => new[] { (pesos[v].boneIndex0, pesos[v].weight0), (pesos[v].boneIndex1, pesos[v].weight1), (pesos[v].boneIndex2, pesos[v].weight2), (pesos[v].boneIndex3, pesos[v].weight3) }
                    .Where(w => suyos.Contains(w.Item1)).Sum(w => w.Item2) > 0.5f && Vector3.Dot(puntos[v] - codo, eje) / eje.sqrMagnitude > DesdeElAntebrazo;
                var caras = Enumerable.Range(0, triangulos.Length / 3).Where(c => Enumerable.Range(0, 3).All(k => Suyo(triangulos[c * 3 + k]))).SelectMany(c => triangulos.Skip(c * 3).Take(3)).ToArray();
                var usados = caras.Distinct().ToArray();
                var (de, a) = (new Vector2(usados.Min(v => uv[v].x), usados.Min(v => uv[v].y)) - Vector2.one * 0.002f, new Vector2(usados.Max(v => uv[v].x), usados.Max(v => uv[v].y)) + Vector2.one * 0.002f);
                Debug.Log($"MIL {clave} mano {cual}: {caras.Length / 3} triángulos, imagen de {de} a {a}");
                foreach (var (foto, destino) in new[] { (fotos[0], colores), (fotos[1], relieve) })
                {
                    Color En(float x, float y)
                    {
                        x = Mathf.Clamp(x * foto.ancho - 0.5f, 0f, foto.ancho - 1.001f);
                        y = Mathf.Clamp(y * foto.alto - 0.5f, 0f, foto.alto - 1.001f);
                        var (i, j) = ((int)x, (int)y);
                        Color P(int px, int py) => foto.pixeles[py * foto.ancho + px];
                        return Color.Lerp(Color.Lerp(P(i, j), P(i + 1, j), x - i), Color.Lerp(P(i, j + 1), P(i + 1, j + 1), x - i), y - j);
                    }
                    for (var y = 0; y < lado; y++)
                    for (var x = 0; x < lado; x++)
                        destino[y * lado * 2 + cual * lado + x] = En(Mathf.Lerp(de.x, a.x, (x + 0.5f) / lado), Mathf.Lerp(de.y, a.y, (y + 0.5f) / lado));
                }
                foreach (var v in usados)
                    uv[v] = new Vector2((cual + (uv[v].x - de.x) / (a.x - de.x)) / 2f, (uv[v].y - de.y) / (a.y - de.y));
                quedan.AddRange(caras);
            }
            var manos = Object.Instantiate(malla);
            manos.uv = uv;
            piel.sharedMesh = Guardar(SoloLoUsado(manos, quedan), clave, "");
            var material = piel.sharedMaterial;
            material.SetTexture("_Colores", Imagen(clave + "_colores", colores, lado * 2, lado, true, TextureImporterFormat.ASTC_6x6));
            material.SetTexture("_Relieve", Imagen(clave + "_relieve", relieve, lado * 2, lado, false, TextureImporterFormat.ASTC_6x6, lado * 2));
            EditorUtility.SetDirty(material);
            muneco.DeLejos(null);
            raiz.GetComponent<Animator>().runtimeAnimatorController = null;
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
            PrefabUtility.UnloadPrefabContents(raiz);
            AssetDatabase.DeleteAsset($"{Taller}{clave}_lejos.asset");
        }

        // --- Cuerpo -----------------------------------------------------------------------

        static GameObject Abrir(string modelo)
        {
            var ruta = $"{Taller}{modelo}.fbx";
            var i = (ModelImporter)AssetImporter.GetAtPath(ruta);
            if (i.importAnimation || !i.isReadable || i.importTangents != ModelImporterTangents.CalculateMikk)
            {
                (i.importAnimation, i.animationType, i.materialImportMode, i.isReadable, i.optimizeGameObjects, i.importBlendShapes) =
                    (false, ModelImporterAnimationType.Generic, ModelImporterMaterialImportMode.None, true, false, false);
                i.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                (i.importNormals, i.importTangents) = (ModelImporterNormals.Import, ModelImporterTangents.CalculateMikk);
                i.SaveAndReimport();
            }
            return Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ruta));
        }

        /// <summary>El soldado tal como lo modelaron, con los brazos abiertos: la postura desde la que se mueven sus huesos.</summary>
        static GameObject EnReposo(out Dictionary<string, Transform> huesos)
        {
            var soldado = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Soldado));
            var lugares = new Dictionary<Transform, Matrix4x4>();
            foreach (var piel in soldado.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                for (var i = 0; i < piel.bones.Length; i++)
                    lugares.TryAdd(piel.bones[i], piel.transform.localToWorldMatrix * piel.sharedMesh.bindposes[i].inverse);
            }
            // De arriba abajo, para que mover un hueso no estropee los que ya están puestos.
            foreach (var hueso in soldado.GetComponentsInChildren<Transform>())
            {
                if (lugares.TryGetValue(hueso, out var m))
                    hueso.SetPositionAndRotation(m.GetPosition(), Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)));
            }
            huesos = soldado.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            return soldado;
        }

        static readonly (string suyo, string nuestro)[] Iguales =
        {
            ("Pelvis", "Hips"), ("Spine", "Abdomen"), ("Spine1", "Torso"), ("Spine2", "Chest"), ("Neck", "Neck"), ("Head", "Head"),
            ("L Clavicle", "Shoulder.L"), ("L UpperArm", "UpperArm.L"), ("L Forearm", "LowerArm.L"), ("L Hand", "Wrist.L"),
            ("R Clavicle", "Shoulder.R"), ("R UpperArm", "UpperArm.R"), ("R Forearm", "LowerArm.R"), ("R Hand", "Wrist.R"),
            ("L Thigh", "UpperLeg.L"), ("L Calf", "LowerLeg.L"), ("L Foot", "Foot.L"), ("R Thigh", "UpperLeg.R"), ("R Calf", "LowerLeg.R"), ("R Foot", "Foot.R")
        };

        // Estos los mueve la animación de sitio, no solo de giro: se quedan donde los tiene el soldado.
        static bool SeMueve(string hueso) => hueso is "Root" or "Body" or "Hips" or "Foot.L" or "Foot.R" || hueso.EndsWith("_end");

        static bool Sobra(string hueso) => hueso.StartsWith("PT.") || PrepararMunecos.EsDedo(hueso);

        static void Girar(Transform hueso, Vector3 desde, Vector3 hasta) => hueso.rotation = Quaternion.FromToRotation(desde, hasta) * hueso.rotation;

        /// <summary>Un cuerpo ya unido a los huesos del juego, a falta de su aspecto.</summary>
        sealed class Cuerpo
        {
            public GameObject raiz;
            public Transform[] huesos;
            public Dictionary<string, Transform> porNombre;
            public Mesh malla;
            /// <summary>De cada trozo de la malla original, cuál es su foto: body, head, helmet, equipment, combat_knife o pistol.</summary>
            public string[] fotos;
            public int[][] trozos;
            public Quaternion alFrente;
        }

        static Cuerpo Unir(string modelo, string nombre) => Unir(Abrir(modelo), nombre);

        static Cuerpo Unir(GameObject suyo, string nombre)
        {
            var piel = suyo.GetComponentInChildren<SkinnedMeshRenderer>();
            var s = suyo.GetComponentsInChildren<Transform>().GroupBy(t => t.name.Replace("Bip01 ", "")).ToDictionary(g => g.Key, g => g.First());
            var antes = piel.bones.ToDictionary(b => b, b => b.localToWorldMatrix);
            var soldado = EnReposo(out var h);

            // Se pone en la misma postura que el soldado en reposo.
            foreach (var lado in new[] { "L", "R" })
            {
                Vector3 Hacia(string a, string b) => h[b + "." + lado].position - h[a + "." + lado].position;
                var dedo = h.Values.First(t => t.name.StartsWith("Middle1") && t.name.EndsWith(lado));
                Girar(s[lado + " UpperArm"], s[lado + " Forearm"].position - s[lado + " UpperArm"].position, Hacia("UpperArm", "LowerArm"));
                Girar(s[lado + " Forearm"], s[lado + " Hand"].position - s[lado + " Forearm"].position, Hacia("LowerArm", "Wrist"));
                Girar(s[lado + " Hand"], s[lado + " Finger2"].position - s[lado + " Hand"].position, dedo.position - h["Wrist." + lado].position);
                // El tobillo, encima del sitio donde pisa el del soldado; el pie, mirando hacia donde el suyo.
                var punta = Vector3.ProjectOnPlane(h[$"Foot.{lado}_end"].position - h["Foot." + lado].position, Vector3.up).normalized;
                var pie = s[lado + " Foot"];
                var (alto, giro) = (pie.position.y, pie.rotation);
                var talon = h["Foot." + lado].position + punta * 0.055f;
                Muneco.Doblar(s[lado + " Thigh"], s[lado + " Calf"], pie, new Vector3(talon.x, alto, talon.z), h["LowerLeg." + lado].position
                    - (h["UpperLeg." + lado].position + h["Foot." + lado].position) / 2f + Vector3.forward * 0.05f);
                var suya = Vector3.ProjectOnPlane(giro * Quaternion.Inverse(pie.rotation) * (s[lado + " Toe0"].position - pie.position), Vector3.up);
                pie.rotation = Quaternion.FromToRotation(suya, punta) * giro;
            }

            // Los huesos nuevos giran como los del soldado, pero cada uno está en la articulación de este cuerpo.
            var deEl = Iguales.ToDictionary(p => p.nuestro, p => s[p.suyo]);
            var raiz = new GameObject(nombre);
            var copias = new Dictionary<string, Transform> { [""] = raiz.transform };
            void Copiar(Transform hueso, Transform padre)
            {
                if (Sobra(hueso.name) || hueso.GetComponent<Renderer>() != null)
                    return;
                var copia = copias[hueso.name] = new GameObject(hueso.name).transform;
                copia.SetParent(padre, false);
                copia.localScale = hueso.localScale;
                copia.SetPositionAndRotation(!SeMueve(hueso.name) && deEl.TryGetValue(hueso.name, out var igual) ? igual.position : hueso.position, hueso.rotation);
                if (hueso.name.StartsWith("LowerLeg") && hueso.name.EndsWith("_end"))
                    copia.position = h[hueso.name.Replace("LowerLeg", "Foot").Replace("_end", "")].position;
                foreach (Transform hijo in hueso)
                    Copiar(hijo, copia);
            }
            foreach (Transform hijo in soldado.transform)
                Copiar(hijo, raiz.transform);
            foreach (var lado in new[] { "L", "R" })
            for (var d = 0; d < 5; d++)
            {
                var padre = copias["Wrist." + lado];
                foreach (var parte in new[] { "", "1", "2" })
                {
                    var igual = s[$"{lado} Finger{d}{parte}"];
                    var copia = copias[$"Dedo{d}{parte}.{lado}"] = new GameObject($"Dedo{d}{parte}.{lado}").transform;
                    copia.SetParent(padre, false);
                    copia.SetPositionAndRotation(igual.position, igual.rotation);
                    deEl[copia.name] = igual;
                    padre = copia;
                }
            }

            // Quien no tiene pareja, como los de la cara o la punta del pie, va con el primero de arriba que sí.
            var pareja = deEl.ToDictionary(p => p.Value, p => p.Key);
            string De(Transform hueso)
            {
                while (!pareja.ContainsKey(hueso))
                    hueso = hueso.parent;
                return pareja[hueso];
            }
            var usados = deEl.Keys.ToArray();
            var numero = usados.Select((n, i) => (n, i)).ToDictionary(p => p.n, p => p.i);
            var malla = Object.Instantiate(piel.sharedMesh);
            var suyos = piel.bones.Select(b => numero[De(b)]).ToArray();
            malla.boneWeights = malla.boneWeights.Select(w => Juntar(w, suyos)).ToArray();
            // Del modelo original en su postura a cada hueso nuevo: así no se pierde nada por el camino.
            var quieta = piel.transform.localToWorldMatrix;
            malla.bindposes = usados.Select(n => copias[n].worldToLocalMatrix * deEl[n].localToWorldMatrix * antes[deEl[n]].inverse * quieta).ToArray();

            var fotos = Enumerable.Range(0, malla.subMeshCount).Select(i => piel.sharedMaterials[i] == null ? "" : piel.sharedMaterials[i].name).ToArray();
            var trozos = Enumerable.Range(0, malla.subMeshCount).Select(i => malla.GetTriangles(i)).ToArray();
            Object.DestroyImmediate(soldado);
            Object.DestroyImmediate(suyo);
            return new Cuerpo { raiz = raiz, huesos = usados.Select(n => copias[n]).ToArray(), porNombre = copias, malla = malla, fotos = fotos, trozos = trozos };
        }

        static BoneWeight Juntar(BoneWeight w, int[] nuevos)
        {
            var juntos = new[] { (nuevos[w.boneIndex0], w.weight0), (nuevos[w.boneIndex1], w.weight1), (nuevos[w.boneIndex2], w.weight2), (nuevos[w.boneIndex3], w.weight3) }
                .Where(p => p.Item2 > 0f).GroupBy(p => p.Item1).Select(g => (hueso: g.Key, peso: g.Sum(p => p.Item2))).OrderByDescending(p => p.peso)
                .Concat(Enumerable.Repeat((hueso: 0, peso: 0f), 4)).Take(4).ToArray();
            var total = juntos.Sum(p => p.peso);
            return new BoneWeight
            {
                boneIndex0 = juntos[0].hueso, weight0 = juntos[0].peso / total, boneIndex1 = juntos[1].hueso, weight1 = juntos[1].peso / total,
                boneIndex2 = juntos[2].hueso, weight2 = juntos[2].peso / total, boneIndex3 = juntos[3].hueso, weight3 = juntos[3].peso / total
            };
        }

        static void Armar(Militar militar, RuntimeAnimatorController control)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            var cuerpo = Unir(militar.modelo, militar.clave);
            var fotos = QueFotos(militar, cuerpo);
            var (colores, relieve) = Pintar(militar, fotos.Distinct().ToArray());

            // Todas las fotos van en una: cada trozo de la malla busca la suya en su recuadro.
            var malla = cuerpo.malla;
            var dibujo = malla.uv;
            var puesto = new bool[dibujo.Length];
            for (var i = 0; i < fotos.Length; i++)
            {
                var sitio = Sitios[fotos[i]];
                foreach (var v in cuerpo.trozos[i])
                {
                    if (puesto[v])
                        continue;
                    puesto[v] = true;
                    var uv = new Vector2(Mathf.Repeat(dibujo[v].x, 1.0001f), Mathf.Repeat(dibujo[v].y, 1.0001f));
                    dibujo[v] = new Vector2((sitio.x + uv.x * sitio.width) / AnchoFinal, (sitio.y + uv.y * sitio.height) / AltoFinal);
                }
            }
            malla.uv = dibujo;
            malla.uv2 = null;
            malla.colors = null;
            var indices = cuerpo.trozos.SelectMany(t => t).ToArray();
            malla.subMeshCount = 1;
            malla.SetTriangles(indices, 0);
            var cerca = Guardar(malla, militar.clave, "");
            var lejos = Guardar(SoloLoUsado(malla, Aligerador.Reducir(malla.vertices, malla.triangles, CarasDeLejos)), militar.clave, "_lejos");

            var piel = Piel(cuerpo, "Piel", cerca, Material(militar, colores, relieve), SkinQuality.Bone4);
            PonerDePie(cuerpo);
            Terminar(cuerpo, piel, lejos, control);
            Debug.Log($"MIL {militar.clave}: {indices.Length / 3} triángulos de cerca y {lejos.GetIndexCount(0) / 3} de lejos, {malla.vertexCount} y {lejos.vertexCount} puntos, {reloj.Elapsed.TotalSeconds:0} s");
        }

        static SkinnedMeshRenderer Piel(Cuerpo cuerpo, string nombre, Mesh malla, Material material, SkinQuality huesos)
        {
            var piel = new GameObject(nombre, typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
            piel.transform.SetParent(cuerpo.raiz.transform, false);
            piel.sharedMesh = malla;
            piel.bones = cuerpo.huesos;
            piel.rootBone = cuerpo.porNombre["Hips"];
            piel.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
            piel.sharedMaterial = material;
            (piel.shadowCastingMode, piel.receiveShadows) = (ShadowCastingMode.Off, false);
            (piel.lightProbeUsage, piel.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
            piel.quality = huesos;
            return piel;
        }

        /// <summary>Lo deja quieto y de pie, con los brazos caídos.</summary>
        static void PonerDePie(Cuerpo cuerpo)
        {
            var (h, raiz) = (cuerpo.porNombre, cuerpo.raiz);
            // Mirando al frente, para saber cuánto gira la cabeza cada animación.
            cuerpo.alFrente = h["Head"].rotation;
            var quieto = PrepararSoldado.DePie(out var suyos);
            foreach (var hueso in raiz.GetComponentsInChildren<Transform>())
            {
                if (!suyos.TryGetValue(hueso.name, out var igual) || hueso == raiz.transform)
                    continue;
                hueso.localRotation = igual.localRotation;
                if (SeMueve(hueso.name) && !hueso.name.EndsWith("_end"))
                    hueso.localPosition = igual.localPosition;
            }
            Object.DestroyImmediate(quieto);
        }

        /// <summary>Le da movimiento y lo guarda.</summary>
        static void Terminar(Cuerpo cuerpo, SkinnedMeshRenderer piel, Mesh lejos, RuntimeAnimatorController control, SkinnedMeshRenderer piezas = null, Renderer[] adornos = null)
        {
            var (h, raiz) = (cuerpo.porNombre, cuerpo.raiz);
            var animador = raiz.AddComponent<Animator>();
            animador.runtimeAnimatorController = control;
            animador.applyRootMotion = false;
            animador.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var muneco = raiz.AddComponent<Muneco>();
            Transform[] Brazo(string lado) => new[] { h["UpperArm." + lado], h["LowerArm." + lado], h["Wrist." + lado] };
            muneco.Configurar(piel, piezas, h["Torso"], h["Head"], Brazo("R"), Brazo("L"));
            muneco.Reposo(cuerpo.alFrente, h["Torso"].position);
            muneco.DeLejos(lejos);
            muneco.Adornar(adornos);
            PrefabUtility.SaveAsPrefabAsset(raiz, $"{Destino}{raiz.name}.prefab");
            Object.DestroyImmediate(raiz);
        }

        static Mesh SoloLoUsado(Mesh entera, List<int> triangulos, Vector3[] sitios = null)
        {
            var usados = triangulos.Distinct().ToArray();
            var nuevo = usados.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i);
            var malla = new Mesh();
            T[] Quedan<T>(T[] todos) => usados.Select(v => todos[v]).ToArray();
            malla.vertices = Quedan(sitios ?? entera.vertices);
            malla.normals = Quedan(entera.normals);
            malla.tangents = Quedan(entera.tangents);
            malla.uv = Quedan(entera.uv);
            var segundo = new List<Vector4>();
            entera.GetUVs(1, segundo);
            if (segundo.Count > 0)
                malla.SetUVs(1, Quedan(segundo.ToArray()));
            malla.boneWeights = Quedan(entera.boneWeights);
            malla.bindposes = entera.bindposes;
            malla.triangles = triangulos.Select(v => nuevo[v]).ToArray();
            return malla;
        }

        static Mesh Guardar(Mesh malla, string clave, string cual)
        {
            malla.name = clave + cual;
            malla.RecalculateBounds();
            MeshUtility.Optimize(malla);
            MeshUtility.SetMeshCompression(malla, ModelImporterMeshCompression.Medium);
            var ruta = $"{Taller}{clave}{cual}.asset";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(malla, ruta);
            return malla;
        }

        static Material Material(Militar militar, Texture2D colores, Texture2D relieve)
        {
            var ruta = $"{Taller}{militar.clave}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(Shader.Find("LightWars/Militar")), ruta);
            material.SetTexture("_Colores", colores);
            material.SetTexture("_Relieve", relieve);
            material.SetFloat("_Tenido", militar.tenido);
            material.SetColor("_Borde", militar.borde);
            EditorUtility.SetDirty(material);
            return material;
        }

        // --- Fotos ------------------------------------------------------------------------

        // Dónde queda cada una en la imagen final, desde abajo a la izquierda.
        static readonly Dictionary<string, RectInt> Sitios = new()
        {
            ["body"] = new RectInt(0, 0, 1024, 1024), ["head"] = new RectInt(1024, 448, 512, 576), ["helmet"] = new RectInt(1536, 448, 512, 576),
            ["equipment"] = new RectInt(1024, 0, 768, 448), ["combat_knife"] = new RectInt(1792, 0, 256, 256), ["pistol"] = new RectInt(1792, 0, 256, 256)
        };

        // El modelo no trae el nombre de sus fotos. Cada foto deja en negro lo que no se usa: es la suya la que apenas pisa negro.
        static string[] QueFotos(Militar militar, Cuerpo cuerpo)
        {
            var carpeta = $"{Fotos}{militar.modelo}/{militar.prefijo}_";
            var hay = Sitios.Keys.Where(f => File.Exists(Ruta(carpeta, f, "color"))).ToArray();
            var fotos = hay.ToDictionary(f => f, f => Leer(Ruta(carpeta, f, "color")));
            var uv = cuerpo.malla.uv;
            var notas = cuerpo.trozos.Select(t => hay.ToDictionary(f => f, f =>
            {
                var foto = fotos[f];
                var negros = 0;
                var veces = 0;
                for (var i = 0; i < t.Length; i += 9)
                {
                    var p = (uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3f;
                    var c = foto.pixeles[Mathf.Clamp((int)(Mathf.Repeat(p.y, 1f) * foto.alto), 0, foto.alto - 1) * foto.ancho + Mathf.Clamp((int)(Mathf.Repeat(p.x, 1f) * foto.ancho), 0, foto.ancho - 1)];
                    veces++;
                    if (c.r + c.g + c.b < 9)
                        negros++;
                }
                return (float)negros / veces;
            })).ToArray();
            // El reparto entero que menos negro pisa, sin repetir foto.
            var mejor = Repartos(hay, cuerpo.trozos.Length).OrderBy(r => r.Select((f, i) => notas[i][f]).Sum()).First();
            Debug.Log($"MIL {militar.clave} fotos: " + string.Join(", ", mejor.Select((f, i) => $"{f} {notas[i][f]:0.00} ({cuerpo.trozos[i].Length / 3})")));
            return mejor;
        }

        static IEnumerable<string[]> Repartos(string[] hay, int cuantos) => cuantos == 0 ? new[] { Array.Empty<string>() }
            : Repartos(hay, cuantos - 1).SelectMany(r => hay.Where(f => !r.Contains(f)).Select(f => r.Append(f).ToArray()));

        static string Ruta(string carpeta, string foto, string que) =>
            File.Exists($"{carpeta}{foto}_{que}_acu.png") ? $"{carpeta}{foto}_{que}_acu.png" : $"{carpeta}{foto}_{que}.png";

        sealed class Foto
        {
            public int ancho, alto;
            public Color32[] pixeles;
        }

        static Foto Leer(string ruta)
        {
            var textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            textura.LoadImage(File.ReadAllBytes(ruta));
            var foto = new Foto { ancho = textura.width, alto = textura.height, pixeles = textura.GetPixels32() };
            Object.DestroyImmediate(textura);
            return foto;
        }

        static (Texture2D colores, Texture2D relieve) Pintar(Militar militar, string[] fotos)
        {
            var carpeta = $"{Fotos}{militar.modelo}/{militar.prefijo}_";
            var colores = new Color[AnchoFinal * AltoFinal];
            var relieve = new Color[AnchoFinal * AltoFinal];
            Array.Fill(relieve, new Color(0.5f, 0.5f, 0.2f));
            foreach (var cual in fotos)
            {
                var color = Leer(Ruta(carpeta, cual, "color"));
                var normal = Leer(Ruta(carpeta, cual, "normal"));
                var brillo = Leer(Ruta(carpeta, cual, "specular"));
                foreach (var foto in new[] { color, normal, brillo })
                    Limpiar(foto, cual, militar.gorra);
                var tenida = Recolorear(color, cual, militar);
                var sitio = Sitios[cual];
                Parallel.For(0, sitio.height, y =>
                {
                    for (var x = 0; x < sitio.width; x++)
                    {
                        var n = (sitio.y + y) * AnchoFinal + sitio.x + x;
                        colores[n] = Media(sitio, color, x, y, i => tenida[i]);
                        colores[n] = new Color(Mathf.LinearToGammaSpace(colores[n].r), Mathf.LinearToGammaSpace(colores[n].g), Mathf.LinearToGammaSpace(colores[n].b), colores[n].a);
                        var r = Media(sitio, normal, x, y, i => new Color(normal.pixeles[i].r / 255f, normal.pixeles[i].g / 255f, 0f));
                        var b = Media(sitio, brillo, x, y, i => new Color(Mathf.Max(brillo.pixeles[i].r, Mathf.Max(brillo.pixeles[i].g, brillo.pixeles[i].b)) / 255f, 0f, 0f));
                        relieve[n] = new Color(r.r, r.g, Mathf.Clamp01(0.12f + b.r * 0.85f));
                    }
                });
            }
            return (Imagen(militar.clave + "_colores", colores, AnchoFinal, AltoFinal, true), Imagen(militar.clave + "_relieve", relieve, AnchoFinal, AltoFinal, false));
        }

        static Color Media(RectInt sitio, Foto foto, int x, int y, Func<int, Color> de)
        {
            var (x0, x1) = (x * foto.ancho / sitio.width, Mathf.Max(x * foto.ancho / sitio.width + 1, (x + 1) * foto.ancho / sitio.width));
            var (y0, y1) = (y * foto.alto / sitio.height, Mathf.Max(y * foto.alto / sitio.height + 1, (y + 1) * foto.alto / sitio.height));
            var suma = Color.clear;
            for (var j = y0; j < y1; j++)
            for (var i = x0; i < x1; i++)
                suma += de(j * foto.ancho + i);
            return suma / ((x1 - x0) * (y1 - y0));
        }

        static Texture2D Imagen(string nombre, Color[] pixeles, int ancho, int alto, bool esColor, TextureImporterFormat formato = TextureImporterFormat.ASTC_8x8, int enAndroid = 0)
        {
            var imagen = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            imagen.SetPixels(pixeles);
            var ruta = $"{Taller}{nombre}.png";
            File.WriteAllBytes(ruta, imagen.EncodeToPNG());
            Object.DestroyImmediate(imagen);
            AssetDatabase.ImportAsset(ruta);
            var i = (TextureImporter)AssetImporter.GetAtPath(ruta);
            (i.sRGBTexture, i.alphaIsTransparency, i.wrapMode, i.mipmapEnabled, i.maxTextureSize) = (esColor, false, TextureWrapMode.Clamp, true, ancho);
            i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = enAndroid > 0 ? enAndroid : esColor ? ancho : ancho / 2, format = formato });
            i.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        // Quita banderas, insignias y apellidos copiando encima tela de otra parte. Los recuadros se miden desde arriba.
        static void Limpiar(Foto foto, string cual, bool gorra)
        {
            if (cual == "body")
            {
                Copiar(foto, 0.125f, 0.485f, 0.095f, 0.155f, 0.375f, 0.735f, false);
                Copiar(foto, 0.78f, 0.485f, 0.095f, 0.155f, 0.52f, 0.735f, false);
            }
            else if (cual == "helmet")
                Copiar(foto, 0.595f, 0.535f, 0.085f, 0.07f, 0.32f, 0.535f, true);
            else if (cual == "head" && gorra)
                Copiar(foto, 0.84f, 0.572f, 0.1f, 0.04f, 0.6f, 0.65f, false);
        }

        static void Copiar(Foto foto, float x, float y, float ancho, float alto, float deX, float deY, bool espejo)
        {
            var (an, al) = ((int)(ancho * foto.ancho), (int)(alto * foto.alto));
            var origen = (Color32[])foto.pixeles.Clone();
            int En(int px, int py) => Mathf.Clamp(foto.alto - 1 - py, 0, foto.alto - 1) * foto.ancho + Mathf.Clamp(px, 0, foto.ancho - 1);
            for (var j = 0; j < al; j++)
            for (var i = 0; i < an; i++)
            {
                // Los bordes se funden, para que no se note el parche.
                var borde = Mathf.Min(Mathf.Min(i, an - 1 - i), Mathf.Min(j, al - 1 - j)) / (0.012f * foto.ancho);
                var aqui = En((int)(x * foto.ancho) + i, (int)(y * foto.alto) + j);
                var alli = En((int)(deX * foto.ancho) + (espejo ? an - 1 - i : i), (int)(deY * foto.alto) + j);
                foto.pixeles[aqui] = Color32.Lerp(origen[aqui], origen[alli], Mathf.Clamp01(borde));
            }
        }

        // Cambia el camuflaje: separa el dibujo de la tela de sus pliegues y pone a cada mancha su color nuevo. Devuelve los colores
        // sin corregir y, en la cuarta cifra, cuánto se tiñe del color del jugador.
        static Color[] Recolorear(Foto foto, string cual, Militar militar)
        {
            var (an, al) = (foto.ancho, foto.alto);
            var salida = foto.pixeles.Select(c => ((Color)c).linear).ToArray();
            for (var i = 0; i < salida.Length; i++)
                salida[i].a = 0f;
            if (cual is "head" && !militar.gorra || cual is "combat_knife" or "pistol")
                return salida;

            var gris = foto.pixeles.Select(c => (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f).ToArray();
            // Los huecos negros no deben oscurecer lo que tienen al lado.
            var peso = gris.Select(g => g > 0.04f ? 1f : 0f).ToArray();
            var pliegue = Borroso(gris.Select((g, i) => g * peso[i]).ToArray(), an, al, 26);
            var cuanto = Borroso(peso, an, al, 26);
            Parallel.For(0, al, y =>
            {
                for (var x = 0; x < an; x++)
                {
                    var i = y * an + x;
                    Color c = foto.pixeles[i];
                    var (u, v) = ((x + 0.5f) / an, 1f - (y + 0.5f) / al);
                    var claro = gris[i];
                    var alto = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    var viveza = (alto - Mathf.Min(c.r, Mathf.Min(c.g, c.b))) / Mathf.Max(alto, 0.02f);
                    var calido = c.r - c.b;
                    // La piel, las lentes y lo que ya es negro se quedan como están.
                    if (claro < 0.13f || calido > 0.13f && viveza > 0.33f || cual == "head" && (v < 0.52f || u < 0.12f && v > 0.6f))
                        continue;
                    var sombra = pliegue[i] / Mathf.Max(cuanto[i], 0.05f);
                    var mancha = claro / Mathf.Max(sombra, 0.05f);
                    var enBrazo = cual == "body" && (u < 0.272f || u > 0.728f);
                    var guante = enBrazo && v > (militar.clave == "manos" ? 0.84f : 0.862f) && calido < 0.05f;
                    var bota = cual == "body" && calido > 0.045f && !(u > 0.27f && u < 0.73f && v < 0.71f);
                    var chaleco = cual == "body" && u > 0.27f && u < 0.73f && v > 0.105f && v < 0.715f;
                    Color nuevo;
                    if (guante)
                        nuevo = militar.guantes.De(Mathf.InverseLerp(0.12f, 0.62f, claro));
                    else if (bota)
                        nuevo = militar.botas.De(Mathf.InverseLerp(0.15f, 0.8f, claro));
                    else if (chaleco)
                        nuevo = militar.chaleco.De(Mathf.InverseLerp(0.12f, 0.75f, claro));
                    else
                        nuevo = militar.tela.De(Mathf.InverseLerp(0.68f, 1.34f, mancha)) * Mathf.Clamp(Mathf.Pow(sombra / 0.46f, 1.5f), 0.25f, 1.7f);
                    // Lo gris muy claro son hebillas y costuras: un poco de su brillo.
                    nuevo.a = enBrazo && !guante && !bota && v > 0.455f && v < 0.87f ? 1f : 0f;
                    // Entre lo negro y la tela se pasa poco a poco.
                    var entra = Mathf.InverseLerp(0.13f, 0.2f, claro);
                    var a = nuevo.a * entra;
                    salida[i] = Color.Lerp(salida[i], nuevo, entra);
                    salida[i].a = a;
                }
            });
            return salida;
        }

        static float[] Borroso(float[] foto, int ancho, int alto, int radio)
        {
            for (var vuelta = 0; vuelta < 2; vuelta++)
            {
                foreach (var (salto, largo, filas, entre) in new[] { (1, ancho, alto, ancho), (ancho, alto, ancho, 1) })
                {
                    var salida = new float[foto.Length];
                    var entrada = foto;
                    Parallel.For(0, filas, f =>
                    {
                        var suma = 0f;
                        for (var i = -radio; i < largo; i++)
                        {
                            if (i + radio < largo)
                                suma += entrada[f * entre + (i + radio) * salto];
                            if (i - radio - 1 >= 0)
                                suma -= entrada[f * entre + (i - radio - 1) * salto];
                            if (i >= 0)
                                salida[f * entre + i * salto] = suma / (radio * 2 + 1);
                        }
                    });
                    foto = salida;
                }
            }
            return foto;
        }

        // --- Revisión ---------------------------------------------------------------------

        /// <summary>Los soldados en el mapa del templo y de cerca, para revisarlos sin abrir el juego.</summary>
        public static void Retratos()
        {
            ShaderUtil.allowAsyncCompilation = false;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var mapa = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Mapas/templo.prefab")).GetComponent<Mapa>();
            const System.Reflection.BindingFlags dentro = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(Mapa).GetMethod("OnEnable", dentro).Invoke(mapa, null);
            Physics.SyncTransforms();
            var tintes = new[] { new Color(0.85f, 0.12f, 0.1f), new Color(0.1f, 0.3f, 0.85f), new Color(0.1f, 0.6f, 0.2f), new Color(0.95f, 0.75f, 0.1f), Color.white, new Color(0.1f, 0.1f, 0.1f) };
            var claves = (Environment.GetEnvironmentVariable("OPS") ?? string.Join(",", Todos.Select(o => o.clave))).Split(',').Where(c => Resources.Load<GameObject>("Munecos/" + c) != null).ToArray();
            var pasos = new[] { Vector3.zero, Vector3.forward * 4.4f, Vector3.zero, Vector3.right * 4.4f, Vector3.back * 4.4f, Vector3.zero };
            var camara = new GameObject("Camara").AddComponent<Camera>();
            (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane, camara.allowHDR, camara.clearFlags) = (36f, 0.05f, 90f, false, CameraClearFlags.SolidColor);
            var carpeta = Environment.GetEnvironmentVariable("SS") + "/";
            foreach (var (nombre, espalda, lejos) in new[] { ("frente", false, false), ("espalda", true, false), ("lejos", false, true) })
            {
                var puestos = claves.Select((clave, i) =>
                {
                    var muneco = Muneco.Crear(clave, Combate.CatalogoArmas.Todas[i % Combate.CatalogoArmas.Todas.Length], null, tintes[i % tintes.Length], true);
                    muneco.transform.SetPositionAndRotation(new Vector3((i - (claves.Length - 1) / 2f) * 1.05f, 0f, 14.2f), Quaternion.Euler(0f, espalda ? 160f : -20f, 0f));
                    muneco.VerDeLejos(lejos);
                    var animador = muneco.GetComponent<Animator>();
                    animador.Rebind();
                    muneco.Mover(muneco.transform.TransformDirection(pasos[i % pasos.Length]), i % 3 * 8f - 6f);
                    var paso = pasos[i % pasos.Length] / 4.4f;
                    animador.SetFloat("x", paso.x);
                    animador.SetFloat("z", paso.z);
                    animador.Update(0.4f);
                    typeof(Muneco).GetMethod("LateUpdate", dentro).Invoke(muneco, null);
                    return muneco.gameObject;
                }).ToArray();
                camara.transform.SetPositionAndRotation(new Vector3(0f, 1.15f, 14.2f + Mathf.Max(1.05f * claves.Length + 1.4f, 3.6f)), Quaternion.Euler(2f, 180f, 0f));
                Obra.Fotografiar(camara, carpeta + nombre + ".jpg", 1800, 760);
                if (nombre == "frente")
                {
                    for (var i = 0; i < puestos.Length; i++)
                    {
                        var x = puestos[i].transform.position.x;
                        camara.transform.SetPositionAndRotation(new Vector3(x - 0.25f, 1.42f, 14.2f + 1.5f), Quaternion.Euler(3f, 171f, 0f));
                        Obra.Fotografiar(camara, $"{carpeta}cerca_{claves[i]}.jpg", 700, 760);
                    }
                }
                foreach (var objeto in puestos)
                    Object.DestroyImmediate(objeto);
            }
            // Como en el menú: en su pose, con esa luz y el fondo oscuro.
            Object.DestroyImmediate(mapa.gameObject);
            Mapa.AlumbrarMenu();
            camara.backgroundColor = new Color(0.055f, 0.06f, 0.08f);
            foreach (var clave in claves)
            foreach (var (nombre, giro) in new[] { ("menu", -20f), ("menu_espalda", 155f) })
            {
                var conArma = Combate.CatalogoArmas.Todas.FirstOrDefault(a => a.Clave == Environment.GetEnvironmentVariable("ARMAS")) ?? Combate.CatalogoArmas.Todas[0];
                var muneco = Muneco.Crear(clave, conArma, Combate.CatalogoCamuflajes.Todos.FirstOrDefault(c => c.Clave == Environment.GetEnvironmentVariable("CAMU")), tintes[0], true);
                muneco.transform.SetPositionAndRotation(new Vector3(0f, -300f, 0f), Quaternion.Euler(0f, giro, 0f));
                muneco.Posar();
                typeof(Muneco).GetMethod("LateUpdate", dentro).Invoke(muneco, null);
                camara.transform.SetPositionAndRotation(new Vector3(0f, -298.93f, 3.9f), Quaternion.Euler(0f, 180f, 0f));
                Obra.Fotografiar(camara, $"{carpeta}{nombre}_{clave}.jpg", 900, 1000);
                camara.transform.SetPositionAndRotation(new Vector3(0f, -298.55f, 1.75f), Quaternion.Euler(0f, 180f, 0f));
                Obra.Fotografiar(camara, $"{carpeta}{nombre}_cerca_{clave}.jpg", 900, 1000);
                Object.DestroyImmediate(muneco.gameObject);
            }
            Debug.Log("MIL retratos listos");
        }

        public static void PrepararYRetratos()
        {
            Preparar();
            Retratos();
        }
    }
}
