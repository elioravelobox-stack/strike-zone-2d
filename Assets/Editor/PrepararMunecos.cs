using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightWars.Combate;
using LightWars.Mapas;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Convierte a cada uno de los <see cref="Operadores"/> en un muñeco 3D ligero que camina por los mapas: el mismo cuerpo y
    /// las mismas piezas de las fotos, con muchos menos triángulos, en una sola malla unida al esqueleto del soldado.
    /// Los guarda en Assets/Resources/Munecos.
    /// </summary>
    public static class PrepararMunecos
    {
        const string Modelo = "Assets/Modelos/Soldado/soldado.fbx";
        const string Destino = "Assets/Resources/Munecos/";
        const string Taller = "Assets/Modelos/Soldado/";
        const int CarasDeCabeza = 2200;
        const int CarasDelResto = 3200;
        const int CarasPorPieza = 40;
        const int LadoDeColores = 1024;

        // Despacio y de lado o hacia atrás no hay paso propio: es el de correr, más lento.
        static readonly (string clip, string nombre, float x, float z, float ritmo)[] Pasos =
        {
            ("Idle_Gun_Pointing", "quieto", 0f, 0f, 1f), ("Walk", "andar", 0f, 0.45f, 1.15f), ("Run", "adelante", 0f, 1f, 1f),
            ("Run_Back", "atras", 0f, -0.45f, 0.62f), ("Run_Back", "atras", 0f, -1f, 1f),
            ("Run_Left", "izquierda", -0.45f, 0f, 0.62f), ("Run_Left", "izquierda", -1f, 0f, 1f),
            ("Run_Right", "derecha", 0.45f, 0f, 0.62f), ("Run_Right", "derecha", 1f, 0f, 1f)
        };

        [MenuItem("LightWars/Preparar muñecos")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            Camuflaje();
            var control = PrepararAnimaciones();
            var elegidos = Environment.GetEnvironmentVariable("OPS")?.Split(',');
            foreach (var operador in Operadores.Todos.Where(o => elegidos == null || elegidos.Contains(o.clave)))
                Armar(operador, control);
            AssetDatabase.SaveAssets();
        }

        // --- Animaciones --------------------------------------------------------------

        static bool EsDedo(string hueso) => new[] { "Index", "Middle", "Ring", "Pinky", "Thumb" }.Any(hueso.Contains);

        [MenuItem("LightWars/Preparar animaciones")]
        public static RuntimeAnimatorController PrepararAnimaciones()
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(Modelo).OfType<AnimationClip>().ToArray();
            var ruta = Destino + "muneco.controller";
            // Los personajes ya hechos lo buscan por su ficha: se vacía en vez de borrarlo.
            var control = AssetDatabase.LoadAssetAtPath<AnimatorController>(ruta);
            if (control == null)
                control = AnimatorController.CreateAnimatorControllerAtPath(ruta);
            else
            {
                while (control.layers.Length > 0)
                    control.RemoveLayer(0);
                while (control.parameters.Length > 0)
                    control.RemoveParameter(0);
                foreach (var resto in AssetDatabase.LoadAllAssetsAtPath(ruta).Where(r => r != control))
                    Object.DestroyImmediate(resto, true);
                control.AddLayer("Base Layer");
            }
            foreach (var valor in new[] { "x", "z", "ritmo" })
                control.AddParameter(new AnimatorControllerParameter { name = valor, type = AnimatorControllerParameterType.Float, defaultFloat = valor == "ritmo" ? 1f : 0f });
            var andar = control.CreateBlendTreeInController("andar", out var mezcla);
            mezcla.blendType = BlendTreeType.FreeformDirectional2D;
            (mezcla.blendParameter, mezcla.blendParameterY) = ("x", "z");
            (andar.speedParameter, andar.speedParameterActive) = ("ritmo", true);
            var copias = Pasos.GroupBy(p => p.nombre).ToDictionary(g => g.Key, g => Copiar(clips.First(c => c.name.EndsWith("|" + g.First().clip)), g.Key, true));
            foreach (var paso in Pasos)
                mezcla.AddChild(copias[paso.nombre], new Vector2(paso.x, paso.z));
            var ramas = mezcla.children;
            for (var i = 0; i < ramas.Length; i++)
                ramas[i].timeScale = Pasos[i].ritmo;
            mezcla.children = ramas;
            control.layers[0].stateMachine.defaultState = andar;
            var caer = control.layers[0].stateMachine.AddState("caer");
            caer.motion = Copiar(clips.First(c => c.name.EndsWith("|Death")), "caer", false);
            return control;
        }

        // Sin los dedos, que aquí no se mueven, y sin guardar lo que no cambia.
        static AnimationClip Copiar(AnimationClip origen, string nombre, bool seRepite)
        {
            var copia = new AnimationClip { name = nombre, frameRate = origen.frameRate };
            foreach (var curva in AnimationUtility.GetCurveBindings(origen))
            {
                var hueso = curva.path.Split('/').Last();
                if (EsDedo(hueso) || curva.propertyName.StartsWith("m_LocalScale"))
                    continue;
                AnimationUtility.SetEditorCurve(copia, curva, AnimationUtility.GetEditorCurve(origen, curva));
            }
            var ajustes = AnimationUtility.GetAnimationClipSettings(copia);
            ajustes.loopTime = seRepite;
            AnimationUtility.SetAnimationClipSettings(copia, ajustes);
            var ruta = $"{Taller}anim_{nombre}.anim";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(copia, ruta);
            return copia;
        }

        // --- Muñeco ---------------------------------------------------------------------

        sealed class Malla
        {
            public readonly List<Vector3> puntos = new(), normales = new();
            public readonly List<Color32> colores = new();
            public readonly List<Vector2> tela = new();
            public readonly List<Vector4> datos = new();
            public readonly List<BoneWeight> pesos = new();
            public readonly List<int> triangulos = new();
        }

        /// <summary>Lo que hace falta para pintar una pieza ya aligerada.</summary>
        sealed class Talla
        {
            public Pieza pieza;
            public Vector3[] puntos;
            public int[] triangulos;
            /// <summary>Su primer triángulo en la malla del muñeco, contado por esquinas.</summary>
            public int desde;
            public float detalle;
        }

        static void Armar(Operador operador, RuntimeAnimatorController control)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            // En las fotos la cabeza mira a un lado; aquí, al frente.
            (operador.giro, operador.inclinacion) = (0f, 0f);
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var agarres = new Dictionary<string, (Pose derecha, Pose izquierda)>();
            foreach (var postura in new[] { "larga", "corta" })
                agarres[postura] = PrepararSoldado.Agarres(postura);
            var soldado = PrepararSoldado.DePie(out var huesos);
            var cuerpo = PrepararSoldado.Medir(soldado.transform, huesos, operador);

            var usados = huesos.Values.Where(h => h != soldado.transform && !EsDedo(h.name) && h.GetComponent<Renderer>() == null).ToList();
            var numero = usados.Select((h, i) => (h, i)).ToDictionary(p => p.h, p => p.i);
            var malla = new Malla();
            Cuerpo(soldado, malla, numero);
            var delCuerpo = malla.puntos.Count;
            var tallas = Piezas(operador, cuerpo, malla, delCuerpo, numero[huesos["Head"]]);
            var colores = Pintar(operador.clave, malla, tallas);

            var final = new Mesh { name = operador.clave };
            final.SetVertices(malla.puntos);
            final.SetNormals(malla.normales);
            final.SetColors(malla.colores);
            final.SetUVs(0, malla.tela);
            final.SetUVs(1, malla.datos);
            final.boneWeights = malla.pesos.ToArray();
            final.SetTriangles(malla.triangulos, 0);
            final.bindposes = usados.Select(h => h.worldToLocalMatrix * soldado.transform.localToWorldMatrix).ToArray();
            final.RecalculateBounds();
            MeshUtility.Optimize(final);
            MeshUtility.SetMeshCompression(final, ModelImporterMeshCompression.Low);
            var rutaMalla = $"{Taller}{operador.clave}.asset";
            AssetDatabase.DeleteAsset(rutaMalla);
            AssetDatabase.CreateAsset(final, rutaMalla);

            var raiz = new GameObject(operador.clave);
            var copias = new Dictionary<Transform, Transform> { [soldado.transform] = raiz.transform };
            foreach (var hueso in soldado.GetComponentsInChildren<Transform>().Where(usados.Contains))
            {
                var copia = copias[hueso] = new GameObject(hueso.name).transform;
                copia.SetParent(copias[hueso.parent], false);
                copia.SetLocalPositionAndRotation(hueso.localPosition, hueso.localRotation);
                copia.localScale = hueso.localScale;
            }
            var piel = new GameObject("Piel", typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
            piel.transform.SetParent(raiz.transform, false);
            piel.sharedMesh = final;
            piel.bones = usados.Select(h => copias[h]).ToArray();
            piel.rootBone = copias[huesos["Hips"]];
            piel.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
            piel.sharedMaterial = Material(operador, colores);
            piel.shadowCastingMode = ShadowCastingMode.Off;
            piel.receiveShadows = false;
            piel.lightProbeUsage = LightProbeUsage.Off;
            piel.reflectionProbeUsage = ReflectionProbeUsage.Off;
            piel.quality = SkinQuality.Bone2;

            var animador = raiz.AddComponent<Animator>();
            animador.runtimeAnimatorController = control;
            animador.applyRootMotion = false;
            animador.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var muneco = raiz.AddComponent<Muneco>();
            muneco.Configurar(piel, copias[huesos["Torso"]], copias[huesos["Head"]],
                new[] { "UpperArm.R", "LowerArm.R", "Wrist.R" }.Select(h => copias[huesos[h]]).ToArray(),
                new[] { "UpperArm.L", "LowerArm.L", "Wrist.L" }.Select(h => copias[huesos[h]]).ToArray(),
                agarres["larga"].derecha, agarres["larga"].izquierda, agarres["corta"].derecha, agarres["corta"].izquierda);
            muneco.Reposo(huesos["Head"].rotation, huesos["Torso"].position);
            PrefabUtility.SaveAsPrefabAsset(raiz, $"{Destino}{operador.clave}.prefab");
            Debug.Log($"MAPA muñeco {operador.clave}: {malla.triangulos.Count / 3} triángulos ({delCuerpo} puntos del cuerpo, {malla.puntos.Count} en total), {usados.Count} huesos, {reloj.Elapsed.TotalSeconds:0} s");
        }

        static BoneWeight Cambiar(BoneWeight peso, Transform[] viejos, Dictionary<Transform, int> numero)
        {
            // Lo que movían los dedos pasa a la muñeca.
            int De(int i)
            {
                var h = viejos[i];
                while (!numero.ContainsKey(h))
                    h = h.parent;
                return numero[h];
            }
            var (a, b) = (peso.weight0, peso.weight1);
            var suma = Mathf.Max(a + b, 1e-5f);
            return new BoneWeight { boneIndex0 = De(peso.boneIndex0), weight0 = a / suma, boneIndex1 = b > 0f ? De(peso.boneIndex1) : 0, weight1 = b / suma };
        }

        static void Cuerpo(GameObject soldado, Malla malla, Dictionary<Transform, int> numero)
        {
            foreach (var origen in soldado.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (origen.name.EndsWith("Head"))
                    continue;
                var fija = new Mesh { indexFormat = IndexFormat.UInt32 };
                origen.BakeMesh(fija, true);
                var lugares = fija.vertices.Select(v => soldado.transform.InverseTransformPoint(origen.transform.TransformPoint(v))).ToArray();
                var (pesos, reposo) = (origen.sharedMesh.boneWeights, origen.sharedMesh.vertices);
                var enCuerpo = origen.name.EndsWith("Body");
                for (var i = 0; i < fija.subMeshCount; i++)
                {
                    var tris = fija.GetTriangles(i);
                    var material = origen.sharedMaterials[i].name;
                    var partes = Enumerable.Range(0, tris.Length / 3)
                        .Select(t => PrepararSoldado.Parte(material, enCuerpo, origen.bones[pesos[tris[t * 3]].boneIndex0].name)).ToArray();
                    foreach (var parte in partes.Distinct())
                    {
                        var suyos = Enumerable.Range(0, tris.Length).Where(k => partes[k / 3] == parte).Select(k => tris[k]).ToArray();
                        var normales = PrepararSoldado.Suavizar(suyos.Select(v => lugares[v]).ToArray());
                        // Los puntos iguales con la misma normal se comparten.
                        var hechos = new Dictionary<(Vector3Int, Vector3Int), int>();
                        for (var k = 0; k < suyos.Length; k++)
                        {
                            var v = suyos[k];
                            var llave = (Vector3Int.RoundToInt(lugares[v] * 5000f), Vector3Int.RoundToInt(normales[k] * 12f));
                            if (!hechos.TryGetValue(llave, out var n))
                            {
                                hechos[llave] = n = malla.puntos.Count;
                                malla.puntos.Add(lugares[v]);
                                malla.normales.Add(normales[k]);
                                // Bajo los brazos y entre las piernas llega menos luz.
                                malla.colores.Add(new Color32(255, 255, 255, 235));
                                malla.tela.Add((Vector2)origen.transform.TransformPoint(reposo[v]) * 1.6f);
                                malla.datos.Add(new Vector4(0f, 0.15f, 0f, parte switch { "manga" => 1f, "chaleco" => 2f, "pantalon" => 3f, "guantes" => 4f, _ => 5f }));
                                malla.pesos.Add(Cambiar(pesos[v], origen.bones, numero));
                            }
                            malla.triangulos.Add(n);
                        }
                    }
                }
            }
        }

        static List<Talla> Piezas(Operador operador, Cuerpo cuerpo, Malla malla, int delCuerpo, int cabeza)
        {
            var tallas = new List<Talla>();
            var hechas = new List<(Pieza pieza, Mesh malla, Marco marco, bool enCabeza, bool rigida, float area)>();
            foreach (var (marco, piezas) in operador.vestir(cuerpo))
            {
                var enCabeza = marco.lugar == cuerpo.cabeza;
                foreach (var pieza in piezas)
                {
                    pieza.paso *= 2.6f;
                    var esculpida = Escultor.Esculpir(pieza, piezas);
                    if (esculpida.vertexCount == 0)
                        continue;
                    var (p, t) = (esculpida.vertices, esculpida.triangles);
                    var area = 0f;
                    for (var i = 0; i < t.Length; i += 3)
                        area += Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]).magnitude / 2f;
                    hechas.Add((pieza, esculpida, marco, enCabeza, marco.lugar != Vector3.zero && marco.lugar != cuerpo.cinturon.lugar, area));
                }
            }

            foreach (var (pieza, esculpida, marco, enCabeza, rigida, area) in hechas)
            {
                // Los triángulos se reparten según el tamaño, con un mínimo para lo pequeño.
                var total = hechas.Where(h => h.enCabeza == enCabeza).Sum(h => Mathf.Sqrt(h.area) * h.area + 0.0004f);
                var caras = CarasPorPieza + Mathf.RoundToInt((enCabeza ? CarasDeCabeza : CarasDelResto) * (Mathf.Sqrt(area) * area + 0.0004f) / total);
                var (normales, colores) = (esculpida.normals, esculpida.colors);
                var datos = new List<Vector4>();
                esculpida.GetUVs(0, datos);
                var (p, t) = Simplificador.Reducir(esculpida.vertices, esculpida.triangles, caras, null, out var de);
                // La cara y el casco se miran más de cerca.
                tallas.Add(new Talla { pieza = pieza, puntos = p, triangulos = t, desde = malla.triangulos.Count, detalle = enCabeza ? 1.6f : 1f });
                var primero = malla.puntos.Count;
                var lugares = p.Select(q => marco.lugar + marco.giro * q).ToArray();
                var unico = !enCabeza && rigida ? HuesoDe(malla, delCuerpo, lugares) : -1;
                for (var i = 0; i < p.Length; i++)
                {
                    malla.puntos.Add(lugares[i]);
                    malla.normales.Add(marco.giro * normales[de[i]]);
                    malla.colores.Add(new Color(1f, 1f, 1f, colores[de[i]].a));
                    malla.tela.Add(Vector2.zero);
                    var d = datos[de[i]];
                    malla.datos.Add(new Vector4(d.x, d.y, d.z, 0f));
                    malla.pesos.Add(enCabeza ? Entero(cabeza) : unico >= 0 ? Entero(unico) : Cercano(malla, delCuerpo, lugares[i]));
                }
                malla.triangulos.AddRange(t.Select(v => v + primero));
                Object.DestroyImmediate(esculpida);
            }
            return tallas;
        }

        // Los colores de las piezas van en una imagen: con tan pocos puntos, puestos en ellos se correrían de uno a otro. La cuarta
        // cifra guarda lo que brilla solo, como los ojos.
        static Texture2D Pintar(string clave, Malla malla, List<Talla> tallas)
        {
            var desplegada = new Mesh { indexFormat = IndexFormat.UInt32 };
            desplegada.SetVertices(tallas.SelectMany(t => t.puntos.Select(p => p * t.detalle)).ToList());
            var (indices, base0) = (new List<int>(), 0);
            foreach (var talla in tallas)
            {
                indices.AddRange(talla.triangulos.Select(t => t + base0));
                base0 += talla.puntos.Length;
            }
            desplegada.SetTriangles(indices, 0);
            desplegada.RecalculateNormals();
            var uv = Unwrapping.GeneratePerTriangleUV(desplegada, new UnwrapParam { angleError = 0.12f, areaError = 0.2f, hardAngle = 75f, packMargin = 3f / LadoDeColores });
            Object.DestroyImmediate(desplegada);
            if (uv == null || uv.Length != indices.Count)
                throw new Exception($"No se pudieron desplegar las piezas de {clave}.");

            // Un punto que cae en dos sitios de la imagen se repite.
            var primero = tallas[0].desde;
            var sitios = new Dictionary<(int, Vector2Int), int>();
            var puestos = new HashSet<int>();
            for (var k = 0; k < uv.Length; k++)
            {
                var v = malla.triangulos[primero + k];
                var llave = (v, Vector2Int.RoundToInt(uv[k] * (LadoDeColores * 4f)));
                if (!sitios.TryGetValue(llave, out var n))
                {
                    n = v;
                    if (!puestos.Add(v))
                    {
                        n = malla.puntos.Count;
                        malla.puntos.Add(malla.puntos[v]);
                        malla.normales.Add(malla.normales[v]);
                        malla.colores.Add(malla.colores[v]);
                        malla.tela.Add(default);
                        malla.datos.Add(malla.datos[v]);
                        malla.pesos.Add(malla.pesos[v]);
                    }
                    malla.tela[n] = uv[k];
                    sitios[llave] = n;
                }
                malla.triangulos[primero + k] = n;
            }

            const int lado = LadoDeColores;
            var pixeles = new Color[lado * lado];
            var lleno = new bool[lado * lado];
            foreach (var talla in tallas)
                System.Threading.Tasks.Parallel.For(0, talla.triangulos.Length / 3, i =>
                {
                    var k = talla.desde - primero + i * 3;
                    var (a, b, c) = (uv[k] * lado, uv[k + 1] * lado, uv[k + 2] * lado);
                    var (pa, pb, pc) = (talla.puntos[talla.triangulos[i * 3]], talla.puntos[talla.triangulos[i * 3 + 1]], talla.puntos[talla.triangulos[i * 3 + 2]]);
                    var doble = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
                    if (Mathf.Abs(doble) < 1e-6f)
                        return;
                    var (x0, x1) = (Mathf.Max(0, (int)Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1), Mathf.Min(lado - 1, (int)Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1));
                    var (y0, y1) = (Mathf.Max(0, (int)Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1), Mathf.Min(lado - 1, (int)Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1));
                    for (var y = y0; y <= y1; y++)
                    for (var x = x0; x <= x1; x++)
                    {
                        var q = new Vector2(x + 0.5f, y + 0.5f);
                        var s = ((q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y)) / doble;
                        var t = ((b.x - a.x) * (q.y - a.y) - (q.x - a.x) * (b.y - a.y)) / doble;
                        if (s < -0.02f || t < -0.02f || s + t > 1.02f)
                            continue;
                        pixeles[y * lado + x] = Tinta(talla.pieza, pa + (pb - pa) * s + (pc - pa) * t);
                        lleno[y * lado + x] = true;
                    }
                });

            // Alrededor de cada trozo se repite su color, para que al reducir la imagen no asome el fondo.
            for (var vuelta = 0; vuelta < 6; vuelta++)
            {
                var (antes, colores) = ((bool[])lleno.Clone(), (Color[])pixeles.Clone());
                System.Threading.Tasks.Parallel.For(1, lado - 1, y =>
                {
                    for (var x = 1; x < lado - 1; x++)
                    {
                        if (antes[y * lado + x])
                            continue;
                        var (suma, n) = (Color.clear, 0);
                        foreach (var vecino in new[] { y * lado + x - 1, y * lado + x + 1, (y - 1) * lado + x, (y + 1) * lado + x })
                            if (antes[vecino])
                                (suma, n) = (suma + colores[vecino], n + 1);
                        if (n == 0)
                            continue;
                        pixeles[y * lado + x] = suma / n;
                        lleno[y * lado + x] = true;
                    }
                });
            }

            var imagen = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
            imagen.SetPixels(pixeles);
            var ruta = $"{Taller}{clave}_colores.png";
            File.WriteAllBytes(ruta, imagen.EncodeToPNG());
            Object.DestroyImmediate(imagen);
            AssetDatabase.ImportAsset(ruta);
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.alphaIsTransparency = false;
            importador.wrapMode = TextureWrapMode.Clamp;
            importador.maxTextureSize = lado;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = lado, format = TextureImporterFormat.ASTC_8x8 });
            importador.SaveAndReimport();
            Debug.Log($"MAPA colores {clave}: ocupan el {lleno.Count(p => p) * 100f / lleno.Length:0} %");
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        static Color Tinta(Pieza pieza, Vector3 p)
        {
            var pintura = pieza.pintura(p);
            // Un poco de grano, según el material: mechones, tejido o arañazos.
            var grano = pintura.grano switch
            {
                Grano.Pelo => 0.5f + 0.55f * Escultor.Ruido(new Vector3(p.x * 420f, p.y * 90f, p.z * 420f)),
                Grano.Metal => 0.8f + 0.22f * Escultor.Ruido(new Vector3(p.x * 60f, p.y * 260f, p.z * 60f)),
                Grano.Liso => 1f,
                _ => 0.86f + 0.22f * Escultor.Ruido(p * 240f)
            };
            var c = (pintura.color.linear * grano).gamma;
            c.a = Mathf.Clamp01(pintura.luz);
            return c;
        }

        static BoneWeight Entero(int hueso) => new() { boneIndex0 = hueso, weight0 = 1f };

        // El hueso que más se repite en el cuerpo bajo la pieza: las placas rígidas no se doblan.
        static int HuesoDe(Malla malla, int delCuerpo, Vector3[] puntos)
        {
            var salto = Mathf.Max(1, puntos.Length / 40);
            return puntos.Where((_, i) => i % salto == 0).Select(p => Cercano(malla, delCuerpo, p).boneIndex0)
                .GroupBy(h => h).OrderByDescending(g => g.Count()).First().Key;
        }

        // Se mueve como el cuerpo que tiene debajo, promediando para que una tela larga no se rasgue entre las dos piernas.
        static BoneWeight Cercano(Malla malla, int delCuerpo, Vector3 p)
        {
            var cerca = float.MaxValue;
            for (var i = 0; i < delCuerpo; i += 2)
                cerca = Mathf.Min(cerca, (malla.puntos[i] - p).sqrMagnitude);
            var alcance = Mathf.Sqrt(cerca) + 0.05f;
            var suma = new Dictionary<int, float>();
            for (var i = 0; i < delCuerpo; i++)
            {
                var d = (malla.puntos[i] - p).magnitude;
                if (d > alcance)
                    continue;
                var k = Mathf.Pow(1f - d / (alcance + 0.001f), 2f) + 1e-4f;
                var w = malla.pesos[i];
                suma[w.boneIndex0] = suma.GetValueOrDefault(w.boneIndex0) + w.weight0 * k;
                suma[w.boneIndex1] = suma.GetValueOrDefault(w.boneIndex1) + w.weight1 * k;
            }
            var orden = suma.OrderByDescending(s => s.Value).Take(2).ToArray();
            var total = orden.Sum(o => o.Value);
            return new BoneWeight
            {
                boneIndex0 = orden[0].Key, weight0 = orden[0].Value / total,
                boneIndex1 = orden.Length > 1 ? orden[1].Key : 0, weight1 = orden.Length > 1 ? orden[1].Value / total : 0f
            };
        }

        /// <summary>Los muñecos en el mapa del templo, para revisarlos sin abrir el juego.</summary>
        public static void Fotos()
        {
            ShaderUtil.allowAsyncCompilation = false;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var mapa = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Mapas/templo.prefab")).GetComponent<Mapa>();
            typeof(Mapa).GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(mapa, null);
            Physics.SyncTransforms();
            var colores = new[] { new Color(0.85f, 0.12f, 0.1f), new Color(0.1f, 0.3f, 0.85f), new Color(0.1f, 0.6f, 0.2f), new Color(0.95f, 0.75f, 0.1f), Color.white, new Color(0.1f, 0.1f, 0.1f) };
            var claves = (Environment.GetEnvironmentVariable("OPS") ?? string.Join(",", Operadores.Todos.Select(o => o.clave))).Split(',');
            var pasos = new[] { Vector3.zero, Vector3.forward * 4.4f, Vector3.back * 4.4f, Vector3.right * 4.4f };
            var camara = new GameObject("Camara").AddComponent<Camera>();
            (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane, camara.allowHDR, camara.clearFlags) = (42f, 0.05f, 90f, false, CameraClearFlags.SolidColor);
            var carpeta = Environment.GetEnvironmentVariable("SS") + "/templo/";
            Directory.CreateDirectory(carpeta);
            foreach (var deEspaldas in new[] { false, true })
            {
                var puestos = claves.Select((clave, i) =>
                {
                    var muneco = Muneco.Crear(clave, CatalogoArmas.Todas[i % CatalogoArmas.Todas.Length], null, colores[i % colores.Length], true);
                    muneco.transform.SetPositionAndRotation(new Vector3((i - (claves.Length - 1) / 2f) * 1.25f, 0f, 14.2f), Quaternion.Euler(0f, deEspaldas ? 160f : -20f, 0f));
                    var animador = muneco.GetComponent<Animator>();
                    animador.Rebind();
                    muneco.Mover(muneco.transform.TransformDirection(pasos[i % pasos.Length]), i % 3 * 8f - 6f);
                    var paso = pasos[i % pasos.Length] / 4.4f;
                    animador.SetFloat("x", paso.x);
                    animador.SetFloat("z", paso.z);
                    animador.Update(0.4f);
                    typeof(Muneco).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(muneco, null);
                    return muneco.gameObject;
                }).ToArray();
                camara.transform.SetPositionAndRotation(new Vector3(0f, 1.35f, 14.2f + 1.05f * claves.Length + 1.6f), Quaternion.Euler(3f, 180f, 0f));
                Obra.Fotografiar(camara, carpeta + (deEspaldas ? "munecos_espalda.jpg" : "munecos_frente.jpg"), 1400, 620);
                foreach (var objeto in puestos)
                    Object.DestroyImmediate(objeto);
            }
            Debug.Log("MAPA fotos de muñecos listas");
        }

        public static void PrepararYFotos()
        {
            Preparar();
            Fotos();
        }

        // --- Material -------------------------------------------------------------------

        static Material Material(Operador operador, Texture2D colores)
        {
            var ruta = $"{Taller}{operador.clave}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(Shader.Find("LightWars/Muneco")), ruta);
            material.shader = Shader.Find("LightWars/Muneco");
            material.SetTexture("_Colores", colores);
            material.SetTexture("_Camuflaje", AssetDatabase.LoadAssetAtPath<Texture2D>(Taller + "camuflaje.png"));
            material.SetColor("_Tela", operador.tela);
            material.SetColor("_Clara", operador.manchaClara);
            material.SetColor("_Oscura", operador.manchaOscura);
            material.SetColor("_Chaleco", operador.chaleco);
            material.SetColor("_Correaje", operador.correaje);
            material.SetColor("_Guantes", operador.guantes);
            material.SetColor("_Borde", operador.borde);
            EditorUtility.SetDirty(material);
            return material;
        }

        // Rojo: manchas claras. Verde: manchas oscuras. Azul: trama y suciedad. Cada personaje pone sus colores.
        static void Camuflaje()
        {
            const int lado = 512;
            var textura = new Texture2D(lado, lado, TextureFormat.RGB24, false);
            var pixeles = new Color[lado * lado];
            // Se funde con su copia corrida para que un borde encaje con el otro.
            float Ruido(float u, float v, float a, float b, float corre)
            {
                float N(float x, float y) => Mathf.PerlinNoise(x * a + corre, y * b + corre);
                return Mathf.Lerp(Mathf.Lerp(N(u, v), N(u + 1f, v), 1f - u), Mathf.Lerp(N(u, v + 1f), N(u + 1f, v + 1f), 1f - u), 1f - v);
            }
            for (var y = 0; y < lado; y++)
            for (var x = 0; x < lado; x++)
            {
                var (u, v) = (x / (float)lado, y / (float)lado);
                var mordido = 0.2f * (Ruido(u, v, 70f, 70f, 2f) - 0.5f);
                var trama = 0.9f + 0.07f * Mathf.PerlinNoise(u * 180f, v * 60f) + 0.06f * Mathf.PerlinNoise(u * 40f, v * 200f);
                var sucio = 0.75f + 0.28f * Ruido(u, v, 9f, 9f, 5f);
                pixeles[y * lado + x] = new Color(Mathf.InverseLerp(0.55f, 0.59f, Ruido(u, v, 13f, 21f, 1.7f) + mordido),
                    Mathf.InverseLerp(0.58f, 0.62f, Ruido(u, v, 15f, 25f, 11f) + mordido), Mathf.Clamp01(trama * sucio));
            }
            textura.SetPixels(pixeles);
            File.WriteAllBytes(Taller + "camuflaje.png", textura.EncodeToPNG());
            Object.DestroyImmediate(textura);
            AssetDatabase.ImportAsset(Taller + "camuflaje.png");
            var importador = (TextureImporter)AssetImporter.GetAtPath(Taller + "camuflaje.png");
            importador.sRGBTexture = false;
            importador.wrapMode = TextureWrapMode.Repeat;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 512, format = TextureImporterFormat.ASTC_6x6 });
            importador.SaveAndReimport();
        }
    }
}
