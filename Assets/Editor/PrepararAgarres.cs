using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightWars.Combate;
using LightWars.Mapas;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Pone las manos de un soldado en cada arma: arrima la palma hasta que toca y cierra cada dedo, hueso a hueso, hasta que choca con
    /// el arma. Guarda el resultado en el prefab del arma (<see cref="AgarreArma"/>). Solo hay que repetirlo si cambia un modelo.
    /// </summary>
    public static class PrepararAgarres
    {
        const string Armas = "Assets/Resources/Armas/";
        const string Modelo = "Assets/Resources/Munecos/manos.prefab";

        /// <summary>Medidas del arma vista de lado, en metros: (z, y).</summary>
        sealed class Medidas
        {
            public string clave;
            // El eje de la empuñadura, de abajo arriba, y su frente y su espalda a la altura del dedo corazón.
            public Vector2 pie, cuello;
            public float espalda, frente;
            public Vector2 gatillo;
            // Dónde apoya la otra mano: "debajo" del guardamanos, en el "cargador", en un "asa" vertical o sobre la otra "mano".
            public string apoyo = "debajo";
            public float apoyoZ;
            // El cargador: su centro, a qué altura se coge, y su inclinación. Sin él, por dónde entran los cartuchos.
            public Vector2 cargador;
            public float inclinado;
            // El cargador va dentro de la empuñadura y se mete empujando con la palma.
            public bool empuja;
            public Vector2 cerrojo;
            // Con la mira telescópica encima no se llega por arriba: el arma se monta por el costado.
            public bool porElCostado;
            public Vector2 asa;
        }

        static readonly Medidas[] Todas =
        {
            new() { clave = "rifle", pie = new(-0.0756f, -0.0933f), cuello = new(-0.037f, -0.0226f), espalda = -0.08f, frente = -0.034f, gatillo = new(0.0035f, -0.032f),
                apoyoZ = 0.215f, cargador = new(0.1085f, -0.085f), inclinado = -4f, cerrojo = new(0.2f, 0.075f) },
            new() { clave = "uzi", pie = new(0.012f, -0.103f), cuello = new(0.018f, -0.018f), espalda = -0.017f, frente = 0.049f, gatillo = new(0.061f, -0.01f),
                apoyo = "mano", cargador = new(0.022f, -0.155f), cerrojo = new(0.1045f, 0.095f) },
            new() { clave = "escopeta", pie = new(-0.091f, -0.055f), cuello = new(-0.037f, 0.018f), espalda = -0.0907f, frente = -0.0375f, gatillo = new(0.012f, -0.019f),
                apoyoZ = 0.265f, cargador = new(0.135f, -0.01f), cerrojo = new(0.075f, 0.05f) },
            new() { clave = "ak47", pie = new(-0.037f, -0.087f), cuello = new(-0.021f, -0.0196f), espalda = -0.049f, frente = 0f, gatillo = new(0.029f, -0.011f),
                apoyoZ = 0.25f, cargador = new(0.145f, -0.07f), inclinado = -30f, cerrojo = new(0.15f, 0.075f) },
            new() { clave = "m4", pie = new(-0.092f, -0.1056f), cuello = new(-0.0537f, -0.029f), espalda = -0.09f, frente = -0.037f, gatillo = new(-0.0117f, -0.03f),
                apoyoZ = 0.22f, cargador = new(0.0686f, -0.094f), inclinado = -11f, cerrojo = new(-0.075f, 0.058f) },
            new() { clave = "escorpion", pie = new(-0.054f, -0.112f), cuello = new(-0.042f, -0.019f), espalda = -0.071f, frente = -0.0165f, gatillo = new(0.0115f, -0.01f),
                apoyo = "cargador", cargador = new(0.0995f, -0.06f), inclinado = -20f, cerrojo = new(0.159f, 0.085f) },
            new() { clave = "aguila", pie = new(-0.008f, -0.056f), cuello = new(0.013f, 0.01f), espalda = -0.023f, frente = 0.039f, gatillo = new(0.06f, 0.018f),
                apoyo = "mano", cargador = new(0.007f, -0.072f), empuja = true, cerrojo = new(0.015f, 0.09f) },
            new() { clave = "francotirador", pie = new(-0.069f, -0.08f), cuello = new(-0.035f, -0.01f), espalda = -0.073f, frente = -0.027f, gatillo = new(0.006f, -0.0066f),
                apoyoZ = 0.235f, cargador = new(0.1f, -0.045f), cerrojo = new(0.27f, 0.09f) },
            new() { clave = "vector", pie = new(-0.063f, -0.104f), cuello = new(-0.0294f, -0.013f), espalda = -0.0655f, frente = -0.0228f, gatillo = new(0.008f, -0.02f),
                apoyo = "asa", asa = new(0.214f, -0.09f), cargador = new(0.083f, -0.191f), inclinado = 19f, cerrojo = new(0.17f, 0.03f) },
            new() { clave = "mp5", pie = new(-0.066f, -0.085f), cuello = new(-0.027f, -0.011f), espalda = -0.071f, frente = -0.02f, gatillo = new(0.008f, -0.02f),
                apoyoZ = 0.2f, cargador = new(0.113f, -0.076f), inclinado = -16f, cerrojo = new(0.2f, 0.075f) },
            new() { clave = "scar", pie = new(-0.076f, -0.099f), cuello = new(-0.03f, -0.013f), espalda = -0.077f, frente = -0.027f, gatillo = new(0.008f, -0.02f),
                apoyoZ = 0.219f, cargador = new(0.093f, -0.085f), inclinado = -11f, cerrojo = new(0.19f, 0.05f) },
            new() { clave = "silencioso", pie = new(-0.059f, -0.094f), cuello = new(-0.031f, -0.012f), espalda = -0.067f, frente = -0.023f, gatillo = new(0.008f, -0.02f),
                apoyoZ = 0.205f, cargador = new(0.091f, -0.09f), inclinado = -10f, cerrojo = new(-0.07f, 0.06f) },
            new() { clave = "aug", pie = new(-0.05f, -0.104f), cuello = new(-0.027f, -0.018f), espalda = -0.07f, frente = -0.025f, gatillo = new(0.008f, -0.02f),
                apoyo = "asa", asa = new(0.194f, -0.084f), cargador = new(-0.159f, -0.094f), inclinado = -12.7f, cerrojo = new(0.127f, 0.043f), porElCostado = true },
            new() { clave = "awp", pie = new(-0.062f, -0.073f), cuello = new(-0.026f, 0.004f), espalda = -0.053f, frente = -0.023f, gatillo = new(0.008f, -0.02f),
                apoyoZ = 0.255f, cargador = new(0.102f, -0.037f), cerrojo = new(0.03f, 0.03f), porElCostado = true },
            new() { clave = "pesado", pie = new(-0.081f, -0.102f), cuello = new(-0.035f, 0.003f), espalda = -0.087f, frente = -0.032f, gatillo = new(0.008f, -0.02f),
                apoyoZ = 0.235f, cargador = new(0.106f, -0.05f), cerrojo = new(0.03f, 0.06f), porElCostado = true },
            new() { clave = "tactico", pie = new(-0.062f, -0.116f), cuello = new(-0.036f, -0.017f), espalda = -0.0785f, frente = -0.025f, gatillo = new(0.008f, -0.02f),
                apoyoZ = 0.26f, cargador = new(0.103f, -0.072f), inclinado = -11f, cerrojo = new(0.03f, 0.04f), porElCostado = true }
        };

        /// <summary>Una mano con sus dedos sueltos, para colocarla en el aire.</summary>
        sealed class Mano
        {
            public readonly Transform muneca;
            public readonly Transform[] huesos = new Transform[15];
            public readonly Quaternion[] reposo;
            // Hacia dónde van los dedos, hacia dónde queda el índice y hacia dónde mira la palma, medido desde la muñeca.
            public readonly Vector3 dedos, indice, palma;
            public readonly Vector3[] nudillos = new Vector3[5];
            // Lo que gira cada hueso al cerrarse, medido desde la muñeca con los dedos estirados.
            readonly Vector3[] ejes = new Vector3[5];
            static readonly float[] Gordo = { 0.0105f, 0.0088f, 0.0088f, 0.0084f, 0.0078f };

            public Mano(Transform muneca, char lado)
            {
                this.muneca = muneca;
                for (var i = 0; i < 15; i++)
                    huesos[i] = (i % 3 == 0 ? muneca : huesos[i - 1]).Find($"Dedo{i / 3}{(i % 3 == 0 ? "" : (i % 3).ToString())}.{lado}");
                reposo = huesos.Select(h => h.localRotation).ToArray();
                Vector3 Desde(Vector3 p) => Quaternion.Inverse(muneca.rotation) * (p - muneca.position);
                for (var i = 0; i < 5; i++)
                    nudillos[i] = Desde(huesos[i * 3].position);
                dedos = nudillos[2].normalized;
                indice = Vector3.ProjectOnPlane(nudillos[1] - nudillos[4], dedos).normalized;
                palma = Vector3.Cross(dedos, indice).normalized;
                if (Vector3.Dot(Desde(Punta(0)) - nudillos[1], palma) < 0f)
                    palma = -palma;
                for (var i = 1; i < 5; i++)
                    ejes[i] = Vector3.Cross(Desde(huesos[i * 3 + 1].position) - nudillos[i], palma).normalized;
            }

            public Vector3 Punta(int dedo) => huesos[dedo * 3 + 2].position + (huesos[dedo * 3 + 2].position - huesos[dedo * 3 + 1].position) * 0.82f;

            /// <summary>La gira para que los dedos y el índice queden hacia donde se dice.</summary>
            public void Orientar(Vector3 haciaDedos, Vector3 haciaIndice) =>
                muneca.rotation = Quaternion.LookRotation(haciaDedos, haciaIndice) * Quaternion.Inverse(Quaternion.LookRotation(dedos, indice));

            public Vector3 Nudillo(int dedo) => muneca.position + muneca.rotation * nudillos[dedo];

            public void Doblar(int dedo, float uno, float dos, float tres, float abre = 0f)
            {
                var eje = muneca.rotation * ejes[dedo];
                var grados = new[] { uno, dos, tres };
                for (var j = 0; j < 3; j++)
                {
                    var hueso = huesos[dedo * 3 + j];
                    hueso.localRotation = reposo[dedo * 3 + j];
                    if (j > 0)
                    {
                        // Lo que ya giró el hueso de antes se lleva el eje consigo.
                    }
                    hueso.rotation = Quaternion.AngleAxis(grados[j], eje) * hueso.rotation;
                    if (j == 0 && abre != 0f)
                        hueso.rotation = Quaternion.AngleAxis(abre, muneca.rotation * palma) * hueso.rotation;
                }
            }

            /// <summary>El pulgar: hacia la palma, hacia los lados, y sus dos nudillos.</summary>
            public void Pulgar(float hacia, float lado, float dos, float tres)
            {
                for (var j = 0; j < 3; j++)
                    huesos[j].localRotation = reposo[j];
                var largo = (huesos[1].position - huesos[0].position).normalized;
                var (p, f) = (muneca.rotation * palma, muneca.rotation * dedos);
                // Cerrar es llevar la punta hacia la palma y hacia los demás dedos.
                huesos[0].rotation = Quaternion.AngleAxis(hacia, Vector3.Cross(largo, p).normalized) * Quaternion.AngleAxis(lado, p) * huesos[0].rotation;
                largo = (huesos[1].position - huesos[0].position).normalized;
                var dobla = Vector3.Cross(largo, (p * 0.6f - muneca.rotation * indice).normalized).normalized;
                huesos[1].rotation = Quaternion.AngleAxis(dos, dobla) * huesos[1].rotation;
                huesos[2].rotation = Quaternion.AngleAxis(tres, dobla) * huesos[2].rotation;
            }

            public (Vector3 a, Vector3 b, float r) Tramo(int dedo, int j) => (huesos[dedo * 3 + j].position,
                j < 2 ? huesos[dedo * 3 + j + 1].position : Punta(dedo), Gordo[dedo] - j * 0.0006f);

            public bool Toca(int dedo, int j)
            {
                var (a, b, r) = Tramo(dedo, j);
                return Physics.CheckCapsule(a, b, r - 0.0012f);
            }

            /// <summary>La palma, como unas cuantas bolas entre la muñeca y los nudillos.</summary>
            public bool TocaPalma()
            {
                for (var d = 1; d < 5; d++)
                foreach (var (t, r) in new[] { (0.97f, 0.0105f), (0.7f, 0.0125f), (0.42f, 0.0135f) })
                    if (Physics.CheckSphere(muneca.position + muneca.rotation * (nudillos[d] * t), r - 0.0015f))
                        return true;
                return false;
            }

            /// <summary>Desde lejos, avanza hacia donde mira la palma hasta tocar.</summary>
            public bool Arrimar(float desde = 0.09f)
            {
                var hacia = muneca.rotation * palma;
                muneca.position -= hacia * desde;
                for (var i = 0; i < desde * 2000f; i++)
                {
                    muneca.position += hacia * 0.001f;
                    if (!TocaPalma())
                        continue;
                    // El guante cede un poco.
                    muneca.position += hacia * 0.001f;
                    return true;
                }
                muneca.position -= hacia * desde;
                return false;
            }

            /// <summary>Cierra un dedo: cada hueso se para al tocar, y los que van detrás siguen.</summary>
            public float[] Cerrar(int dedo, float tope0 = 88f, float tope1 = 100f, float tope2 = 62f)
            {
                var (grados, topes, ritmo) = (new[] { -12f, 0f, 0f }, new[] { tope0, tope1, tope2 }, new[] { 1f, 1.15f, 0.7f });
                var suelto = 0;
                Doblar(dedo, grados[0], grados[1], grados[2]);
                for (var paso = 0; paso < 160 && suelto < 3; paso++)
                {
                    for (var j = suelto; j < 3; j++)
                        grados[j] = Mathf.Min(topes[j], grados[j] + ritmo[j]);
                    Doblar(dedo, grados[0], grados[1], grados[2]);
                    for (var j = 2; j >= suelto; j--)
                    {
                        if (!Toca(dedo, j))
                            continue;
                        suelto = j + 1;
                        break;
                    }
                }
                return grados;
            }

            /// <summary>El índice en el gatillo: la postura que deja la yema más cerca, sin atravesar el arma con los otros huesos.</summary>
            public void AlGatillo(Vector3 gatillo, float lado)
            {
                var (mejor, nota) = (new float[4], float.MaxValue);
                for (var abre = -14f; abre <= 14f; abre += 7f)
                for (var a = -10f; a <= 60f; a += 5f)
                for (var b = 0f; b <= 90f; b += 6f)
                for (var c = 0f; c <= 60f; c += 10f)
                {
                    Doblar(1, a, b, c, abre);
                    var yema = Vector3.Lerp(huesos[5].position, Punta(1), 0.6f);
                    var falta = Vector3.Distance(yema, gatillo + new Vector3(lado * 0.004f, 0f, 0.009f));
                    var suya = falta + (Toca(1, 0) ? 0.03f : 0f) + (Toca(1, 1) ? 0.012f : 0f) + Mathf.Abs(b - 1.6f * c - 15f) * 0.00004f + Mathf.Abs(abre) * 0.00005f;
                    if (suya < nota)
                        (nota, mejor) = (suya, new[] { a, b, c, abre });
                }
                Doblar(1, mejor[0], mejor[1], mejor[2], mejor[3]);
                Debug.Log($"AGARRE   índice {string.Join("/", mejor)} se queda a {nota * 1000f:0} mm");
            }

            /// <summary>El pulgar con la yema en un sitio y apuntando hacia un lado.</summary>
            public void PulgarEn(Vector3 sitio, Vector3 hacia, float peso = 0.02f)
            {
                var (mejor, nota) = (new float[4], float.MaxValue);
                for (var a = -30f; a <= 80f; a += 8f)
                for (var b = -50f; b <= 50f; b += 8f)
                for (var c = -5f; c <= 50f; c += 11f)
                for (var d = -5f; d <= 60f; d += 13f)
                {
                    Pulgar(a, b, c, d);
                    var punta = Punta(0);
                    var suya = Vector3.Distance(Vector3.Lerp(huesos[2].position, punta, 0.7f), sitio)
                        + (1f - Vector3.Dot((punta - huesos[1].position).normalized, hacia)) * peso
                        + (Toca(0, 0) ? 0.02f : 0f) + (Toca(0, 1) ? 0.02f : 0f) + (Toca(0, 2) ? 0.012f : 0f) + (Mathf.Abs(a) + Mathf.Abs(b)) * 0.00003f;
                    if (suya < nota)
                        (nota, mejor) = (suya, new[] { a, b, c, d });
                }
                Pulgar(mejor[0], mejor[1], mejor[2], mejor[3]);
                Debug.Log($"AGARRE   pulgar {string.Join("/", mejor)} nota {nota * 1000f:0}");
            }

            public AgarreArma.Mano Guardar() => new() { muneca = new Pose(muneca.position, muneca.rotation), dedos = huesos.Select(h => h.localRotation).ToArray() };
        }

        [MenuItem("LightWars/Preparar agarres")]
        public static void Preparar()
        {
            var elegidas = Environment.GetEnvironmentVariable("ARMAS")?.Split(',');
            foreach (var medidas in Todas.Where(m => elegidas == null || elegidas.Contains(m.clave)))
                Agarrar(medidas);
            AssetDatabase.SaveAssets();
        }

        static Vector3 En(Vector2 zy, float x = 0f) => new(x, zy.y, zy.x);

        static void Agarrar(Medidas m)
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            Debug.Log("AGARRE " + m.clave);
            var culata = 0f;
            var ruta = $"{Armas}{m.clave}.prefab";
            var arma = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ruta));
            foreach (var malla in arma.GetComponentsInChildren<MeshFilter>(true))
            {
                if (malla.transform.name == "Fogonazo" || malla.transform.parent.name == "Visor")
                    continue;
                culata = Mathf.Max(culata, -malla.gameObject.AddComponent<MeshCollider>().bounds.min.z);
            }
            var soldado = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Modelo));
            var huesos = soldado.GetComponentsInChildren<Transform>().GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            Mano Nueva(char lado)
            {
                var muneca = huesos["Wrist." + lado];
                muneca.SetParent(null, true);
                return new Mano(muneca, lado);
            }
            Physics.SyncTransforms();

            // --- La derecha, en la empuñadura
            var d = Nueva('R');
            var eje = En(m.cuello - m.pie).normalized;
            Vertical(d, eje, 1f, 24f);
            // El índice a la altura del gatillo, y los nudillos hacia el frente de la empuñadura.
            var centro = En(new Vector2((m.espalda + m.frente) / 2f, m.gatillo.y));
            var hacia = d.muneca.rotation * d.dedos;
            Llevar(d, 1, eje, Vector3.Dot(En(m.gatillo), eje) - 0.006f);
            Llevar(d, 2, hacia, Vector3.Dot(centro, hacia) + (m.frente - m.espalda) * 0.2f);
            Llevar(d, 2, d.muneca.rotation * d.palma, Vector3.Dot(centro, d.muneca.rotation * d.palma));
            Debug.Log($"AGARRE   palma derecha toca {d.Arrimar()} muñeca {d.muneca.position:F3}");
            for (var i = 2; i < 5; i++)
                Debug.Log($"AGARRE   dedo {i}: {string.Join("/", d.Cerrar(i).Select(g => g.ToString("0")))}");
            d.AlGatillo(En(m.gatillo), 1f);
            var ladoIzquierdo = Lado(-1f, m.gatillo.y + 0.012f, m.gatillo.x - 0.015f);
            d.PulgarEn(ladoIzquierdo + Vector3.left * 0.008f, new Vector3(-0.1f, 0f, 1f).normalized);
            var derecha = d.Guardar();

            // --- La izquierda, donde apoya
            AgarreArma.Mano izquierda;
            var z = Nueva('L');
            var estirados = z.reposo;
            if (m.apoyo == "debajo")
            {
                Debajo(z, m.apoyoZ, 28f, 34f);
                izquierda = z.Guardar();
            }
            else if (m.apoyo is "cargador" or "asa")
            {
                var asa = m.apoyo == "asa";
                Rodear(z, asa ? m.asa : m.cargador, asa ? 0f : m.inclinado, 26f);
                izquierda = z.Guardar();
            }
            else
            {
                // Las dos manos juntas: la izquierda rodea los dedos de la derecha, que cuentan como parte del arma.
                var topes = new List<GameObject>();
                for (var i = 1; i < 5; i++)
                for (var j = 0; j < 3; j++)
                {
                    if (i == 1 && j > 0)
                        continue;
                    var (a, b, r) = d.Tramo(i, j);
                    var tope = new GameObject("Tope", typeof(CapsuleCollider));
                    tope.transform.SetPositionAndRotation((a + b) / 2f, Quaternion.LookRotation(b - a));
                    var capsula = tope.GetComponent<CapsuleCollider>();
                    (capsula.direction, capsula.radius, capsula.height) = (2, r, (b - a).magnitude + r * 2f);
                    topes.Add(tope);
                }
                Physics.SyncTransforms();
                Vertical(z, eje, -1f, 38f);
                var suyo = z.muneca.rotation * z.dedos;
                Llevar(z, 1, eje, Vector3.Dot(d.Nudillo(2), eje) - 0.002f);
                Llevar(z, 2, suyo, Vector3.Dot(En(new Vector2(m.frente, m.gatillo.y - 0.03f)), suyo) + 0.004f);
                Llevar(z, 2, z.muneca.rotation * z.palma, Vector3.Dot(centro, z.muneca.rotation * z.palma));
                Debug.Log($"AGARRE   palma izquierda toca {z.Arrimar()} muñeca {z.muneca.position:F3}");
                for (var i = 1; i < 5; i++)
                    Debug.Log($"AGARRE   dedo {i}: {string.Join("/", z.Cerrar(i).Select(g => g.ToString("0")))}");
                z.PulgarEn(Lado(-1f, m.gatillo.y + 0.012f, m.gatillo.x + 0.012f) + Vector3.left * 0.009f, new Vector3(0f, 0.1f, 1f).normalized);
                foreach (var tope in topes)
                    Object.DestroyImmediate(tope);
                izquierda = z.Guardar();
            }

            // --- La izquierda al recargar
            void Estirar()
            {
                for (var i = 0; i < 15; i++)
                    z.huesos[i].localRotation = estirados[i];
            }
            Estirar();
            var corredera = arma.transform.Find("Corredera") != null;
            if (corredera)
            {
                // Con el cartucho entre los dedos, por debajo del cajón.
                Debajo(z, m.cargador.x, 10f, 20f);
                z.muneca.position += Vector3.down * 0.028f;
            }
            else if (m.empuja)
                Debajo(z, m.cargador.x, 8f, 30f);
            else
                Rodear(z, m.cargador, m.inclinado, 30f);
            var enCargador = z.Guardar();
            Estirar();
            if (m.porElCostado)
            {
                // La palma contra el costado izquierdo, con los dedos hacia delante y un poco hacia arriba.
                z.Orientar(new Vector3(0.18f, 0.35f, 0.92f).normalized, Vector3.ProjectOnPlane(Vector3.up, new Vector3(0.18f, 0.35f, 0.92f)).normalized);
                z.muneca.position += Lado(-1f, m.cerrojo.y, m.cerrojo.x) - Vector3.Lerp(z.Nudillo(2), z.Nudillo(3), 0.5f);
                Debug.Log($"AGARRE   costado toca {z.Arrimar()}");
                for (var i = 1; i < 5; i++)
                    z.Cerrar(i, 40f, 50f, 30f);
                z.PulgarEn(Lado(-1f, m.cerrojo.y + 0.03f, m.cerrojo.x - 0.02f) + Vector3.left * 0.009f, new Vector3(0f, 0.9f, 0.4f).normalized);
            }
            else
            {
            // Por encima del arma, con los dedos en el cerrojo.
            z.Orientar(new Vector3(0.9f, -0.3f, 0.3f).normalized, Vector3.ProjectOnPlane(new Vector3(-0.25f, 0.1f, 1f), new Vector3(0.9f, -0.3f, 0.3f)).normalized);
            var alto = Techo(m.cerrojo.x);
            z.muneca.position += En(new Vector2(m.cerrojo.x, Mathf.Max(alto, m.cerrojo.y))) - Vector3.Lerp(z.Nudillo(2), z.Nudillo(3), 0.5f);
            Debug.Log($"AGARRE   cerrojo toca {z.Arrimar()}");
            for (var i = 1; i < 5; i++)
                z.Cerrar(i, 60f, 80f, 50f);
            z.PulgarEn(Lado(-1f, Mathf.Max(alto, m.cerrojo.y) - 0.02f, m.cerrojo.x) + Vector3.left * 0.009f, new Vector3(0.2f, -0.3f, 0.9f).normalized);
            }
            var enCerrojo = z.Guardar();

            Object.DestroyImmediate(soldado);
            Object.DestroyImmediate(d.muneca.gameObject);
            Object.DestroyImmediate(z.muneca.gameObject);
            Object.DestroyImmediate(arma);

            var prefab = PrefabUtility.LoadPrefabContents(ruta);
            var agarre = prefab.TryGetComponent<AgarreArma>(out var habia) ? habia : prefab.AddComponent<AgarreArma>();
            (agarre.derecha, agarre.izquierda, agarre.enCargador, agarre.enCerrojo) = (derecha, izquierda, enCargador, enCerrojo);
            agarre.culata = culata;
            var sale = m.inclinado * Mathf.Deg2Rad;
            agarre.sale = m.empuja ? -eje : new Vector3(0f, -Mathf.Cos(sale), -Mathf.Sin(sale));
            PrefabUtility.SaveAsPrefabAsset(prefab, ruta);
            PrefabUtility.UnloadPrefabContents(prefab);
        }

        /// <summary>Mueve la mano a lo largo de un eje hasta que un nudillo quede a esa altura.</summary>
        static void Llevar(Mano mano, int nudillo, Vector3 eje, float hasta) =>
            mano.muneca.position += eje * (hasta - Vector3.Dot(mano.Nudillo(nudillo), eje));

        /// <summary>La pone como para coger algo que está de pie.</summary>
        /// <param name="lado">Por qué lado llega: 1, por la derecha.</param>
        /// <param name="gira">Grados que la palma se vuelve hacia delante.</param>
        static void Vertical(Mano mano, Vector3 eje, float lado, float gira)
        {
            var g = gira * Mathf.Deg2Rad;
            var dedos = Vector3.ProjectOnPlane(new Vector3(lado * Mathf.Sin(g), 0f, Mathf.Cos(g)), eje).normalized;
            mano.Orientar(dedos, eje);
        }

        /// <summary>Coge algo que está de pie, como el cargador o un asa.</summary>
        static void Rodear(Mano mano, Vector2 sitio, float inclinado, float gira)
        {
            var a = inclinado * Mathf.Deg2Rad;
            var eje = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a));
            Vertical(mano, eje, -1f, gira);
            var centro = En(sitio);
            var (dedos, palma) = (mano.muneca.rotation * mano.dedos, mano.muneca.rotation * mano.palma);
            Llevar(mano, 2, eje, Vector3.Dot(centro, eje));
            Llevar(mano, 2, dedos, Vector3.Dot(centro, dedos) + 0.012f);
            Llevar(mano, 2, palma, Vector3.Dot(centro, palma));
            Debug.Log($"AGARRE   palma rodeando toca {mano.Arrimar()} muñeca {mano.muneca.position:F3}");
            for (var i = 1; i < 5; i++)
                Debug.Log($"AGARRE   dedo {i}: {string.Join("/", mano.Cerrar(i).Select(g => g.ToString("0")))}");
            mano.PulgarEn(centro + eje * 0.035f + new Vector3(-0.022f, 0f, -0.012f), eje);
        }

        /// <param name="ladea">Cuánto mira la palma hacia el lado contrario.</param>
        /// <param name="cruza">Cuánto se adelantan los dedos.</param>
        static void Debajo(Mano mano, float z, float ladea, float cruza)
        {
            var g = ladea * Mathf.Deg2Rad;
            var palma = new Vector3(Mathf.Sin(g), Mathf.Cos(g), 0f);
            var giro = Quaternion.AngleAxis(-cruza, palma);
            var dedos = giro * new Vector3(Mathf.Cos(g), -Mathf.Sin(g), 0f);
            var indice = giro * Vector3.forward;
            mano.Orientar(dedos, indice);
            var suelo = Physics.Raycast(new Vector3(0f, -1f, z), Vector3.up, out var toque, 2f) ? toque.point.y : 0f;
            var centro = new Vector3(0f, suelo + 0.015f, z);
            mano.muneca.position += centro - Vector3.Lerp(mano.Nudillo(2), mano.Nudillo(3), 0.5f);
            mano.muneca.position += dedos * 0.006f;
            Debug.Log($"AGARRE   palma debajo toca {mano.Arrimar()} muñeca {mano.muneca.position:F3} suelo {suelo:F3}");
            for (var i = 1; i < 5; i++)
                Debug.Log($"AGARRE   dedo {i}: {string.Join("/", mano.Cerrar(i).Select(g => g.ToString("0")))}");
            var techo = Techo(z + 0.02f);
            mano.PulgarEn(Lado(-1f, Mathf.Lerp(suelo, techo, 0.5f), z + 0.035f) + Vector3.left * 0.01f, new Vector3(0f, 0.25f, 1f).normalized);
        }

        /// <summary>El punto del costado del arma a esa altura. Si no hay nada, en medio.</summary>
        static Vector3 Lado(float lado, float y, float z) =>
            Physics.Raycast(new Vector3(lado, y, z), Vector3.right * -lado, out var toque, 1f) ? toque.point : new Vector3(lado * 0.015f, y, z);

        static float Techo(float z) => Physics.Raycast(new Vector3(0f, 1f, z), Vector3.down, out var toque, 2f) ? toque.point.y : 0f;

        // --- Revisión ---------------------------------------------------------------------

        /// <summary>Un soldado con cada arma, de cerca y por cuatro lados.</summary>
        public static void Retratos()
        {
            ShaderUtil.allowAsyncCompilation = false;
            const System.Reflection.BindingFlags dentro = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var carpeta = Environment.GetEnvironmentVariable("SS") + "/";
            var elegidas = Environment.GetEnvironmentVariable("ARMAS")?.Split(',');
            var quien = Environment.GetEnvironmentVariable("QUIEN") ?? "eclipse";
            foreach (var datos in CatalogoArmas.Todas.Where(a => elegidas == null || elegidas.Contains(a.Clave)))
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
                Mapa.AlumbrarSinMapa();
                var luz = new GameObject("Luz").AddComponent<Light>();
                (luz.type, luz.intensity, luz.transform.rotation) = (LightType.Directional, 1.5f, Quaternion.Euler(45f, 150f, 0f));
                (RenderSettings.ambientMode, RenderSettings.ambientLight) = (AmbientMode.Flat, Color.white * 0.6f);
                var muneco = Muneco.Crear(quien, datos, null, new Color(0.85f, 0.12f, 0.1f), true);
                var animador = muneco.GetComponent<Animator>();
                animador.Rebind();
                animador.Update(0.4f);
                typeof(Muneco).GetMethod("LateUpdate", dentro).Invoke(muneco, null);
                var soporte = (Transform)typeof(Muneco).GetField("soporte", dentro).GetValue(muneco);
                var camara = new GameObject("Camara").AddComponent<Camera>();
                (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane, camara.clearFlags, camara.backgroundColor) =
                    (30f, 0.02f, 60f, CameraClearFlags.SolidColor, new Color(0.62f, 0.68f, 0.72f));
                var medio = soporte.TransformPoint(new Vector3(0f, 0f, 0.12f));
                foreach (var (nombre, desde, lejos) in new[]
                {
                    ("izq", new Vector3(-1f, 0.12f, 0.3f), 1.9f), ("der", new Vector3(1f, 0.12f, 0.3f), 1.9f), ("frente", new Vector3(-0.55f, 0.15f, 1f), 2.1f)
                })
                {
                    var lugar = medio + soporte.TransformDirection(desde.normalized) * lejos;
                    camara.transform.SetPositionAndRotation(lugar, Quaternion.LookRotation(medio - lugar));
                    Obra.Fotografiar(camara, $"{carpeta}{datos.Clave}_{nombre}.jpg", 640, 520);
                }
                // Y como lo ve quien juega, en la mano y a mitad de una recarga.
                Object.DestroyImmediate(muneco.gameObject);
                camara.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 0f), Quaternion.identity);
                camara.fieldOfView = 62f;
                var mano = new GameObject("Mano").transform;
                mano.SetParent(camara.transform, false);
                mano.localScale = Vector3.one * 0.36f;
                var propia = Arma.Crear(mano, datos, null, CatalogoPersonajes.Buscar(quien));
                var colocar = typeof(Arma).GetMethod("Colocar", dentro);
                foreach (var r in new[] { -1f, 0.2f, 0.8f })
                {
                    typeof(Arma).GetField("<Recargando>k__BackingField", dentro).SetValue(propia, r >= 0f);
                    typeof(Arma).GetField("finRecarga", dentro).SetValue(propia, Time.time + (1f - r) * datos.SegundosDeRecarga);
                    colocar.Invoke(propia, null);
                    Obra.Fotografiar(camara, $"{carpeta}{datos.Clave}_ojo{(r < 0f ? "" : Mathf.RoundToInt(r * 100f).ToString())}.jpg", 640, 520);
                }
            }
            Debug.Log("AGARRE retratos listos");
        }

        public static void MontarYRetratos()
        {
            PrepararArmas.Preparar();
            Retratos();
        }

        public static void PrepararYRetratos()
        {
            Preparar();
            Retratos();
        }
    }
}
