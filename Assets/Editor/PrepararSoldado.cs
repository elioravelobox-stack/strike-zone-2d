using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Fotografía el soldado de Assets/Modelos/Soldado con cada arma y guarda las imágenes que usan el lobby y la sala
    /// (Assets/Resources/Soldado); también ajusta los fondos y los iconos. Son dos por arma: el soldado entero y su
    /// camiseta en blanco, que el juego pinta encima del color de cada jugador. Solo hay que repetirlo desde el menú
    /// si cambia algo de aquí.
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

        // Lo que entra en la foto, en metros.
        const float AltoVisible = 2.02f;
        const float SueloVisible = -0.09f;

        // Dónde y hacia dónde sujeta el arma, visto de frente.
        static readonly Vector3 Empunadura = new(-0.15f, 1.17f, -0.27f);
        static readonly Vector3 Canon = new(0.86f, -0.36f, -0.16f);

        [MenuItem("LightWars/Preparar soldado")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Iluminar();
            var camara = CrearCamara();
            foreach (var (clave, manoDelantera) in new[]
                     { ("rifle", 0.3f), ("uzi", 0.13f), ("escopeta", 0.3f), ("ak47", 0.27f), ("m4", 0.26f) })
                Fotografiar(camara, clave, manoDelantera);
            AjustarImagenes();
        }

        public static void AjustarImagenes()
        {
            AssetDatabase.Refresh();
            foreach (var carpeta in new[] { Destino, "Assets/Resources/Fondos/", "Assets/Resources/Iconos/" })
            foreach (var ruta in Directory.GetFiles(carpeta).Where(r => !r.EndsWith(".meta") && !r.EndsWith(".txt")))
                AjustarImagen(ruta);
        }

        static void Fotografiar(Camera camara, string clave, float manoDelantera)
        {
            var soldado = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Modelo));
            var clips = AssetDatabase.LoadAllAssetsAtPath(Modelo).OfType<AnimationClip>().ToArray();
            var huesos = soldado.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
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
            soldado.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 180f, 0f));

            var arma = Object.Instantiate(Resources.Load<GameObject>("Armas/" + clave));
            // El costado del arma mira a la cámara.
            arma.transform.SetPositionAndRotation(Empunadura, Quaternion.LookRotation(Canon, new Vector3(0.36f, 0.86f, -0.25f)));
            Agarrar(huesos, "R", Empunadura - arma.transform.up * 0.05f, new Vector3(-0.7f, -0.5f, 0.25f), Canon);
            Agarrar(huesos, "L", Empunadura + Canon.normalized * manoDelantera - arma.transform.up * 0.02f,
                new Vector3(0.8f, -0.5f, 0.2f), new Vector3(-0.5f, 0.35f, -0.6f));

            Vestir(soldado, out var camiseta, out var resto);
            var otros = resto.Concat(arma.GetComponentsInChildren<Renderer>()).ToArray();

            var entero = Disparar(camara);
            var silueta = Silueta(camara, camiseta.Concat(otros).ToArray(), Array.Empty<Renderer>());
            Guardar(clave, entero, silueta);

            // La camiseta sola: lo demás la tapa donde corresponde, pero no se guarda.
            var parte = Silueta(camara, camiseta, otros);
            foreach (var pieza in camiseta)
                pieza.sharedMaterials = pieza.sharedMaterials.Select(EnBlanco).ToArray();
            Guardar(clave + "_camiseta", Disparar(camara), parte);

            Object.DestroyImmediate(soldado);
            Object.DestroyImmediate(arma);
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

        static void Vestir(GameObject soldado, out Renderer[] camiseta, out Renderer[] resto)
        {
            var piezas = soldado.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(Separar).ToList();
            var tela = Material(new Color(0.36f, 0.37f, 0.33f), 0.12f, Tela(true));
            var chaleco = Material(new Color(0.2f, 0.2f, 0.19f), 0.2f, Tela(false));
            var correaje = Material(new Color(0.13f, 0.13f, 0.12f), 0.25f, Tela(false));
            var visera = Material(new Color(0.03f, 0.035f, 0.04f), 0.93f, null);
            var piel = Material(new Color(0.72f, 0.55f, 0.42f), 0.3f, null);
            foreach (var (pieza, parte) in piezas)
                pieza.sharedMaterial = parte switch
                {
                    "manga" or "pantalon" => tela,
                    "chaleco" => chaleco,
                    "visera" => visera,
                    "piel" => piel,
                    _ => correaje
                };

            camiseta = piezas.Where(p => p.parte is "manga" or "chaleco").Select(p => (Renderer)p.pieza).ToArray();
            resto = piezas.Where(p => p.parte is not ("manga" or "chaleco")).Select(p => (Renderer)p.pieza).ToArray();
        }

        // Cada material del modelo pasa a ser una pieza fija. Los guantes y el chaleco comparten uno: los separa el hueso.
        static IEnumerable<(MeshRenderer pieza, string parte)> Separar(SkinnedMeshRenderer origen)
        {
            var fija = new Mesh { indexFormat = IndexFormat.UInt32 };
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
                    malla.uv = indices.Select(v => (Vector2)origen.transform.TransformPoint(reposo[v]) * 1.6f).ToArray();
                    malla.triangles = Enumerable.Range(0, indices.Length).ToArray();
                    malla.normals = Suavizar(malla.vertices);
                    malla.RecalculateTangents();
                    var pieza = new GameObject(grupo.Key, typeof(MeshFilter), typeof(MeshRenderer));
                    pieza.transform.SetParent(origen.transform.root, true);
                    pieza.GetComponent<MeshFilter>().sharedMesh = malla;
                    yield return (pieza.GetComponent<MeshRenderer>(), grupo.Key);
                }
            }
            origen.enabled = false;
        }

        static string Parte(string material, bool enCuerpo, string hueso)
        {
            if (material == "Skin")
                return "piel";
            if (material == "Visor")
                return "visera";
            if (!enCuerpo)
                return material == "Swat" ? "pantalon" : "correaje";
            if (material == "Swat")
                return "manga";
            var enTronco = hueso is "Chest" or "Torso" or "Abdomen" or "Hips" or "Neck" || hueso.StartsWith("Shoulder")
                || hueso.StartsWith("UpperArm");
            return enTronco ? "chaleco" : "correaje";
        }

        // Normales medias entre las caras que se tocan y casi miran igual: quita el aspecto de papel doblado.
        static Vector3[] Suavizar(Vector3[] puntos)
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
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", brillo);
            material.SetTexture("_BaseMap", textura);
            material.SetFloat("_Cull", (float)CullMode.Off);
            return material;
        }

        static Material EnBlanco(Material original)
        {
            var blanco = new Material(original);
            // El chaleco un poco más oscuro que las mangas, para que se siga distinguiendo.
            blanco.SetColor("_BaseColor", original.GetColor("_BaseColor").maxColorComponent > 0.3f ? Color.white : new Color(0.72f, 0.72f, 0.72f));
            return blanco;
        }

        // Tela con manchas, trama y suciedad. Sin manchas para el chaleco, que lleva cintas cosidas.
        static Texture2D Tela(bool camuflaje)
        {
            const int lado = 512;
            var textura = new Texture2D(lado, lado, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var pixeles = new Color[lado * lado];
            for (var y = 0; y < lado; y++)
            for (var x = 0; x < lado; x++)
            {
                var (u, v) = (x / (float)lado, y / (float)lado);
                var trama = 0.94f + 0.06f * Mathf.PerlinNoise(u * 180f, v * 60f) + 0.05f * Mathf.PerlinNoise(u * 40f + 9f, v * 200f);
                var sucio = 0.72f + 0.5f * Mathf.PerlinNoise(u * 9f + 3f, v * 9f + 7f) * Mathf.PerlinNoise(u * 23f, v * 23f + 5f) * 2f;
                var tono = Color.white;
                if (camuflaje)
                {
                    var mancha = Mathf.PerlinNoise(u * 13f + 1.7f, v * 17f) + 0.35f * Mathf.PerlinNoise(u * 41f, v * 41f + 2f);
                    tono = mancha > 0.82f ? new Color(0.5f, 0.5f, 0.46f) : mancha > 0.6f ? new Color(0.86f, 0.83f, 0.72f) : Color.white;
                }
                else if (y % 64 < 26)
                {
                    tono = new Color(0.8f, 0.8f, 0.8f) * (x % 48 < 4 || y % 64 < 3 ? 0.6f : 1f);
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

        static void Iluminar()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.4f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.15f, 0.12f);
            // El sol entra por detrás a la derecha y marca el borde; de frente llega luz más suave.
            Luz(new Vector3(32f, 28f, 0f), new Color(1f, 0.88f, 0.7f), 1.5f, true);
            Luz(new Vector3(24f, 215f, 0f), new Color(1f, 0.7f, 0.4f), 3.2f, false);
            Luz(new Vector3(10f, 130f, 0f), new Color(0.6f, 0.75f, 1f), 1.4f, false);
        }

        static void Luz(Vector3 angulo, Color color, float fuerza, bool sombras)
        {
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.transform.rotation = Quaternion.Euler(angulo);
            luz.color = color;
            luz.intensity = fuerza;
            luz.shadows = sombras ? LightShadows.Soft : LightShadows.None;
            if (sombras)
                RenderSettings.sun = luz;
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

        static void Guardar(string nombre, Color[] foto, Color[] silueta)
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
                    salida[y * Ancho + x] = suma;
                }
            }
            imagen.SetPixels(salida);
            File.WriteAllBytes(Destino + nombre + ".png", imagen.EncodeToPNG());
            Object.DestroyImmediate(imagen);
        }

        // Unity solo comprime las imágenes con versiones reducidas (mipmaps) si sus lados son potencias de 2. Sin comprimir
        // ocupan nueve veces más memoria, demasiado para un teléfono sencillo. Los fondos se ven casi a su tamaño y no
        // necesitan versiones reducidas; los soldados sí, y se estiran a 1024x2048 (FiguraSoldado les devuelve su forma).
        static void AjustarImagen(string ruta)
        {
            var esFondo = ruta.Contains("/Fondos/");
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
                format = TextureImporterFormat.ASTC_6x6
            });
            importador.SaveAndReimport();
        }
    }
}
