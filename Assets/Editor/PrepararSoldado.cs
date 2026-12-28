using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LightWars.Combate;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Viste el soldado de Assets/Modelos/Soldado como cada uno de los <see cref="Operadores"/>, lo
    /// fotografía y guarda las imágenes que usan el lobby y la sala (Assets/Resources/Soldado); también ajusta los
    /// fondos y los iconos. Van por capas para que cada personaje pueda llevar cualquier arma: el personaje entero sin
    /// ella, su camiseta en blanco, que el juego pinta encima del color de cada jugador, y el arma con el hueco de las
    /// manos. Solo hay que repetirlo desde el menú si cambia algo de aquí. Tarda unos diez minutos.
    /// </summary>
    public static class PrepararSoldado
    {
        const string Modelo = "Assets/Modelos/Soldado/soldado.fbx";
        const string Destino = "Assets/Resources/Soldado/";
        const string Pose = "CharacterArmature|Idle";
        // De aquí se copian los dedos cerrados de la mano derecha.
        const string PoseDeAgarre = "CharacterArmature|Idle_Gun";
        const float SegundoDeLaPose = 0.5f;

        const int Ancho = 860;
        const int Alto = 1500;
        // Se dibuja al doble y se reduce, para que los bordes queden suaves.
        const int Muestras = 2;

        // Lo que entra en la foto, en metros. FiguraSoldado cuenta con esta medida para que todos salgan a su tamaño.
        const float AltoVisible = 2.26f;
        const float SueloVisible = -0.09f;

        // Dónde y hacia dónde sujeta el arma, visto de frente.
        static readonly Vector3 Empunadura = new(-0.15f, 1.17f, -0.27f);
        static readonly Vector3 Canon = new(0.86f, -0.36f, -0.16f);
        // El costado del arma mira a la cámara.
        static readonly Quaternion GiroArma = Quaternion.LookRotation(Canon, new Vector3(0.36f, 0.86f, -0.25f));
        // A cuántos metros de la empuñadura la sujeta la otra mano, en cada postura de CatalogoArmas.
        static readonly Dictionary<string, float> ManoDelantera = new() { ["larga"] = 0.28f, ["corta"] = 0.13f };

        [MenuItem("LightWars/Preparar soldado")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            foreach (var operador in Operadores.Todos)
                Fotografiar(operador, Destino, 1f);
            foreach (var arma in CatalogoArmas.Todas)
                FotografiarArma(arma, Destino);
            AjustarImagenes();
        }

        public static void AjustarImagenes()
        {
            AssetDatabase.Refresh();
            foreach (var carpeta in new[] { Destino, "Assets/Resources/Fondos/", "Assets/Resources/Iconos/" })
            foreach (var ruta in Directory.GetFiles(carpeta).Where(r => !r.EndsWith(".meta") && !r.EndsWith(".txt")))
                AjustarImagen(ruta);
        }

        /// <param name="grosor">Más de 1 modela las piezas con menos detalle, para probar más rápido.</param>
        public static void Fotografiar(Operador operador, string destino, float grosor)
        {
            // Entre una postura y otra las piezas solo cambian de sitio: se modelan una vez.
            var mallas = new Dictionary<string, Mesh>();
            foreach (var postura in ManoDelantera.Keys)
            {
                var camara = MontarEstudio(operador.borde);
                var soldado = Posar(postura, out var huesos);
                var cuerpo = Medir(soldado.transform, huesos, operador);
                Vestir(soldado, operador, out var camiseta, out var resto);
                var otros = resto.Concat(Esculpir(soldado.transform, operador.vestir(cuerpo), mallas, grosor)).ToArray();

                var entero = Disparar(camara);
                var silueta = Silueta(camara, camiseta.Concat(otros).ToArray(), Array.Empty<Renderer>());
                Guardar(destino + operador.clave + "_" + postura, entero, silueta, Resplandor(camara));

                // La camiseta sola: lo demás la tapa donde corresponde, pero no se guarda.
                var parte = Silueta(camara, camiseta, otros);
                foreach (var pieza in camiseta)
                    pieza.sharedMaterial = EnBlanco(pieza.sharedMaterial, pieza.name == "manga");
                Guardar(destino + operador.clave + "_" + postura + "_camiseta", Disparar(camara), parte, null);
            }
            foreach (var malla in mallas.Values)
                Object.DestroyImmediate(malla);
        }

        /// <summary>El arma sola, sin lo que tapan las manos y con la sombra que deja en el cuerpo.</summary>
        public static void FotografiarArma(DatosArma datos, string destino)
        {
            var camara = MontarEstudio(Color.black);
            var soldado = Posar(datos.Postura, out var huesos);
            // Con el uniforme de cualquiera: solo se usan el bulto de los brazos y el tono de la sombra.
            var operador = Operadores.Todos[0];
            var cuerpo = Medir(soldado.transform, huesos, operador);
            Vestir(soldado, operador, out var camiseta, out var resto);
            var brazales = Esculpir(soldado.transform, Operadores.Brazales(cuerpo), new Dictionary<string, Mesh>(), 1f);
            var todo = camiseta.Concat(resto).Concat(brazales).ToArray();
            foreach (var pieza in todo)
                pieza.sharedMaterial = EnBlanco(pieza.sharedMaterial, false);

            var sinArma = Reducir(Disparar(camara));
            var arma = Object.Instantiate(Resources.Load<GameObject>("Armas/" + datos.Clave));
            arma.transform.SetPositionAndRotation(Empunadura, GiroArma);
            var partes = arma.GetComponentsInChildren<Renderer>();
            foreach (var parte in partes)
                parte.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            var conSombra = Reducir(Disparar(camara));
            foreach (var parte in partes)
                parte.shadowCastingMode = ShadowCastingMode.On;

            var sombra = new Color[sinArma.Length];
            var bulto = Reducir(Silueta(camara, todo, partes));
            for (var n = 0; n < sombra.Length; n++)
                sombra[n].a = Mathf.Clamp01(1f - conSombra[n].grayscale / Mathf.Max(sinArma[n].grayscale, 0.02f)) * bulto[n].r;
            sombra = Difuminar(Difuminar(sombra, 2, 1, Ancho), 2, Ancho, Alto);
            Guardar(destino + "arma_" + datos.Clave, Disparar(camara), Silueta(camara, partes, todo), null, sombra);
        }

        // Escena vacía con las luces y la cámara del estudio.
        static Camera MontarEstudio(Color borde)
        {
            // Sin esto las primeras fotos salen con un material provisional.
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Iluminar(borde);
            return CrearCamara();
        }

        // El soldado de pie, con las manos donde van a quedar en el arma.
        static GameObject Posar(string postura, out Dictionary<string, Transform> huesos)
        {
            var soldado = DePie(out huesos);
            soldado.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));

            var arriba = GiroArma * Vector3.up;
            Agarrar(huesos, "R", Empunadura - arriba * 0.05f, new Vector3(-0.7f, -0.5f, 0.25f), Canon);
            Agarrar(huesos, "L", Empunadura + Canon.normalized * ManoDelantera[postura] - arriba * 0.02f,
                new Vector3(0.8f, -0.5f, 0.2f), new Vector3(-0.5f, 0.35f, -0.6f));
            return soldado;
        }

        /// <summary>Dónde queda cada mano respecto al arma. Vale para cualquier postura del cuerpo.</summary>
        internal static (Pose derecha, Pose izquierda) Agarres(string postura)
        {
            var soldado = Posar(postura, out var huesos);
            var alArma = Quaternion.Inverse(GiroArma);
            Pose Mano(string hueso) => new(alArma * (huesos[hueso].position - Empunadura), alArma * huesos[hueso].rotation);
            var manos = (Mano("Wrist.R"), Mano("Wrist.L"));
            Object.DestroyImmediate(soldado);
            return manos;
        }

        /// <summary>El soldado mirando hacia +z, con los brazos caídos y los dedos cerrados.</summary>
        internal static GameObject DePie(out Dictionary<string, Transform> huesos)
        {
            var soldado = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Modelo));
            var clips = AssetDatabase.LoadAllAssetsAtPath(Modelo).OfType<AnimationClip>().ToArray();
            huesos = soldado.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            clips.First(c => c.name == PoseDeAgarre).SampleAnimation(soldado, 0f);
            var dedos = huesos["Wrist.R"].GetComponentsInChildren<Transform>().Skip(1)
                .Select(t => (t.name, t.localRotation)).ToArray();
            clips.First(c => c.name == Pose).SampleAnimation(soldado, SegundoDeLaPose);
            foreach (var (nombre, giro) in dedos)
            {
                huesos[nombre].localRotation = giro;
                // La mano izquierda es el reflejo de la derecha.
                huesos[nombre.Replace(".R", ".L")].localRotation = new Quaternion(giro.x, -giro.y, -giro.z, giro.w);
            }
            return soldado;
        }

        internal static Cuerpo Medir(Transform soldado, Dictionary<string, Transform> huesos, Operador operador)
        {
            Vector3 Lugar(string hueso) => soldado.InverseTransformPoint(huesos[hueso].position);
            var puntos = new List<(Vector3 lugar, string hueso, string malla)>();
            foreach (var origen in soldado.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var fija = new Mesh { indexFormat = IndexFormat.UInt32 };
                origen.BakeMesh(fija, true);
                var (vertices, pesos) = (fija.vertices, origen.sharedMesh.boneWeights);
                puntos.AddRange(fija.triangles.Select(v => (soldado.InverseTransformPoint(origen.transform.TransformPoint(vertices[v])),
                    origen.bones[pesos[v].boneIndex0].name, origen.name)));
            }

            // Un brazo o una pierna: por dónde pasa su centro, hacia dónde mira y cuánto mide de grueso.
            Miembro Miembro(string arriba, string abajo, Vector3 frente)
            {
                var (inicio, fin) = (Lugar(arriba), Lugar(abajo));
                var eje = (inicio - fin).normalized;
                var giro = Quaternion.LookRotation(Vector3.ProjectOnPlane(frente, eje), eje);
                var largo = Vector3.Distance(inicio, fin);
                var suyos = puntos.Where(q => q.hueso == arriba && !q.malla.EndsWith("Feet")).Select(q => Quaternion.Inverse(giro) * (q.lugar - inicio))
                    .Where(q => q.y < -largo * 0.25f && q.y > -largo * 0.75f).ToArray();
                var centro = new Vector3((suyos.Min(q => q.x) + suyos.Max(q => q.x)) / 2f, 0f, (suyos.Min(q => q.z) + suyos.Max(q => q.z)) / 2f);
                return new Miembro
                {
                    marco = new Marco(inicio + giro * centro, giro), largo = largo,
                    radio = suyos.Average(q => new Vector2(q.x - centro.x, q.z - centro.z).magnitude)
                };
            }

            Miembro Pierna(string lado)
            {
                var tobillo = Lugar("Foot." + lado);
                var punta = puntos.Where(q => q.malla.EndsWith("Feet") && q.lugar.y < 0.06f && q.lugar.x > 0f == tobillo.x > 0f)
                    .Select(q => Vector3.ProjectOnPlane(q.lugar - tobillo, Vector3.up)).OrderByDescending(q => q.magnitude).First();
                return Miembro("LowerLeg." + lado, "Foot." + lado, punta);
            }

            var cadera = Lugar("Hips");
            var frenteCadera = Vector3.ProjectOnPlane(soldado.InverseTransformDirection(huesos["Hips"].forward), Vector3.up);
            var giroCadera = Quaternion.LookRotation(frenteCadera);
            const float alturaCinturon = 0.985f;
            var cintura = puntos.Where(q => Mathf.Abs(q.lugar.y - alturaCinturon) < 0.035f && q.hueso is "Hips" or "Abdomen" or "UpperLeg.R" or "UpperLeg.L")
                .Where(q => Mathf.Abs(q.lugar.y - alturaCinturon) < 0.035f)
                .Select(q => Quaternion.Inverse(giroCadera) * (q.lugar - new Vector3(cadera.x, alturaCinturon, cadera.z))).ToArray();
            var (minimo, maximo) = (cintura.Aggregate(Vector3.Min), cintura.Aggregate(Vector3.Max));

            return new Cuerpo
            {
                // El hueso de la cabeza está en la nuca; las piezas se modelan alrededor de su centro.
                cabeza = Lugar("Head") + new Vector3(0f, 0.12f, 0.02f),
                cuello = Lugar("Neck") + new Vector3(0f, 0.03f, 0f),
                pecho = Lugar("Chest"),
                cadera = cadera,
                hombroDerecho = Lugar("UpperArm.R"), hombroIzquierdo = Lugar("UpperArm.L"),
                codoDerecho = Lugar("LowerArm.R"), codoIzquierdo = Lugar("LowerArm.L"),
                mirada = Quaternion.Euler(operador.inclinacion, operador.giro, 0f),
                piernaDerecha = Pierna("R"), piernaIzquierda = Pierna("L"),
                brazoDerecho = Miembro("LowerArm.R", "Wrist.R", new Vector3(0.6f, 0.2f, 0.75f)),
                brazoIzquierdo = Miembro("LowerArm.L", "Wrist.L", new Vector3(-0.6f, 0.2f, 0.75f)),
                cinturon = new Marco(new Vector3(cadera.x, alturaCinturon, cadera.z) + giroCadera * new Vector3((minimo.x + maximo.x) / 2f, 0f, (minimo.z + maximo.z) / 2f), giroCadera),
                cintura = new Vector2((maximo.x - minimo.x) / 2f, (maximo.z - minimo.z) / 2f),
                relieve = new Relieve(puntos.Where(q => !q.malla.EndsWith("Head") && !Regex.IsMatch(q.hueso, "LowerArm|Wrist|Index|Middle|Ring|Pinky|Thumb"))
                    .Select(q => q.lugar).ToArray())
            };
        }

        static Renderer[] Esculpir(Transform soldado, IEnumerable<(Marco marco, Pieza[] piezas)> grupos, Dictionary<string, Mesh> mallas,
            float grosor)
        {
            var material = new Material(Shader.Find("Hidden/LightWars/Operador"));
            return grupos.SelectMany((grupo, g) => grupo.piezas.Select((pieza, n) =>
            {
                pieza.paso *= grosor;
                if (!mallas.TryGetValue($"{g}.{n}", out var malla))
                {
                    mallas[$"{g}.{n}"] = malla = Escultor.Esculpir(pieza, grupo.piezas);
                    // Para que no desaparezca al vaciar la escena entre una postura y otra.
                    malla.hideFlags = HideFlags.HideAndDontSave;
                }
                var objeto = new GameObject(pieza.nombre, typeof(MeshFilter), typeof(MeshRenderer));
                objeto.transform.SetParent(soldado, false);
                objeto.transform.SetLocalPositionAndRotation(grupo.marco.lugar, grupo.marco.giro);
                objeto.GetComponent<MeshFilter>().sharedMesh = malla;
                var dibujo = objeto.GetComponent<MeshRenderer>();
                dibujo.sharedMaterial = material;
                return (Renderer)dibujo;
            }).ToArray()).ToArray();
        }

        // --- Pose ---------------------------------------------------------------

        static void Agarrar(Dictionary<string, Transform> huesos, string lado, Vector3 destino,
            Vector3 codo, Vector3 dedos)
        {
            var (brazo, antebrazo, muneca) = (huesos["UpperArm." + lado], huesos["LowerArm." + lado], huesos["Wrist." + lado]);
            // La muñeca queda un poco por detrás de lo que agarra la mano.
            destino -= dedos.normalized * 0.06f;
            var (largoBrazo, largoAntebrazo) = (Vector3.Distance(brazo.position, antebrazo.position),
                Vector3.Distance(antebrazo.position, muneca.position));
            var hacia = destino - brazo.position;
            var distancia = Mathf.Min(hacia.magnitude, largoBrazo + largoAntebrazo - 0.002f);
            hacia.Normalize();
            var coseno = Mathf.Clamp((largoBrazo * largoBrazo + distancia * distancia - largoAntebrazo * largoAntebrazo)
                / (2f * largoBrazo * distancia), -1f, 1f);
            var puntoCodo = brazo.position + hacia * (largoBrazo * coseno)
                + Vector3.ProjectOnPlane(codo, hacia).normalized * (largoBrazo * Mathf.Sqrt(1f - coseno * coseno));

            Girar(brazo, antebrazo.position - brazo.position, puntoCodo - brazo.position);
            Girar(antebrazo, muneca.position - antebrazo.position, brazo.position + hacia * distancia - antebrazo.position);
            var punta = muneca.GetComponentsInChildren<Transform>().Where(t => t != muneca)
                .OrderByDescending(t => Vector3.Distance(t.position, muneca.position)).First();
            Girar(muneca, punta.position - muneca.position, dedos);
        }

        static void Girar(Transform hueso, Vector3 desde, Vector3 hasta) =>
            hueso.rotation = Quaternion.FromToRotation(desde, hasta) * hueso.rotation;

        // --- Ropa ---------------------------------------------------------------

        static void Vestir(GameObject soldado, Operador operador, out Renderer[] camiseta, out Renderer[] resto)
        {
            // La cabeza del modelo no se usa: cada operador trae la suya.
            var piezas = soldado.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(Separar).ToList();
            var tela = Material(Color.white, 0.14f, Tela(operador));
            var chaleco = Material(operador.chaleco, 0.2f, Tela(null));
            var correaje = Material(operador.correaje, 0.28f, Tela(null));
            var guantes = Material(operador.guantes, 0.3f, null);
            foreach (var (pieza, parte) in piezas)
                pieza.sharedMaterial = parte switch
                {
                    "manga" or "pantalon" => tela,
                    "chaleco" => chaleco,
                    "guantes" => guantes,
                    _ => correaje
                };

            camiseta = piezas.Where(p => p.parte is "manga" or "chaleco").Select(p => (Renderer)p.pieza).ToArray();
            resto = piezas.Where(p => p.parte is not ("manga" or "chaleco")).Select(p => (Renderer)p.pieza).ToArray();
        }

        // Cada material del modelo pasa a ser una pieza fija. Los guantes y el chaleco comparten uno: los separa el hueso.
        static IEnumerable<(MeshRenderer pieza, string parte)> Separar(SkinnedMeshRenderer origen)
        {
            var fija = new Mesh { indexFormat = IndexFormat.UInt32 };
            origen.enabled = false;
            if (origen.name.EndsWith("Head"))
                yield break;
            origen.BakeMesh(fija, true);
            var pesos = origen.sharedMesh.boneWeights;
            var nombres = origen.bones.Select(b => b.name).ToArray();
            var puntos = fija.vertices.Select(origen.transform.TransformPoint).ToArray();
            var reposo = origen.sharedMesh.vertices;
            var enCuerpo = origen.name.EndsWith("Body");

            for (var i = 0; i < fija.subMeshCount; i++)
            {
                var material = origen.sharedMaterials[i].name;
                var grupos = fija.GetTriangles(i).Select((v, n) => (v, n)).GroupBy(p => p.n / 3, p => p.v)
                    .GroupBy(t => Parte(material, enCuerpo, nombres[pesos[t.First()].boneIndex0]));
                foreach (var grupo in grupos)
                {
                    var indices = grupo.SelectMany(t => t).ToArray();
                    var malla = new Mesh { indexFormat = IndexFormat.UInt32 };
                    malla.vertices = indices.Select(v => puntos[v]).ToArray();
                    // Como si la tela se proyectara de frente sobre el soldado en reposo.
                    malla.uv2 = indices.Select(v => (Vector2)origen.transform.TransformPoint(reposo[v]) * 1.6f).ToArray();
                    malla.colors = indices.Select(_ => Color.white).ToArray();
                    malla.SetUVs(0, new Vector4[indices.Length]);
                    malla.triangles = Enumerable.Range(0, indices.Length).ToArray();
                    malla.normals = Suavizar(malla.vertices);
                    var pieza = new GameObject(grupo.Key, typeof(MeshFilter), typeof(MeshRenderer));
                    pieza.transform.SetParent(origen.transform.root, true);
                    pieza.GetComponent<MeshFilter>().sharedMesh = malla;
                    yield return (pieza.GetComponent<MeshRenderer>(), grupo.Key);
                }
            }
        }

        internal static string Parte(string material, bool enCuerpo, string hueso)
        {
            if (material == "Skin")
                return "guantes";
            if (!enCuerpo)
                return material == "Swat" ? "pantalon" : "correaje";
            if (material == "Swat")
                return "manga";
            var enTronco = hueso is "Chest" or "Torso" or "Abdomen" or "Hips" or "Neck" || hueso.StartsWith("Shoulder")
                || hueso.StartsWith("UpperArm");
            return enTronco ? "chaleco" : "correaje";
        }

        // Normales medias entre las caras que se tocan y casi miran igual: quita el aspecto de papel doblado.
        internal static Vector3[] Suavizar(Vector3[] puntos)
        {
            var caras = new Vector3[puntos.Length / 3];
            for (var i = 0; i < caras.Length; i++)
                caras[i] = Vector3.Cross(puntos[i * 3 + 1] - puntos[i * 3], puntos[i * 3 + 2] - puntos[i * 3]);
            var vecinas = Enumerable.Range(0, puntos.Length).ToLookup(i => Vector3Int.RoundToInt(puntos[i] * 5000f), i => i / 3);
            return puntos.Select((p, i) =>
            {
                var propia = caras[i / 3].normalized;
                return vecinas[Vector3Int.RoundToInt(p * 5000f)].Select(c => caras[c])
                    .Where(c => Vector3.Dot(c.normalized, propia) > 0.5f)
                    .Aggregate(Vector3.zero, (suma, c) => suma + c).normalized;
            }).ToArray();
        }

        static Material Material(Color color, float brillo, Texture2D textura)
        {
            var material = new Material(Shader.Find("Hidden/LightWars/Operador"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Brillo", brillo);
            material.SetFloat("_Grano", (float)Grano.Tela);
            material.SetTexture("_BaseMap", textura);
            return material;
        }

        static Material EnBlanco(Material original, bool esManga)
        {
            var blanco = new Material(original);
            // El chaleco un poco más oscuro que las mangas, para que se siga distinguiendo.
            blanco.SetColor("_BaseColor", esManga ? Color.white : new Color(0.62f, 0.62f, 0.62f));
            if (esManga)
                blanco.SetTexture("_BaseMap", Tela(new Operador { tela = Color.white, manchaClara = new Color(0.9f, 0.9f, 0.9f), manchaOscura = new Color(0.68f, 0.68f, 0.68f) }));
            return blanco;
        }

        // Tela con el camuflaje del operador, su trama y suciedad. Sin operador es la del chaleco, con cintas cosidas.
        static Texture2D Tela(Operador operador)
        {
            const int lado = 1024;
            var textura = new Texture2D(lado, lado, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var pixeles = new Color[lado * lado];
            for (var y = 0; y < lado; y++)
            for (var x = 0; x < lado; x++)
            {
                var (u, v) = (x / (float)lado, y / (float)lado);
                var trama = 0.94f + 0.06f * Mathf.PerlinNoise(u * 180f, v * 60f) + 0.05f * Mathf.PerlinNoise(u * 40f + 9f, v * 200f);
                var sucio = 0.72f + 0.5f * Mathf.PerlinNoise(u * 9f + 3f, v * 9f + 7f) * Mathf.PerlinNoise(u * 23f, v * 23f + 5f) * 2f;
                var tono = Color.white;
                if (operador != null)
                {
                    // Manchas alargadas de tres tonos, con el borde mordido.
                    var (a, b) = (u + 0.03f * Mathf.PerlinNoise(u * 30f, v * 30f), v + 0.03f * Mathf.PerlinNoise(u * 30f + 7f, v * 30f));
                    var mordido = 0.22f * (Mathf.PerlinNoise(u * 75f, v * 75f + 2f) - 0.5f);
                    tono = operador.tela;
                    if (Mathf.PerlinNoise(a * 13f + 1.7f, b * 22f) + mordido > 0.6f)
                        tono = operador.manchaClara;
                    if (Mathf.PerlinNoise(a * 15f + 11f, b * 26f + 4f) + mordido > 0.63f)
                        tono = operador.manchaOscura;
                }
                else if (y % 128 < 52)
                {
                    tono = new Color(0.8f, 0.8f, 0.8f) * (x % 96 < 8 || y % 128 < 6 ? 0.6f : 1f);
                }
                var final = tono * (trama * Mathf.Min(sucio, 1.05f));
                final.a = 1f;
                pixeles[y * lado + x] = final;
            }
            textura.SetPixels(pixeles);
            textura.Apply();
            return textura;
        }

        // --- Foto ---------------------------------------------------------------

        static void Iluminar(Color borde)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.12f);
            // El sol entra por detrás a la derecha y marca el borde; de frente llega luz más suave.
            var luces = new[]
            {
                Luz(new Vector3(32f, 28f, 0f), new Color(1f, 0.88f, 0.7f), 1.5f, true),
                Luz(new Vector3(24f, 215f, 0f), new Color(1f, 0.7f, 0.4f), 3.2f, false),
                Luz(new Vector3(10f, 130f, 0f), new Color(0.6f, 0.75f, 1f), 1.4f, false)
            };
            // El arma usa las luces de la escena; el operador las recibe aquí.
            Shader.SetGlobalVectorArray("_FotoLuces", luces.Select(l => (Vector4)(-l.transform.forward)).ToArray());
            Shader.SetGlobalVectorArray("_FotoColores", luces.Select(l => (Vector4)(l.color.linear * l.intensity)).ToArray());
            Shader.SetGlobalVector("_FotoBorde", borde.linear * 0.9f);
            Shader.SetGlobalFloat("_FotoSoloLuz", 0f);
        }

        static Light Luz(Vector3 angulo, Color color, float fuerza, bool sombras)
        {
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.transform.rotation = Quaternion.Euler(angulo);
            luz.color = color;
            luz.intensity = fuerza;
            luz.shadows = sombras ? LightShadows.Soft : LightShadows.None;
            if (sombras)
                RenderSettings.sun = luz;
            return luz;
        }

        static Camera CrearCamara()
        {
            var camara = new GameObject("Camara").AddComponent<Camera>();
            camara.orthographic = true;
            camara.orthographicSize = AltoVisible / 2f;
            camara.aspect = (float)Ancho / Alto;
            camara.transform.position = new Vector3(0f, SueloVisible + AltoVisible / 2f, -4f);
            camara.nearClipPlane = 0.1f;
            camara.farClipPlane = 10f;
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = Color.black;
            camara.allowHDR = false;
            return camara;
        }

        static Color[] Disparar(Camera camara)
        {
            var destino = RenderTexture.GetTemporary(Ancho * Muestras, Alto * Muestras, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            camara.targetTexture = destino;
            // La primera vez que se usa un material puede salir con los datos de otro: vale la segunda.
            camara.Render();
            camara.Render();
            RenderTexture.active = destino;
            var foto = new Texture2D(destino.width, destino.height, TextureFormat.RGB24, false);
            foto.ReadPixels(new Rect(0, 0, destino.width, destino.height), 0, 0);
            var pixeles = foto.GetPixels();
            Object.DestroyImmediate(foto);
            camara.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(destino);
            return pixeles;
        }

        // Blanco donde se ven las piezas y negro donde no, aunque las tapen los estorbos.
        static Color[] Silueta(Camera camara, Renderer[] piezas, Renderer[] estorbos)
        {
            var liso = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            liso.SetFloat("_Cull", (float)CullMode.Off);
            var negro = new Material(liso);
            liso.SetColor("_BaseColor", Color.white);
            negro.SetColor("_BaseColor", Color.black);
            var antes = piezas.Concat(estorbos).Select(p => (p, p.sharedMaterials)).ToArray();
            foreach (var pieza in piezas)
                pieza.sharedMaterials = pieza.sharedMaterials.Select(_ => liso).ToArray();
            foreach (var estorbo in estorbos)
                estorbo.sharedMaterials = estorbo.sharedMaterials.Select(_ => negro).ToArray();
            var foto = Disparar(camara);
            foreach (var (pieza, materiales) in antes)
                pieza.sharedMaterials = materiales;
            return foto;
        }

        // Halo alrededor de los ojos y de todo lo que brilla.
        static Color[] Resplandor(Camera camara)
        {
            Shader.SetGlobalFloat("_FotoSoloLuz", 1f);
            var foto = Disparar(camara);
            Shader.SetGlobalFloat("_FotoSoloLuz", 0f);

            var luz = Reducir(foto);
            var halo = new Color[luz.Length];
            foreach (var (radio, fuerza) in new[] { (5, 0.75f), (18, 0.95f), (46, 0.8f) })
            {
                var capa = luz;
                for (var i = 0; i < 3; i++)
                    capa = Difuminar(Difuminar(capa, radio, 1, Ancho), radio, Ancho, Alto);
                for (var n = 0; n < halo.Length; n++)
                    halo[n] += capa[n] * fuerza;
            }
            return halo;
        }

        static Color[] Reducir(Color[] foto)
        {
            var salida = new Color[Ancho * Alto];
            for (var n = 0; n < foto.Length; n++)
                salida[n / (Ancho * Muestras) / Muestras * Ancho + n % (Ancho * Muestras) / Muestras] += foto[n] / (Muestras * Muestras);
            return salida;
        }

        static Color[] Difuminar(Color[] foto, int radio, int salto, int largo)
        {
            var salida = new Color[foto.Length];
            var filas = foto.Length / largo;
            System.Threading.Tasks.Parallel.For(0, filas, f =>
            {
                var inicio = salto == 1 ? f * largo : f;
                var suma = Color.clear;
                for (var i = -radio; i < largo; i++)
                {
                    if (i + radio < largo)
                        suma += foto[inicio + (i + radio) * salto];
                    if (i - radio - 1 >= 0)
                        suma -= foto[inicio + (i - radio - 1) * salto];
                    if (i >= 0)
                        salida[inicio + i * salto] = suma / (radio * 2 + 1);
                }
            });
            return salida;
        }

        static void Guardar(string ruta, Color[] foto, Color[] silueta, Color[] halo, Color[] sombra = null)
        {
            var imagen = new Texture2D(Ancho, Alto, TextureFormat.RGBA32, false);
            var salida = new Color[Ancho * Alto];
            for (var y = 0; y < Alto; y++)
            for (var x = 0; x < Ancho; x++)
            {
                var (suma, peso) = (Color.clear, 0f);
                for (var j = 0; j < Muestras; j++)
                for (var i = 0; i < Muestras; i++)
                {
                    var n = (y * Muestras + j) * Ancho * Muestras + x * Muestras + i;
                    suma += foto[n] * silueta[n].r;
                    peso += silueta[n].r;
                }
                if (peso > 0f)
                {
                    suma /= peso;
                    suma.a = peso / (Muestras * Muestras);
                }
                if (halo != null)
                {
                    // Dentro de la figura el halo se suma a su color; fuera, hace falta que se vea por sí mismo.
                    var brillo = halo[y * Ancho + x];
                    var fuera = Mathf.Clamp01(brillo.maxColorComponent) * (1f - suma.a);
                    var alfa = suma.a + fuera;
                    if (alfa > 0f)
                    {
                        var propio = suma * suma.a + brillo * (suma.a * 0.4f);
                        var puro = brillo / Mathf.Max(brillo.maxColorComponent, 1e-4f) * fuera;
                        suma = (propio + puro) / alfa;
                        suma.a = alfa;
                    }
                }
                if (sombra != null)
                {
                    // Negro transparente alrededor de lo fotografiado.
                    var alfa = suma.a + sombra[y * Ancho + x].a * (1f - suma.a);
                    if (alfa > 0f)
                        suma *= suma.a / alfa;
                    suma.a = alfa;
                }
                salida[y * Ancho + x] = suma;
            }
            imagen.SetPixels(salida);
            File.WriteAllBytes(ruta + ".png", imagen.EncodeToPNG());
            Object.DestroyImmediate(imagen);
        }

        // Unity solo comprime las imágenes con versiones reducidas (mipmaps) si sus lados son potencias de 2. Sin comprimir
        // ocupan nueve veces más memoria, demasiado para un teléfono sencillo. Los fondos se ven casi a su tamaño y no
        // necesitan versiones reducidas; los soldados sí, y se estiran a 1024x2048 (FiguraSoldado les devuelve su forma).
        static void AjustarImagen(string ruta)
        {
            var esFondo = ruta.Contains("/Fondos/");
            // Los personajes se ven en pantalla mucho más pequeños que su foto: no pierden nada con la mitad de datos.
            var esPersonaje = ruta.Contains("/Soldado/");
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.textureType = TextureImporterType.Default;
            importador.alphaIsTransparency = true;
            importador.npotScale = esFondo ? TextureImporterNPOTScale.None : TextureImporterNPOTScale.ToLarger;
            importador.mipmapEnabled = !esFondo;
            importador.wrapMode = TextureWrapMode.Clamp;
            importador.maxTextureSize = 2048;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 2048,
                format = esPersonaje ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6
            });
            importador.SaveAndReimport();
        }
    }
}
