using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>Fotos de las armas con una cuadrícula de un centímetro, para medir por dónde se agarran.</summary>
    public static class RetratosArmas
    {
        [MenuItem("LightWars/Preparar armas y medirlas")]
        public static void PrepararYMedir()
        {
            PrepararArmas.Preparar();
            Medir();
        }

        public static void Medir()
        {
            var carpeta = Environment.GetEnvironmentVariable("SS");
            foreach (var ruta in Directory.GetFiles("Assets/Resources/Armas", "*.prefab"))
            {
                var clave = Path.GetFileNameWithoutExtension(ruta);
                var arma = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ruta.Replace('\\', '/')));
                var caja = arma.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Foto(caja, Vector3.left, Vector3.up, $"{carpeta}/{clave}_lado.png");
                Foto(caja, Vector3.down, Vector3.forward, $"{carpeta}/{clave}_abajo.png");
                Object.DestroyImmediate(arma);
            }
            Debug.Log("ARMA medidas listas");
        }

        static void Foto(Bounds caja, Vector3 desde, Vector3 arriba, string archivo)
        {
            var luz = new GameObject("Luz").AddComponent<Light>();
            (luz.type, luz.intensity, luz.transform.rotation) = (LightType.Directional, 1.6f, Quaternion.LookRotation(-desde - Vector3.up * 0.4f + Vector3.forward * 0.3f));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white * 0.75f;
            var camara = new GameObject("Camara").AddComponent<Camera>();
            camara.orthographic = true;
            camara.transform.SetPositionAndRotation(caja.center + desde * 2f, Quaternion.LookRotation(-desde, arriba));
            camara.nearClipPlane = 0.01f;
            camara.backgroundColor = new Color(0.75f, 0.78f, 0.8f);
            camara.clearFlags = CameraClearFlags.SolidColor;
            // Mil quinientos píxeles para todo el largo, y lo que haga falta de alto.
            var derecha = camara.transform.right;
            var ancho = Mathf.Abs(Vector3.Dot(caja.size, new Vector3(Mathf.Abs(derecha.x), Mathf.Abs(derecha.y), Mathf.Abs(derecha.z)))) + 0.04f;
            var alto = Vector3.Dot(caja.size, new Vector3(Mathf.Abs(arriba.x), Mathf.Abs(arriba.y), Mathf.Abs(arriba.z))) + 0.04f;
            // La vista desde abajo se tumba, para que también quede a lo largo.
            if (alto > ancho)
            {
                camara.transform.rotation = Quaternion.LookRotation(-desde, Vector3.Cross(arriba, desde));
                (ancho, alto) = (alto, ancho);
            }
            const int W = 1500;
            var h = Mathf.CeilToInt(W * alto / ancho);
            camara.orthographicSize = alto / 2f;
            camara.aspect = (float)W / h;
            var tela = new RenderTexture(W, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            camara.targetTexture = tela;
            camara.Render();
            RenderTexture.active = tela;
            var foto = new Texture2D(W, h, TextureFormat.RGB24, false);
            foto.ReadPixels(new Rect(0, 0, W, h), 0, 0);
            RenderTexture.active = null;
            var pixeles = foto.GetPixels32();
            var (u, v) = (camara.transform.right, camara.transform.up);
            var esquina = camara.transform.position - u * ancho / 2f - v * alto / 2f;
            // Una raya cada centímetro, más fuerte cada cinco, y roja la que pasa por el cero.
            void Rayas(Vector3 eje, int largo, Func<int, int, int> indice, int otro)
            {
                for (var i = 1; i < largo; i++)
                {
                    float En(int p) => Vector3.Dot(esquina, eje) + p * ancho / W;
                    var (antes, ahora) = (Mathf.FloorToInt(En(i - 1) * 100f), Mathf.FloorToInt(En(i) * 100f));
                    if (antes == ahora)
                        continue;
                    var cm = Mathf.Max(antes, ahora);
                    var fuerza = cm == 0 ? 0.9f : cm % 5 == 0 ? 0.5f : 0.13f;
                    for (var j = 0; j < otro; j++)
                        pixeles[indice(i, j)] = Color32.Lerp(pixeles[indice(i, j)], cm == 0 ? new Color32(255, 0, 0, 255) : new Color32(0, 60, 200, 255), fuerza);
                }
            }
            Rayas(u, W, (i, j) => j * W + i, h);
            Rayas(v, h, (i, j) => i * W + j, W);
            foto.SetPixels32(pixeles);
            File.WriteAllBytes(archivo, foto.EncodeToPNG());
            Debug.Log($"ARMA foto {Path.GetFileName(archivo)}: a la derecha {u:F0}, arriba {v:F0}, esquina {esquina:F3}, ancho {ancho:F3}");
            Object.DestroyImmediate(camara.gameObject);
            Object.DestroyImmediate(luz.gameObject);
            Object.DestroyImmediate(tela);
        }
    }
}
