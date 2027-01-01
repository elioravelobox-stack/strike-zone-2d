using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightWars.Combate;
using UnityEditor;
using UnityEngine;
using static LightWars.EditorTools.Escultor;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// La granada (Assets/Resources/Equipo/granada), las fotos de los chalecos y las siluetas de las armas. Todo se esculpe aquí con fórmulas,
    /// sin modelos de otros.
    /// </summary>
    public static class PrepararEquipo
    {
        const string Modelos = "Assets/Modelos/Equipo/";
        const string Destino = "Assets/Resources/Equipo/";
        const string Siluetas = "Assets/Resources/Siluetas/";

        [MenuItem("LightWars/Preparar equipo")]
        public static void Preparar()
        {
            foreach (var carpeta in new[] { Modelos, Destino, Siluetas })
                Directory.CreateDirectory(carpeta);
            AssetDatabase.Refresh();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Modelos + "Objeto.mat");
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Modelos + "Objeto.shader")), Modelos + "Objeto.mat");
            HacerGranada(material);
            foreach (var (clave, piezas) in Chalecos())
                Retratar(clave, piezas, material);
            foreach (var arma in CatalogoArmas.Todas)
                HacerSilueta(arma.Clave);
            AssetDatabase.SaveAssets();
            Debug.Log("EQUIPO listo");
        }

        // --- Granada ------------------------------------------------------------

        static readonly Color Oliva = new(0.24f, 0.28f, 0.15f);
        static readonly Color Acero = new(0.5f, 0.5f, 0.48f);
        static readonly Color Amarillo = new(0.86f, 0.62f, 0.1f);

        static void HacerGranada(Material material)
        {
            // El centro del cuerpo está en el cero: por ahí la sujeta la palma.
            float Cuerpo(Vector3 p)
            {
                var d = Bola(p, new Vector3(0.033f, 0.041f, 0.033f));
                // Gajos, y un surco a la mitad y otro en cada tercio.
                var vuelta = Mathf.Atan2(p.z, p.x) / (2f * Mathf.PI) * 8f;
                var gajo = Mathf.Abs(vuelta - Mathf.Round(vuelta)) * 2f * Mathf.PI / 8f * new Vector2(p.x, p.z).magnitude;
                var alto = Mathf.Min(Mathf.Abs(p.y), Mathf.Abs(Mathf.Abs(p.y) - 0.021f));
                var hueco = Mathf.Min(gajo, alto);
                return d + 0.0032f * Mathf.Exp(-hueco * hueco / (0.0016f * 0.0016f)) * (Mathf.Abs(p.y) < 0.033f ? 1f : 0f);
            }
            var piezas = new List<Pieza>
            {
                new()
                {
                    nombre = "Cuerpo", desde = new(-0.038f, -0.046f, -0.038f), hasta = new(0.038f, 0.046f, 0.038f), paso = 0.0019f, forma = Cuerpo,
                    pintura = p => new Pintura(p.y is > 0.0255f and < 0.0335f ? Amarillo : Color.Lerp(Oliva, Oliva * 1.35f, Ruido(p * 160f) * 0.6f), 0.35f, 0.15f)
                },
                new()
                {
                    nombre = "Espoleta", desde = new(-0.02f, 0.034f, -0.02f), hasta = new(0.02f, 0.075f, 0.02f), paso = 0.0016f,
                    forma = p => Mathf.Min(Mathf.Max(new Vector2(p.x, p.z).magnitude - 0.0125f, Mathf.Abs(p.y - 0.047f) - 0.009f),
                        Mathf.Max(new Vector2(p.x, p.z).magnitude - 0.0095f, Mathf.Abs(p.y - 0.062f) - 0.008f)),
                    pintura = _ => new Pintura(Acero * 0.7f, 0.65f, 0.85f)
                },
                new()
                {
                    // La palanca baja pegada al cuerpo.
                    nombre = "Palanca", desde = new(-0.012f, -0.03f, -0.012f), hasta = new(0.012f, 0.078f, 0.05f), paso = 0.0016f,
                    forma = p => Mathf.Max(Curva(new Vector3(0f, p.y, p.z), Palanca, 0.0016f, 0.0013f, out _), Mathf.Abs(p.x) - 0.0065f),
                    pintura = _ => new Pintura(Acero, 0.7f, 0.9f)
                },
                new()
                {
                    nombre = "Anilla", desde = new(-0.045f, 0.035f, -0.006f), hasta = new(-0.008f, 0.08f, 0.006f), paso = 0.0013f,
                    forma = p => Mathf.Min(Aro(new Vector3(p.x + 0.0285f, p.z, p.y - 0.057f), 0.0125f, 0.0014f), Tubo(p, new(-0.016f, 0.062f, 0f), new(-0.007f, 0.062f, 0f), 0.0016f, 0.0016f)),
                    pintura = _ => new Pintura(Acero * 1.2f, 0.8f, 1f)
                }
            };
            var juntas = new Mesh { name = "granada" };
            juntas.CombineMeshes(piezas.Select(p => new CombineInstance { mesh = Esculpir(p, piezas), transform = Matrix4x4.identity }).ToArray(), true, true);
            juntas.RecalculateBounds();
            MeshUtility.SetMeshCompression(juntas, ModelImporterMeshCompression.Medium);
            MeshUtility.Optimize(juntas);
            AssetDatabase.CreateAsset(juntas, Modelos + "granada.asset");
            var objeto = new GameObject("granada", typeof(MeshFilter), typeof(MeshRenderer));
            objeto.GetComponent<MeshFilter>().sharedMesh = juntas;
            var pintor = objeto.GetComponent<MeshRenderer>();
            pintor.sharedMaterial = material;
            (pintor.shadowCastingMode, pintor.receiveShadows) = (UnityEngine.Rendering.ShadowCastingMode.Off, false);
            PrefabUtility.SaveAsPrefabAsset(objeto, Destino + "granada.prefab");
            Object.DestroyImmediate(objeto);
            Debug.Log($"EQUIPO granada: {juntas.vertexCount} puntos");
            Alumbrar();
            var muestra = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Destino + "granada.prefab"));
            Guardar(Foto(new Vector3(0f, 0.015f, 0f), 0.16f, new Vector3(12f, 215f, 0f), 512, 512), $"{Environment.GetEnvironmentVariable("SS")}/granada.png");
            Object.DestroyImmediate(muestra);
        }

        static readonly Vector3[] Palanca = Suave(12, new(0f, 0.071f, 0f), new(0f, 0.075f, 0.026f), new(0f, 0.045f, 0.036f), new(0f, 0.02f, 0.041f), new(0f, -0.022f, 0.037f));

        // --- Chalecos -----------------------------------------------------------

        // Lo que se separa del pecho la parte de delante: se curva hacia los costados.
        static Vector3 DeFrente(Vector3 p, float fuera = 0f) => new(p.x, p.y, p.z - (0.118f + fuera - 2.2f * p.x * p.x));

        // El torso que hay debajo: más ancho en el pecho que en la cintura.
        static float Torso(Vector3 p)
        {
            var (ancho, fondo) = (Mathf.Lerp(0.158f, 0.186f, Mathf.SmoothStep(0f, 1f, p.y / 0.4f)), Mathf.Lerp(0.108f, 0.12f, Mathf.SmoothStep(0f, 1f, p.y / 0.35f)));
            return Bola(new Vector3(p.x, 0f, p.z), new Vector3(ancho, 1f, fondo));
        }

        static readonly Vector3[] Tirante = Suave(14, new(0f, 0.34f, 0.12f), new(0f, 0.53f, 0.115f), new(0f, 0.53f, -0.115f), new(0f, 0.34f, -0.12f));

        // La tela que rodea el cuerpo, con los huecos del cuello y de los brazos, y los dos tirantes.
        static float Tela(Vector3 p, float grueso, float abajo = 0f)
        {
            var d = Mathf.Abs(Torso(p)) - grueso;
            d = Cruzar(d, Mathf.Abs(p.y - (0.39f + abajo) / 2f) - (0.39f - abajo) / 2f, 0.012f);
            var l = Doblar(p);
            d = Quitar(d, Bola(l - new Vector3(0.215f, 0.33f, 0f), new Vector3(0.088f, 0.155f, 0.16f)), 0.014f);
            d = Quitar(d, Bola(p - new Vector3(0f, 0.43f, 0.03f), new Vector3(0.075f, 0.09f, 0.3f)), 0.014f);
            var tirante = Mathf.Max(Curva(new Vector3(0f, p.y, p.z), Tirante, grueso, grueso, out _), Mathf.Abs(l.x - 0.107f) - 0.033f);
            return Unir(d, tirante, 0.014f);
        }

        static Pieza Base(Color color, float grueso, float abajo = 0f, float brillo = 0.12f, Grano grano = Grano.Tela) => new()
        {
            nombre = "Base", desde = new(-0.25f, abajo - 0.03f, -0.18f), hasta = new(0.25f, 0.56f, 0.2f), paso = 0.0034f, forma = p => Tela(p, grueso, abajo),
            pintura = p => new Pintura(color * (0.9f + 0.25f * Ruido(p * 45f)), brillo, 0f, grano)
        };

        static Pieza Frontal(string nombre, Func<Vector3, float> forma, Func<Vector3, Pintura> pintura, float paso = 0.0028f) => new()
        {
            nombre = nombre, desde = new(-0.24f, -0.2f, 0f), hasta = new(0.24f, 0.46f, 0.24f), paso = paso, forma = forma, pintura = pintura
        };

        // Las cintas cosidas de lado a lado, cada tanto.
        static float Cintas(Vector3 p, float cada, float ancho, float alto, float desde, float hasta)
        {
            var q = DeFrente(p, 0.016f);
            var y = Mathf.Repeat(q.y, cada) - cada / 2f;
            return Mathf.Max(Caja(new Vector3(q.x, y, q.z), new Vector3(ancho, alto, 0.004f), 0.002f), Mathf.Max(desde - q.y, q.y - hasta));
        }

        static float Bolsillo(Vector3 p, float x, float y, Vector3 medio, float fuera) => Mathf.Min(
            Caja(DeFrente(p, fuera) - new Vector3(x, y, 0f), medio, 0.009f),
            // La tapa sobresale un poco y tiene su corchete.
            Mathf.Min(Caja(DeFrente(p, fuera + 0.004f) - new Vector3(x, y + medio.y * 0.72f, 0f), new Vector3(medio.x + 0.003f, medio.y * 0.3f, medio.z + 0.002f), 0.005f),
                Bola(DeFrente(p, fuera + medio.z + 0.005f) - new Vector3(x, y + medio.y * 0.58f, 0f), Vector3.one * 0.0062f)));

        static float Hexagono(Vector2 p, float lado)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            return Mathf.Max(p.x * 0.866f + p.y * 0.5f, p.y) - lado;
        }

        // El borde de una placa con las esquinas cortadas: negativo por dentro.
        static float Placa(Vector2 p, float ancho, float alto, float corte)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            return Mathf.Max(Mathf.Max(p.x - ancho, p.y - alto), (p.x + p.y - ancho - alto + corte) * 0.7071f);
        }

        static Dictionary<string, List<Pieza>> Chalecos()
        {
            var negro = new Color(0.07f, 0.07f, 0.075f);
            var gris = new Color(0.29f, 0.305f, 0.285f);
            var arena = new Color(0.46f, 0.37f, 0.24f);
            var bosque = new Color(0.165f, 0.18f, 0.115f);
            var plomo = new Color(0.27f, 0.29f, 0.31f);
            var carbono = new Color(0.055f, 0.06f, 0.07f);
            var oro = new Color(0.9f, 0.62f, 0.2f);
            return new Dictionary<string, List<Pieza>>
            {
                ["basico"] = new()
                {
                    Base(gris, 0.011f),
                    // Dos correas a los costados y una placa blanda en el pecho.
                    Frontal("Pecho", p => Caja(DeFrente(p, 0.01f) - new Vector3(0f, 0.21f, 0f), new Vector3(0.112f, 0.115f, 0.011f), 0.01f), p => new Pintura(gris * 1.18f, 0.12f, 0f, Grano.Tela)),
                    Frontal("Costura", p => Mathf.Max(Mathf.Abs(Caja(DeFrente(p, 0.021f) - new Vector3(0f, 0.21f, 0f), new Vector3(0.1f, 0.103f, 0.02f), 0.01f)) - 0.0016f, Mathf.Abs(DeFrente(p, 0.021f).z) - 0.0028f), p => new Pintura(gris * 0.55f, 0.1f)),
                    new()
                    {
                        nombre = "Correas", desde = new(-0.25f, 0.02f, -0.18f), hasta = new(0.25f, 0.2f, 0.18f), paso = 0.003f,
                        forma = p => Mathf.Max(Mathf.Abs(Torso(p) - 0.013f) - 0.004f, Mathf.Max(Mathf.Min(Mathf.Abs(p.y - 0.07f), Mathf.Abs(p.y - 0.145f)) - 0.016f, 0.115f - Mathf.Abs(p.x))),
                        pintura = p => new Pintura(negro * 1.3f, 0.2f, 0f, Grano.Tela)
                    }
                },
                ["reforzado"] = new()
                {
                    Base(arena * 0.82f, 0.014f),
                    Frontal("Placa", p => Caja(DeFrente(p, 0.02f) - new Vector3(0f, 0.255f, 0f), new Vector3(0.122f, 0.105f, 0.018f), 0.016f), p => new Pintura(arena * (0.95f + 0.2f * Ruido(p * 60f)), 0.14f, 0f, Grano.Tela)),
                    Frontal("Cintas", p => Cintas(p - Vector3.forward * 0.024f, 0.036f, 0.112f, 0.0085f, 0.2f, 0.345f), p => new Pintura(arena * 0.62f, 0.16f, 0f, Grano.Tela), 0.0024f),
                    Frontal("Bolsillos", p => Mathf.Min(Bolsillo(p, 0f, 0.085f, new(0.037f, 0.06f, 0.023f), 0.036f), Mathf.Min(Bolsillo(p, 0.083f, 0.085f, new(0.037f, 0.06f, 0.023f), 0.036f), Bolsillo(p, -0.083f, 0.085f, new(0.037f, 0.06f, 0.023f), 0.036f))),
                        p => new Pintura(arena * 0.8f, 0.14f, 0f, Grano.Tela)),
                    Hombreras(p => Bola(p, new Vector3(0.05f, 0.022f, 0.075f)), new Vector3(0.113f, 0.488f, 0f), p => new Pintura(arena * 0.7f, 0.14f, 0f, Grano.Tela))
                },
                ["antiexplosivos"] = new()
                {
                    Base(bosque, 0.02f, -0.02f),
                    // Cuello alto y grueso, abierto por delante.
                    new()
                    {
                        nombre = "Cuello", desde = new(-0.17f, 0.36f, -0.16f), hasta = new(0.17f, 0.6f, 0.17f), paso = 0.003f,
                        forma = p =>
                        {
                            var q = Girar(p - new Vector3(0f, 0.448f, -0.002f), -14f, 0f, 0f);
                            var d = Mathf.Max(Mathf.Abs(Bola(new Vector3(q.x, 0f, q.z), new Vector3(0.105f, 1f, 0.1f))) - 0.017f, Mathf.Abs(q.y) - 0.078f);
                            return Quitar(d, Caja(q - new Vector3(0f, 0.09f, 0.12f), new Vector3(0.036f, 0.085f, 0.06f), 0.02f), 0.02f);
                        },
                        pintura = p => new Pintura(bosque * (1.05f + 0.2f * Ruido(p * 50f)), 0.12f, 0f, Grano.Tela)
                    },
                    Frontal("Placa", p => Caja(DeFrente(p, 0.03f) - new Vector3(0f, 0.2f, 0f), new Vector3(0.128f, 0.135f, 0.022f), 0.02f), p => new Pintura(bosque * 1.25f, 0.14f, 0f, Grano.Tela)),
                    Frontal("Franjas", p => Mathf.Max(Caja(DeFrente(p, 0.049f) - new Vector3(0f, 0.2f, 0f), new Vector3(0.118f, 0.125f, 0.0065f), 0.004f), Mathf.Abs(Mathf.Abs(p.y - 0.2f) - 0.088f) - 0.011f),
                        p => new Pintura(Mathf.Repeat((p.x + p.y) * 26f, 1f) < 0.5f ? new Color(0.88f, 0.66f, 0.12f) : negro, 0.3f)),
                    // El faldón que protege por debajo de la cintura.
                    Frontal("Faldon", p => Caja(Girar(DeFrente(p, 0.018f) - new Vector3(0f, -0.075f, 0f), 6f, 0f, 0f), new Vector3(0.108f - Mathf.Max(0f, -0.075f - p.y) * 0.45f, 0.092f, 0.018f), 0.017f),
                        p => new Pintura(bosque * 1.1f, 0.12f, 0f, Grano.Tela)),
                    Hombreras(p => Casquete(p, new Vector3(0.082f, 0.088f, 0.1f), 0.016f, 0.036f), new Vector3(0.168f, 0.418f, 0f), p => new Pintura(bosque * 1.2f, 0.12f, 0f, Grano.Tela))
                },
                ["pesado"] = new()
                {
                    Base(negro * 1.5f, 0.013f),
                    // Peto con quilla en el centro.
                    Frontal("Peto", p =>
                    {
                        var q = DeFrente(p, 0.03f - Mathf.Abs(p.x) * 0.16f) - new Vector3(0f, 0.275f, 0f);
                        return Mathf.Max(Placa(new Vector2(q.x, q.y), 0.135f, 0.085f, 0.045f), Mathf.Abs(q.z) - 0.013f) - 0.002f;
                    }, p => Chapa(p, plomo)),
                    // Tres bandas que se solapan, como un caparazón.
                    Frontal("Bandas", p =>
                    {
                        var d = float.MaxValue;
                        for (var i = 0; i < 3; i++)
                        {
                            var q = Girar(DeFrente(p, 0.026f + i * 0.004f) - new Vector3(0f, 0.158f - i * 0.053f, 0f), -13f, 0f, 0f);
                            d = Mathf.Min(d, Caja(q, new Vector3(0.137f - i * 0.006f, 0.032f, 0.008f), 0.005f));
                        }
                        return d;
                    }, p => Chapa(p, plomo * 0.86f)),
                    Frontal("Remaches", p =>
                    {
                        var d = float.MaxValue;
                        for (var i = 0; i < 3; i++)
                            d = Mathf.Min(d, Bola(DeFrente(Doblar(p), 0.036f + i * 0.004f) - new Vector3(0.113f - i * 0.006f, 0.152f - i * 0.053f, 0f), Vector3.one * 0.0085f));
                        return Mathf.Min(d, Bola(DeFrente(Doblar(p), 0.026f) - new Vector3(0.108f, 0.275f, 0f), Vector3.one * 0.0095f));
                    }, p => new Pintura(new Color(0.62f, 0.6f, 0.55f), 0.75f, 0.95f), 0.0022f),
                    Hombreras(p =>
                    {
                        var d = float.MaxValue;
                        for (var i = 0; i < 3; i++)
                        {
                            var q = p - new Vector3(i * 0.022f, -i * 0.034f, 0f);
                            d = Mathf.Min(d, Mathf.Max(Mathf.Max(Bola(q, new Vector3(0.082f, 0.07f, 0.098f)), -Bola(q, new Vector3(0.074f, 0.062f, 0.09f))), -0.004f - q.y));
                        }
                        return d;
                    }, new Vector3(0.18f, 0.43f, 0f), p => Chapa(p, plomo))
                },
                ["elite"] = new()
                {
                    Base(carbono * 1.5f, 0.012f),
                    Frontal("Peto", p =>
                    {
                        var q = DeFrente(p, 0.026f) - new Vector3(0f, 0.262f, 0f);
                        // Losetas de seis lados con su junta.
                        var d = Mathf.Max(Placa(new Vector2(q.x, q.y), 0.125f, 0.098f, 0.055f), Mathf.Abs(q.z) - 0.012f);
                        return d + 0.0028f * Mathf.Clamp01(1f - Loseta(q) / 0.0022f);
                    }, p =>
                    {
                        var q = DeFrente(p, 0.026f) - new Vector3(0f, 0.262f, 0f);
                        return new Pintura(Loseta(q) < 0.0016f ? carbono : new Color(0.12f, 0.135f, 0.16f), 0.86f, 0.35f);
                    }, 0.0022f),
                    Frontal("Ribete", p =>
                    {
                        var q = DeFrente(p, 0.033f) - new Vector3(0f, 0.262f, 0f);
                        return Mathf.Max(Mathf.Abs(Placa(new Vector2(q.x, q.y), 0.125f, 0.098f, 0.055f)) - 0.0042f, Mathf.Abs(q.z) - 0.011f);
                    }, p => new Pintura(oro, 0.85f, 1f), 0.0022f),
                    Frontal("Abdomen", p =>
                    {
                        var d = float.MaxValue;
                        for (var i = 0; i < 3; i++)
                        {
                            var q = DeFrente(Doblar(p), 0.018f) - new Vector3(0.052f, 0.128f - i * 0.045f, 0f);
                            d = Mathf.Min(d, Mathf.Max(Placa(new Vector2(q.x + q.y * 0.3f, q.y), 0.046f - i * 0.003f, 0.0185f, 0.014f), Mathf.Abs(q.z) - 0.01f));
                        }
                        return d;
                    }, p => new Pintura(new Color(0.1f, 0.11f, 0.13f), 0.82f, 0.4f)),
                    Frontal("Nucleo", p => Mathf.Max(Hexagono(new Vector2(p.x, DeFrente(p).y - 0.262f), 0.021f), Mathf.Abs(DeFrente(p, 0.036f).z) - 0.008f), p => Hexagono(new Vector2(p.x, p.y - 0.262f), 0.021f) > -0.0055f
                        ? new Pintura(oro, 0.85f, 1f) : new Pintura(new Color(0.25f, 0.75f, 1f), 0.6f, 0f, Grano.Liso, 0.95f), 0.0018f),
                    Hombreras(p => Casquete(p, new Vector3(0.076f, 0.092f, 0.095f), 0.01f, 0.034f), new Vector3(0.166f, 0.412f, 0f),
                        p =>
                        {
                            // Un ribete de oro en el borde de abajo.
                            var borde = Mathf.InverseLerp(0.0105f, 0.0085f, Girar(p - new Vector3(0.166f, 0.412f, 0f), 0f, 0f, -12f).y + 0.034f);
                            return new Pintura(Color.Lerp(new Color(0.12f, 0.135f, 0.16f), oro, borde), 0.86f, Mathf.Lerp(0.35f, 1f, borde));
                        }, 0.0021f)
                }
            };
        }

        // Metros hasta la junta más cercana entre losetas de seis lados.
        static float Loseta(Vector3 q)
        {
            const float lado = 0.0165f;
            var (paso, fila) = (new Vector2(lado * 2f / 0.866f * 0.866f * 1.1547f, lado * 2f), new Vector2(q.x, q.y));
            var a = new Vector2(Mathf.Repeat(fila.x + paso.x * 0.75f, paso.x * 1.5f) - paso.x * 0.75f, Mathf.Repeat(fila.y + paso.y / 2f, paso.y) - paso.y / 2f);
            fila += new Vector2(paso.x * 0.75f, paso.y / 2f);
            var b = new Vector2(Mathf.Repeat(fila.x + paso.x * 0.75f, paso.x * 1.5f) - paso.x * 0.75f, Mathf.Repeat(fila.y + paso.y / 2f, paso.y) - paso.y / 2f);
            return -Mathf.Min(Hexagono(a, lado), Hexagono(b, lado));
        }

        // Acero gastado: los golpes dejan rayas claras y manchas.
        static Pintura Chapa(Vector3 p, Color color)
        {
            var usado = Mathf.SmoothStep(0.52f, 0.75f, Ruido(p * 38f) * 0.65f + Ruido(new Vector3(p.x * 260f, p.y * 40f, p.z * 40f)) * 0.35f);
            return new Pintura(Color.Lerp(color, color * 1.7f, usado * 0.6f), 0.58f + 0.15f * usado, 0.88f);
        }

        // Media cáscara de huevo abierta por abajo, con el borde redondeado.
        static float Casquete(Vector3 p, Vector3 radios, float grueso, float baja)
        {
            var cascara = Mathf.Abs(Bola(p, radios - Vector3.one * (grueso / 2f))) - grueso / 2f;
            return -Unir(-cascara, p.y + baja, 0.005f);
        }

        static Pieza Hombreras(Func<Vector3, float> forma, Vector3 donde, Func<Vector3, Pintura> pintura, float paso = 0.0028f) => new()
        {
            nombre = "Hombreras", desde = new(-0.33f, 0.3f, -0.15f), hasta = new(0.33f, 0.54f, 0.15f), paso = paso,
            forma = p => forma(Girar(Doblar(p) - donde, 0f, 0f, -12f)), pintura = p => pintura(Doblar(p))
        };

        static void Retratar(string clave, List<Pieza> piezas, Material material)
        {
            Alumbrar();
            var modelo = new GameObject(clave);
            foreach (var pieza in piezas)
            {
                var parte = new GameObject(pieza.nombre, typeof(MeshFilter), typeof(MeshRenderer));
                parte.transform.SetParent(modelo.transform, false);
                parte.GetComponent<MeshFilter>().sharedMesh = Esculpir(pieza, piezas);
                parte.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            var bajo = clave == "antiexplosivos" ? -0.18f : 0f;
            var foto = Foto(new Vector3(0f, (bajo + 0.56f) / 2f + 0.01f, 0f), (0.6f - bajo) * 1.08f, new Vector3(5f, 180f + 24f, 0f), 400, 400);
            Guardar(foto, Destino + $"chaleco_{clave}.png");
            foreach (var parte in modelo.GetComponentsInChildren<MeshFilter>())
                Object.DestroyImmediate(parte.sharedMesh);
            Object.DestroyImmediate(modelo);
            Importar(Destino + $"chaleco_{clave}.png");
            Debug.Log("EQUIPO chaleco " + clave);
        }

        // --- Siluetas -------------------------------------------------------------

        /// <summary>Solo las de las armas recién añadidas.</summary>
        public static void SiluetasQueFaltan()
        {
            foreach (var arma in CatalogoArmas.Todas.Where(a => !File.Exists(Siluetas + a.Clave + ".png")))
                HacerSilueta(arma.Clave);
        }

        static void HacerSilueta(string clave)
        {
            var arma = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/Armas/{clave}.prefab"));
            // Sin el fuego de la boca ni la mira que añade el juego, que es igual en todas las armas.
            foreach (var pieza in arma.GetComponentsInChildren<Transform>().Where(x => x.name is "Fogonazo" or "Visor").ToArray())
                pieza.gameObject.SetActive(false);
            var caja = arma.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            const int ancho = 384, alto = 160;
            // Vista de lado, con el cañón hacia la derecha y sin deformar.
            var mide = Mathf.Max(caja.size.y, caja.size.z * alto / ancho) * 1.04f;
            var foto = Foto(caja.center, mide, new Vector3(0f, 270f, 0f), ancho, alto, sinFondo: true);
            var puntos = foto.GetPixels32();
            for (var i = 0; i < puntos.Length; i++)
                puntos[i] = new Color32(255, 255, 255, puntos[i].a);
            foto.SetPixels32(puntos);
            Guardar(foto, Siluetas + clave + ".png");
            Object.DestroyImmediate(arma);
            Importar(Siluetas + clave + ".png");
        }

        // --- Fotos --------------------------------------------------------------

        static void Alumbrar()
        {
            Shader.SetGlobalVector("_MapaSol", new Vector3(-0.55f, 0.62f, 0.75f).normalized);
            Shader.SetGlobalColor("_MapaColorSol", new Color(1.25f, 1.17f, 1.04f));
            Shader.SetGlobalColor("_MapaCielo", new Color(0.62f, 0.7f, 0.82f));
            Shader.SetGlobalColor("_MapaSuelo", new Color(0.26f, 0.24f, 0.22f));
            Shader.SetGlobalColor("_MapaNiebla", Color.clear);
            Shader.SetGlobalColor("_MapaNieblaSol", Color.clear);
        }

        // Se hace dos veces, sobre negro y sobre blanco: la diferencia dice qué es fondo. Al doble de tamaño y reducida, sale con los bordes limpios.
        static Texture2D Foto(Vector3 centro, float alto, Vector3 giro, int w, int h, bool sinFondo = false)
        {
            var camara = new GameObject("Camara").AddComponent<Camera>();
            camara.orthographic = true;
            var mira = Quaternion.Euler(giro);
            camara.transform.SetPositionAndRotation(centro - mira * Vector3.forward * 3f, mira);
            (camara.nearClipPlane, camara.farClipPlane, camara.orthographicSize, camara.aspect) = (0.05f, 8f, alto / 2f, (float)w / h);
            camara.clearFlags = CameraClearFlags.SolidColor;
            Color[] Sobre(Color fondo)
            {
                camara.backgroundColor = fondo;
                var tela = RenderTexture.GetTemporary(w * 2, h * 2, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 8);
                camara.targetTexture = tela;
                camara.Render();
                var chica = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tela, chica);
                RenderTexture.active = chica;
                var leida = new Texture2D(w, h, TextureFormat.RGB24, false);
                leida.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = null;
                camara.targetTexture = null;
                RenderTexture.ReleaseTemporary(tela);
                RenderTexture.ReleaseTemporary(chica);
                var puntos = leida.GetPixels();
                Object.DestroyImmediate(leida);
                return puntos;
            }
            var (negro, blanco) = (Sobre(Color.black), Sobre(Color.white));
            var foto = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (var i = 0; i < negro.Length; i++)
            {
                var tapa = Mathf.Clamp01(1f - (blanco[i].r - negro[i].r + blanco[i].g - negro[i].g + blanco[i].b - negro[i].b) / 3f);
                negro[i] = tapa <= 0.004f ? Color.clear : new Color(Mathf.Clamp01(negro[i].r / tapa), Mathf.Clamp01(negro[i].g / tapa), Mathf.Clamp01(negro[i].b / tapa), tapa);
            }
            foto.SetPixels(negro);
            Object.DestroyImmediate(camara.gameObject);
            return foto;
        }

        static void Guardar(Texture2D foto, string archivo)
        {
            File.WriteAllBytes(archivo, foto.EncodeToPNG());
            Object.DestroyImmediate(foto);
        }

        static void Importar(string ruta)
        {
            AssetDatabase.ImportAsset(ruta);
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            (importador.alphaIsTransparency, importador.mipmapEnabled, importador.npotScale) = (true, true, TextureImporterNPOTScale.None);
            importador.wrapMode = TextureWrapMode.Clamp;
            // Con los gráficos en Baja se recortan las texturas de los mapas, pero los dibujos de los menús no.
            importador.ignoreMipmapLimit = true;
            // Salen pequeños en su tarjeta. Unity solo comprime los que miden potencia de dos: a 400 puntos ocuparían veinte veces más.
            if (ruta.Contains("/chaleco_"))
                importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    { name = "Android", overridden = true, maxTextureSize = 256, format = TextureImporterFormat.ASTC_5x5, compressionQuality = 100 });
            importador.SaveAndReimport();
        }
    }
}
