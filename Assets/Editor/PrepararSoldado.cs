using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>El soldado del que salen la postura de pie y las animaciones, y las medidas de un cuerpo para modelarle piezas encima.</summary>
    public static class PrepararSoldado
    {
        const string Modelo = "Assets/Modelos/Soldado/soldado.fbx";
        const string Pose = "CharacterArmature|Idle";
        // De aquí se copian los dedos cerrados de la mano derecha.
        const string PoseDeAgarre = "CharacterArmature|Idle_Gun";
        const float SegundoDeLaPose = 0.5f;

        [MenuItem("LightWars/Preparar fondos e iconos")]
        public static void AjustarImagenes()
        {
            AssetDatabase.Refresh();
            foreach (var carpeta in new[] { "Assets/Resources/Fondos/", "Assets/Resources/Iconos/" })
            foreach (var ruta in Directory.GetFiles(carpeta).Where(r => !r.EndsWith(".meta") && !r.EndsWith(".txt")))
                AjustarImagen(ruta);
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

        /// <param name="puntos">Los triángulos de otro cuerpo, de tres en tres. Null para medir el del soldado.</param>
        internal static Cuerpo Medir(Transform soldado, Dictionary<string, Transform> huesos, Operador operador, List<(Vector3 lugar, string hueso, string malla)> puntos = null)
        {
            Vector3 Lugar(string hueso) => soldado.InverseTransformPoint(huesos[hueso].position);
            var otro = puntos != null;
            puntos ??= new List<(Vector3 lugar, string hueso, string malla)>();
            foreach (var origen in otro ? Array.Empty<SkinnedMeshRenderer>() : soldado.GetComponentsInChildren<SkinnedMeshRenderer>())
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
                relieve = new Relieve(puntos.Where(q => !q.malla.EndsWith("Head") && !Regex.IsMatch(q.hueso, "LowerArm|Wrist|Dedo|Index|Middle|Ring|Pinky|Thumb"))
                    .Select(q => q.lugar).ToArray())
            };
        }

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
            // Con los gráficos en Baja se recortan las texturas de los mapas, pero los botones no.
            importador.ignoreMipmapLimit = true;
            importador.wrapMode = TextureWrapMode.Clamp;
            importador.maxTextureSize = 2048;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                // Las fotos de los mapas solo salen en tarjetas. Las de pantalla completa van detrás de todo y oscurecidas.
                maxTextureSize = ruta.Contains("/mapa_") ? 1024 : 2048,
                format = ruta.EndsWith("/sala.jpg") ? TextureImporterFormat.ASTC_10x10 : esPersonaje || esFondo ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6,
                compressionQuality = 100
            });
            importador.SaveAndReimport();
        }
    }
}
