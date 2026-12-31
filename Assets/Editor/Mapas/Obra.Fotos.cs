using System;
using System.Collections.Generic;
using System.IO;
using LightWars.Mapas;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    // El cielo y las fotos, iguales para todos los mapas.
    public sealed partial class Obra
    {
        /// <summary>Repite algo girado media vuelta, para que los dos lados del mapa sean iguales.</summary>
        public static void DosVeces(Action<Quaternion> hacer)
        {
            hacer(Quaternion.identity);
            hacer(Quaternion.Euler(0f, 180f, 0f));
        }

        /// <summary>Cúpula del cielo, con el centro de la imagen hacia el sol.</summary>
        /// <param name="imagen">Una vuelta entera, desde un poco por debajo del horizonte hasta lo más alto.</param>
        public void Cupula(string imagen)
        {
            cielo = imagen;
            const int vueltas = 32;
            const int alturas = 10;
            var (puntos, uv, triangulos) = (new List<Vector3>(), new List<Vector2>(), new List<int>());
            var norte = Mathf.Atan2(sol.x, sol.z);
            for (var j = 0; j <= alturas; j++)
            for (var i = 0; i <= vueltas; i++)
            {
                var (u, v) = (i / (float)vueltas, j / (float)alturas);
                // Un poco más abajo del horizonte, por si alguien mira desde lo alto de algo.
                var (g, h) = (norte + (u - 0.5f) * Mathf.PI * 2f, Mathf.Lerp(-BajoElHorizonte, Mathf.PI / 2f, v));
                puntos.Add(new Vector3(Mathf.Sin(g) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(g) * Mathf.Cos(h)) * 60f);
                uv.Add(new Vector2(u, Mathf.Clamp(v, 0.002f, 0.998f)));
                if (i < vueltas && j < alturas)
                {
                    var a = j * (vueltas + 1) + i;
                    triangulos.AddRange(new[] { a, a + vueltas + 1, a + vueltas + 2, a, a + vueltas + 2, a + 1 });
                }
            }
            var cupula = new Mesh { name = "cielo", vertices = puntos.ToArray(), uv = uv.ToArray(), triangles = triangulos.ToArray() };
            cupula.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);
            Extra(cupula, "LightWars/MapaCielo", m =>
            {
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + imagen));
                m.SetFloat("_Altura", (Mathf.Asin(sol.y) + BajoElHorizonte) / (Mathf.PI / 2f + BajoElHorizonte));
            });
        }

        const float BajoElHorizonte = 0.16f;
        string cielo;

        // El cielo en pequeño y visto desde arriba, con lo más alto en el centro: es lo que devuelven el hielo, los charcos y el metal.
        Texture2D Reflejar(string clave)
        {
            const int lado = 128;
            var foto = new Texture2D(2, 2, TextureFormat.RGB24, false);
            foto.LoadImage(File.ReadAllBytes(TexturasMapa.Destino + cielo));
            var norte = Mathf.Atan2(sol.x, sol.z);
            var pixeles = new Color[lado * lado];
            for (var i = 0; i < pixeles.Length; i++)
            {
                var suma = Color.clear;
                for (var k = 0; k < 4; k++)
                {
                    var q = new Vector2((i % lado + 0.25f + k % 2 * 0.5f) / lado * 2f - 1f, (i / lado + 0.25f + k / 2 * 0.5f) / lado * 2f - 1f);
                    q = Vector2.ClampMagnitude(q, 0.995f);
                    var y = (1f - q.sqrMagnitude) / (1f + q.sqrMagnitude);
                    var g = Mathf.Repeat((Mathf.Atan2(q.x, q.y) - norte) / (Mathf.PI * 2f) + 0.5f, 1f);
                    suma += foto.GetPixelBilinear(g, (Mathf.Asin(y) + BajoElHorizonte) / (Mathf.PI / 2f + BajoElHorizonte)).linear / 4f;
                }
                pixeles[i] = suma.gamma;
            }
            var imagen = new Texture2D(lado, lado, TextureFormat.RGB24, false);
            imagen.SetPixels(pixeles);
            var ruta = $"{TexturasMapa.Destino}{clave}_reflejo.jpg";
            File.WriteAllBytes(ruta, imagen.EncodeToJPG(95));
            Object.DestroyImmediate(imagen);
            Object.DestroyImmediate(foto);
            AssetDatabase.ImportAsset(ruta);
            TexturasMapa.Ajustar(Path.GetFileName(ruta), lado, false, false);
            // El juego lee sus puntos para hacer el espejo de las armas: sin comprimir, que así vale en cualquier teléfono.
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.isReadable = true;
            var android = importador.GetPlatformTextureSettings("Android");
            android.format = TextureImporterFormat.RGB24;
            importador.SetPlatformTextureSettings(android);
            importador.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        /// <summary>Destellos de las lámparas, que miran siempre a la cámara, y láminas encendidas como las ventanas.</summary>
        public void Luces(IEnumerable<(Vector3 lugar, Color color, float radio)> brillos, IEnumerable<(Vector3 centro, Vector3 ancho, Vector3 alto, Color color)> encendidas)
        {
            var (puntos, colores, uv, tamanos, triangulos) = (new List<Vector3>(), new List<Color32>(), new List<Vector2>(), new List<Vector2>(), new List<int>());
            void Cuadro(Func<Vector2, Vector3> lugar, Color color, float radio)
            {
                var n = puntos.Count;
                foreach (var e in new[] { new Vector2(-1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(1f, -1f) })
                {
                    puntos.Add(lugar(e));
                    colores.Add(new Color(color.r, color.g, color.b, 0.5f));
                    uv.Add(radio > 0f ? e : Vector2.zero);
                    tamanos.Add(new Vector2(radio, 0f));
                }
                triangulos.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            foreach (var (lugar, color, radio) in brillos)
                Cuadro(_ => lugar, color, radio);
            foreach (var (centro, ancho, alto, color) in encendidas)
                Cuadro(e => centro + ancho * (e.x / 2f) + alto * (e.y / 2f), color, 0f);
            var malla = new Mesh { name = "luces" };
            malla.SetVertices(puntos);
            malla.SetColors(colores);
            malla.SetUVs(0, uv);
            malla.SetUVs(1, tamanos);
            malla.SetTriangles(triangulos, 0);
            malla.RecalculateBounds();
            var caja = malla.bounds;
            caja.Expand(4f);
            malla.bounds = caja;
            Extra(malla, "LightWars/MapaLuz");
        }

        /// <summary>Vistas de un mapa ya hecho, en la carpeta de la variable SS, y la foto de su tarjeta y su pantalla de carga.</summary>
        public static void Fotos(string clave, (string nombre, Vector3 desde, Vector3 hacia)[] vistas, Vector3 mirador, Vector3 mira, float campo)
        {
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var mapa = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/Mapas/{clave}.prefab")).GetComponent<Mapa>();
            mapa.enabled = false;
            mapa.runInEditMode = true;
            mapa.enabled = true;
            Mapa.ConRelieve = true;
            var camara = new GameObject("Camara").AddComponent<Camera>();
            camara.fieldOfView = 60f;
            camara.nearClipPlane = 0.05f;
            camara.farClipPlane = mapa.HastaDondeSeVe;
            camara.allowHDR = false;
            camara.clearFlags = CameraClearFlags.SolidColor;
            var carpeta = $"{Environment.GetEnvironmentVariable("SS")}/{clave}/";
            Directory.CreateDirectory(carpeta);
            foreach (var (nombre, desde, hacia) in vistas)
            {
                camara.transform.SetPositionAndRotation(desde, Quaternion.LookRotation(hacia - desde));
                mapa.Encender(desde);
                Fotografiar(camara, carpeta + nombre + ".jpg", 1280, 576);
            }
            // Desde arriba, para ver el plano entero.
            (camara.orthographic, camara.orthographicSize) = (true, mapa.Medio + 2f);
            camara.transform.SetPositionAndRotation(Vector3.up * 60f, Quaternion.Euler(90f, 0f, 0f));
            Fotografiar(camara, carpeta + "plano.jpg", 1000, 1000);
            camara.orthographic = false;
            var tarjeta = $"Assets/Resources/Fondos/mapa_{clave}.jpg";
            camara.fieldOfView = campo;
            camara.transform.SetPositionAndRotation(mirador, Quaternion.LookRotation(mira - mirador));
            mapa.Encender(mirador);
            Fotografiar(camara, tarjeta, 1600, 900);
            File.Copy(tarjeta, carpeta + "tarjeta.jpg", true);
            AssetDatabase.ImportAsset(tarjeta);
            var importador = (TextureImporter)AssetImporter.GetAtPath(tarjeta);
            importador.mipmapEnabled = false;
            importador.npotScale = TextureImporterNPOTScale.None;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_8x8, compressionQuality = 100 });
            importador.SaveAndReimport();
            Debug.Log("MAPA fotos listas");
        }

        public static void Fotografiar(Camera camara, string ruta, int ancho, int alto)
        {
            var destino = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camara.aspect = ancho / (float)alto;
            camara.targetTexture = destino;
            camara.Render();
            camara.Render();
            RenderTexture.active = destino;
            var foto = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
            foto.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            File.WriteAllBytes(ruta, foto.EncodeToJPG(90));
            camara.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(foto);
            Object.DestroyImmediate(destino);
        }
    }
}
