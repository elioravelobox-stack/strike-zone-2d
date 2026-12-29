using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Los míticos llevan el mismo cuerpo realista que los soldados, con sus cascos, máscaras y armaduras de <see cref="Operadores"/>
    /// encima. El cuerpo, uno de hombre y otro de mujer, es el mismo para todos: cada uno pone los colores de su tela en el material.
    /// </summary>
    public static partial class PrepararMilitares
    {
        const string TallerMiticos = "Assets/Modelos/Soldado/";
        const int LadoDelCuerpo = 1024;

        static readonly Militar[] Cuerpos =
        {
            new() { clave = "cuerpo_el", modelo = "Military_Male_01", prefijo = "sm002" },
            new() { clave = "cuerpo_ella", modelo = "Military_Female_01", prefijo = "sf003" }
        };

        static readonly string[] Ellas = { "kitsune", "valquiria", "gorgona" };

        // Lo que se enciende en el dibujo de la ropa de cada uno.
        static readonly Dictionary<string, Color> Venas = new()
        {
            ["jaguar"] = new(0.55f, 0.9f, 0.1f), ["kitsune"] = new(0.35f, 0.4f, 1f), ["minotauro"] = new(1f, 0.32f, 0.05f), ["anubis"] = new(1f, 0.68f, 0.18f),
            ["valquiria"] = new(0.35f, 0.8f, 1f), ["oni"] = new(1f, 0.08f, 0.05f), ["kraken"] = new(0.05f, 0.85f, 0.8f), ["parca"] = new(0.15f, 0.9f, 0.5f),
            ["gorgona"] = new(0.4f, 1f, 0.12f), ["golem"] = new(1f, 0.42f, 0.06f), ["fenix"] = new(1f, 0.45f, 0.05f)
        };

        [MenuItem("LightWars/Preparar míticos")]
        public static void PrepararMiticos()
        {
            var control = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Destino + "muneco.controller");
            var elegidos = Environment.GetEnvironmentVariable("OPS")?.Split(',');
            foreach (var cuerpo in Cuerpos)
            {
                if (Environment.GetEnvironmentVariable("CUERPOS") != "no" || AssetDatabase.LoadAssetAtPath<Mesh>(Taller + cuerpo.clave + ".asset") == null)
                    ArmarCuerpo(cuerpo);
            }
            foreach (var operador in Operadores.Todos.Where(o => elegidos == null || elegidos.Contains(o.clave)))
                ArmarMitico(operador, control);
            AssetDatabase.SaveAssets();
        }

        public static void MiticosYRetratos()
        {
            PrepararMiticos();
            Retratos();
        }

        static Cuerpo CuerpoSinCabeza(Militar militar, out int[] triangulos, out Bounds cabeza, out HashSet<int> cuello)
        {
            var cuerpo = Unir(militar.modelo, militar.clave);
            var fotos = QueFotos(militar, cuerpo);
            var malla = cuerpo.malla;
            var (puntos, pesos) = (malla.vertices, malla.boneWeights);
            var nombres = cuerpo.huesos.Select(b => b.name).ToArray();
            var ropa = cuerpo.trozos[Array.IndexOf(fotos, "body")];
            var cara = cuerpo.trozos[Array.IndexOf(fotos, "head")];
            // De la cabeza solo se queda el cuello, por si la máscara lo deja ver.
            bool EsCuello(int v) => nombres[pesos[v].boneIndex0] != "Head" || pesos[v].weight0 < 0.6f;
            var delCuello = Enumerable.Range(0, cara.Length / 3).Where(t => EsCuello(cara[t * 3]) && EsCuello(cara[t * 3 + 1]) && EsCuello(cara[t * 3 + 2]))
                .SelectMany(t => new[] { cara[t * 3], cara[t * 3 + 1], cara[t * 3 + 2] }).ToArray();
            cuello = delCuello.ToHashSet();
            triangulos = ropa.Concat(delCuello).ToArray();
            var craneo = cara.Where(v => !EsCuello(v)).Select(v => puntos[v]).ToArray();
            cabeza = new Bounds(craneo[0], Vector3.zero);
            foreach (var p in craneo)
                cabeza.Encapsulate(p);
            return cuerpo;
        }

        static void ArmarCuerpo(Militar militar)
        {
            var cuerpo = CuerpoSinCabeza(militar, out var triangulos, out _, out var cuello);
            var malla = cuerpo.malla;
            var dibujo = malla.uv.Select(uv => new Vector2(Mathf.Repeat(uv.x, 1.0001f), Mathf.Repeat(uv.y, 1.0001f))).ToArray();
            // El cuello va del negro de los guantes.
            foreach (var v in cuello)
                dibujo[v] = new Vector2(0.06f + dibujo[v].x * 0.02f, 0.07f + dibujo[v].y * 0.02f);
            malla.uv = dibujo;
            malla.uv2 = null;
            malla.colors = null;
            malla.subMeshCount = 1;
            malla.SetTriangles(triangulos, 0);
            var cerca = Guardar(SoloLoUsado(malla, triangulos.ToList()), militar.clave, "");
            var lejos = Guardar(SoloLoUsado(cerca, Aligerador.Reducir(cerca.vertices, cerca.triangles, 3000)), militar.clave, "_lejos");
            PintarNeutro(militar);
            Object.DestroyImmediate(cuerpo.raiz);
            Debug.Log($"MIL {militar.clave}: {triangulos.Length / 3} triángulos de cerca y {lejos.GetIndexCount(0) / 3} de lejos, cuello de {cuello.Count} puntos");
        }

        // Rojo: qué mancha del camuflaje es, de oscura a clara. Verde: los pliegues. Azul: tela, chaleco, guantes o botas. La cuarta cifra,
        // lo que se tiñe del color del jugador.
        static void PintarNeutro(Militar militar)
        {
            var carpeta = $"{Fotos}{militar.modelo}/{militar.prefijo}_";
            var (color, normal, brillo) = (Leer(Ruta(carpeta, "body", "color")), Leer(Ruta(carpeta, "body", "normal")), Leer(Ruta(carpeta, "body", "specular")));
            foreach (var foto in new[] { color, normal, brillo })
                Limpiar(foto, "body", false);
            var (an, al) = (color.ancho, color.alto);
            var gris = color.pixeles.Select(c => (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f).ToArray();
            var peso = gris.Select(g => g > 0.04f ? 1f : 0f).ToArray();
            var pliegue = Borroso(gris.Select((g, i) => g * peso[i]).ToArray(), an, al, 26);
            var cuanto = Borroso(peso, an, al, 26);
            var neutro = new Color[an * al];
            Parallel.For(0, al, y =>
            {
                for (var x = 0; x < an; x++)
                {
                    var i = y * an + x;
                    Color c = color.pixeles[i];
                    var (u, v) = ((x + 0.5f) / an, 1f - (y + 0.5f) / al);
                    var claro = gris[i];
                    var calido = c.r - c.b;
                    var sombra = pliegue[i] / Mathf.Max(cuanto[i], 0.05f);
                    var mancha = claro / Mathf.Max(sombra, 0.05f);
                    var enBrazo = u < 0.272f || u > 0.728f;
                    var guante = enBrazo && v > 0.862f && calido < 0.05f;
                    var bota = calido > 0.045f && !(u > 0.27f && u < 0.73f && v < 0.71f);
                    var chaleco = u > 0.27f && u < 0.73f && v > 0.105f && v < 0.715f;
                    const float liso = 1f / 1.7f;
                    if (claro < 0.13f)
                        neutro[i] = new Color(claro * 1.6f, liso, guante ? 2f / 3f : 1f / 3f, 0f);
                    else if (guante)
                        neutro[i] = new Color(Mathf.InverseLerp(0.12f, 0.62f, claro), liso, 2f / 3f, 0f);
                    else if (bota)
                        neutro[i] = new Color(Mathf.InverseLerp(0.15f, 0.8f, claro), liso, 1f, 0f);
                    else if (chaleco)
                        neutro[i] = new Color(Mathf.InverseLerp(0.12f, 0.75f, claro), liso, 1f / 3f, 0f);
                    else
                        neutro[i] = new Color(Mathf.InverseLerp(0.68f, 1.34f, mancha), Mathf.Clamp(Mathf.Pow(sombra / 0.46f, 1.5f), 0.25f, 1.7f) * liso, 0f,
                            enBrazo && v > 0.455f && v < 0.87f ? 1f : 0f);
                }
            });
            const int lado = LadoDelCuerpo;
            var sitio = new RectInt(0, 0, lado, lado);
            var (colores, relieve) = (new Color[lado * lado], new Color[lado * lado]);
            Parallel.For(0, lado, y =>
            {
                for (var x = 0; x < lado; x++)
                {
                    colores[y * lado + x] = Media(sitio, color, x, y, i => neutro[i]);
                    var r = Media(sitio, normal, x, y, i => new Color(normal.pixeles[i].r / 255f, normal.pixeles[i].g / 255f, 0f));
                    var b = Media(sitio, brillo, x, y, i => new Color(Mathf.Max(brillo.pixeles[i].r, Mathf.Max(brillo.pixeles[i].g, brillo.pixeles[i].b)) / 255f, 0f, 0f));
                    relieve[y * lado + x] = new Color(r.r, r.g, Mathf.Clamp01(0.12f + b.r * 0.85f));
                }
            });
            Imagen(militar.clave + "_partes", colores, lado, lado, false, TextureImporterFormat.ASTC_6x6, lado);
            Imagen(militar.clave + "_relieve", relieve, lado, lado, false);
        }

        static void ArmarMitico(Operador operador, RuntimeAnimatorController control)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            (operador.giro, operador.inclinacion) = (0f, 0f);
            var molde = Cuerpos[Ellas.Contains(operador.clave) ? 1 : 0];
            var cuerpo = CuerpoSinCabeza(molde, out var triangulos, out var craneo, out _);
            cuerpo.raiz.name = operador.clave;
            var h = cuerpo.porNombre;
            // El centro de la cabeza, medido desde su hueso.
            var centro = cuerpo.malla.bindposes[Array.IndexOf(cuerpo.huesos, h["Head"])].MultiplyPoint3x4(craneo.center);
            PonerDePie(cuerpo);

            // El cuerpo tal como queda de pie, punto por punto.
            var (puntos, pesos, poses) = (cuerpo.malla.vertices, cuerpo.malla.boneWeights, cuerpo.malla.bindposes);
            var mueve = cuerpo.huesos.Select((b, i) => b.localToWorldMatrix * poses[i]).ToArray();
            var lugares = puntos.Select((p, v) => mueve[pesos[v].boneIndex0].MultiplyPoint3x4(p) * pesos[v].weight0 + mueve[pesos[v].boneIndex1].MultiplyPoint3x4(p) * pesos[v].weight1
                + mueve[pesos[v].boneIndex2].MultiplyPoint3x4(p) * pesos[v].weight2 + mueve[pesos[v].boneIndex3].MultiplyPoint3x4(p) * pesos[v].weight3).ToArray();
            string Hueso(int v) => cuerpo.huesos[pesos[v].boneIndex0].name;
            var trozos = triangulos.Select(v => (lugares[v], Hueso(v), Hueso(v).StartsWith("Foot") ? "Feet" : "Body")).ToList();
            var medidas = PrepararSoldado.Medir(cuerpo.raiz.transform, h, operador, trozos);
            medidas.cabeza = h["Head"].TransformPoint(centro) + new Vector3(0f, 0.004f, 0f);

            var malla = new PrepararMunecos.Malla();
            foreach (var v in triangulos.Distinct())
            {
                malla.puntos.Add(lugares[v]);
                malla.normales.Add(Vector3.up);
                malla.colores.Add(default);
                malla.tela.Add(default);
                malla.datos.Add(default);
                var w = pesos[v];
                // A las manos no se pega nada: las brazaleras van con el antebrazo.
                var suma = Mathf.Max(w.weight0 + w.weight1, 1e-4f);
                malla.pesos.Add(new BoneWeight { boneIndex0 = w.boneIndex0, weight0 = w.weight0 / suma, boneIndex1 = w.boneIndex1, weight1 = w.weight1 / suma });
            }
            var delCuerpo = malla.puntos.Count;
            var numero = cuerpo.huesos.Select((b, i) => (b.name, i)).ToDictionary(p => p.name, p => p.i);
            var tallas = PrepararMunecos.Piezas(operador, medidas, malla, delCuerpo, numero["Head"], EscalaDeCabeza);
            var colores = PrepararMunecos.Pintar(operador.clave, malla, tallas);

            var piezas = new Mesh();
            piezas.SetVertices(malla.puntos.Skip(delCuerpo).ToList());
            piezas.SetNormals(malla.normales.Skip(delCuerpo).ToList());
            piezas.SetColors(malla.colores.Skip(delCuerpo).ToList());
            piezas.SetUVs(0, malla.tela.Skip(delCuerpo).ToList());
            piezas.SetUVs(1, malla.datos.Skip(delCuerpo).ToList());
            piezas.boneWeights = malla.pesos.Skip(delCuerpo).ToArray();
            piezas.SetTriangles(malla.triangulos.Select(v => v - delCuerpo).ToList(), 0);
            piezas.bindposes = cuerpo.huesos.Select(b => b.worldToLocalMatrix).ToArray();
            piezas.name = operador.clave;
            piezas.RecalculateBounds();
            MeshUtility.Optimize(piezas);
            MeshUtility.SetMeshCompression(piezas, ModelImporterMeshCompression.Medium);
            var ruta = $"{TallerMiticos}{operador.clave}.asset";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(piezas, ruta);

            var piel = Piel(cuerpo, "Piel", AssetDatabase.LoadAssetAtPath<Mesh>($"{Taller}{molde.clave}.asset"), MaterialDelCuerpo(operador, molde), SkinQuality.Bone4);
            var encima = Piel(cuerpo, "Piezas", piezas, PrepararMunecos.Material(operador, colores), SkinQuality.Bone2);
            Terminar(cuerpo, piel, AssetDatabase.LoadAssetAtPath<Mesh>($"{Taller}{molde.clave}_lejos.asset"), control, encima);
            Debug.Log($"MIL {operador.clave}: {malla.triangulos.Count / 3} triángulos de piezas, cabeza en {medidas.cabeza:F3}, {reloj.Elapsed.TotalSeconds:0} s");
        }

        // Las cabezas se esculpieron para el soldado de antes, que era algo cabezón.
        const float EscalaDeCabeza = 0.92f;

        static Material MaterialDelCuerpo(Operador operador, Militar molde)
        {
            var ruta = $"{TallerMiticos}{operador.clave}_cuerpo.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(Shader.Find("LightWars/Mitico")), ruta);
            material.shader = Shader.Find("LightWars/Mitico");
            material.SetTexture("_Partes", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Taller}{molde.clave}_partes.png"));
            material.SetTexture("_Relieve", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Taller}{molde.clave}_relieve.png"));
            material.SetColor("_Tela", operador.tela);
            material.SetColor("_Clara", operador.manchaClara);
            material.SetColor("_Oscura", operador.manchaOscura);
            material.SetColor("_Chaleco", operador.chaleco);
            material.SetColor("_Correaje", operador.correaje);
            material.SetColor("_Guantes", operador.guantes);
            material.SetColor("_Borde", operador.borde);
            material.SetColor("_Vena", Venas[operador.clave]);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
