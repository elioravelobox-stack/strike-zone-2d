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
    /// Los legendarios: diseños propios sobre cuerpos de artistas que permiten usarlos (Assets/Modelos/Legendarios/LEEME.txt). Los
    /// originales no van con el proyecto. Como vienen sin huesos, se les ponen los de un soldado y cada placa se queda rígida.
    /// </summary>
    public static partial class PrepararMilitares
    {
        const string TallerLegendarios = "Assets/Modelos/Legendarios/";
        const string Descargas = "PruebasPC/descargas/";

        sealed class Modelado
        {
            public Vector3[] puntos, normales;
            public Vector2[] dibujo;
            // De cada triángulo: sus puntos, de qué está hecho y a qué placa suelta pertenece.
            public int[] puntas, material, placa;
            public int placas;
        }

        static Modelado LeerModelo(string archivo)
        {
            using var b = new BinaryReader(File.OpenRead(archivo));
            var (puntos, caras, placas) = (b.ReadInt32(), b.ReadInt32(), b.ReadInt32());
            var m = new Modelado { puntos = new Vector3[puntos], normales = new Vector3[puntos], dibujo = new Vector2[puntos], puntas = new int[caras * 3], material = new int[caras], placa = new int[caras], placas = placas };
            for (var i = 0; i < puntos; i++)
            {
                m.puntos[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                m.normales[i] = new Vector3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                m.dibujo[i] = new Vector2(b.ReadSingle(), b.ReadSingle());
            }
            for (var c = 0; c < caras; c++)
            {
                for (var k = 0; k < 3; k++)
                    m.puntas[c * 3 + k] = b.ReadInt32();
                (m.material[c], m.placa[c]) = (b.ReadInt32(), b.ReadInt32());
            }
            return m;
        }

        // Las articulaciones del caballero, en metros. Las de los lados, las de X positiva.
        static readonly Dictionary<string, Vector3> Caballero = new()
        {
            ["Pelvis"] = new(0f, 0.98f, -0.01f), ["Spine"] = new(0f, 1.08f, -0.01f), ["Spine1"] = new(0f, 1.2f, -0.01f), ["Spine2"] = new(0f, 1.33f, -0.02f),
            ["Neck"] = new(0f, 1.53f, -0.03f), ["Head"] = new(0f, 1.6f, -0.02f), ["Clavicle"] = new(0.035f, 1.48f, -0.03f), ["UpperArm"] = new(0.205f, 1.445f, -0.075f),
            ["Forearm"] = new(0.295f, 1.168f, -0.097f), ["Hand"] = new(0.342f, 0.985f, 0.005f), ["Finger2"] = new(0.338f, 0.9f, 0.055f), ["Thigh"] = new(0.1f, 0.94f, -0.005f),
            ["Calf"] = new(0.112f, 0.545f, 0.012f), ["Foot"] = new(0.162f, 0.13f, -0.065f), ["Toe0"] = new(0.184f, 0.043f, 0.086f)
        };

        // Lo que ya viene con su sitio en la imagen final.
        const int DeGuante = 5, DeBota = 6;
        static Rect DeLasPiernas;

        // Cuánto queda más allá de la muñeca, a lo largo del brazo.
        static float EnLaMano(Vector3 p, Dictionary<string, Vector3> sitios)
        {
            if (sitios == Caballero)
                return EnLaDelCaballero(p, sitios);
            var hacia = (sitios["Hand"] - sitios["Forearm"]).normalized;
            var d = new Vector3(Mathf.Abs(p.x), p.y, p.z) - sitios["Hand"];
            var largo = Vector3.Dot(d, hacia);
            return (d - hacia * largo).magnitude > 0.13f || largo < -0.3f ? -1f : largo;
        }

        static float EnLaDelCaballero(Vector3 p, Dictionary<string, Vector3> sitios) =>
            Mathf.Abs(p.x) < 0.24f || p.y > 1.1f ? -1f : Vector3.Dot(new Vector3(Mathf.Abs(p.x), p.y, p.z) - sitios["Hand"], (sitios["Hand"] - sitios["Forearm"]).normalized);

        /// <summary>Pone el esqueleto de un soldado dentro del modelo y une a él cada punto. Las manos son las del soldado, que doblan bien los dedos.</summary>
        /// <param name="fijas">Placas que van enteras con un hueso, digan lo que digan sus vecinos.</param>
        /// <param name="guantes">Dónde va la foto de la mano en la imagen final. La derecha usa la de la izquierda, del revés.</param>
        /// <param name="deLaFoto">De qué parte de la foto del soldado sale.</param>
        static GameObject PonerHuesos(Modelado m, Dictionary<string, Vector3> sitios, Func<int, bool> rigida, Dictionary<int, string> fijas, RectInt guantes, out Dictionary<string, int> numero, out Rect deLaFoto, RectInt dorso, RectInt? piernas = null)
        {
            var suyo = Abrir("Military_Male_01");
            var piel = suyo.GetComponentInChildren<SkinnedMeshRenderer>();
            var s = suyo.GetComponentsInChildren<Transform>().GroupBy(t => t.name.Replace("Bip01 ", "")).ToDictionary(g => g.Key, g => g.First());
            var lados = new[] { ("L ", Mathf.Sign(s["L Hand"].position.x)), ("R ", Mathf.Sign(s["R Hand"].position.x)) };
            foreach (var hueso in new[] { "Pelvis", "Spine", "Spine1", "Spine2", "Neck", "Head" })
                s[hueso].position = sitios[hueso];
            foreach (var (lado, signo) in lados)
            {
                Vector3 En(string hueso) => Vector3.Scale(sitios[hueso], new Vector3(signo, 1f, 1f));
                s[lado + "Clavicle"].position = En("Clavicle");
                foreach (var (hueso, sigue) in new[] { ("UpperArm", "Forearm"), ("Forearm", "Hand"), ("Hand", "Finger2"), ("Thigh", "Calf"), ("Calf", "Foot") })
                {
                    s[lado + hueso].position = En(hueso);
                    Girar(s[lado + hueso], s[lado + sigue].position - s[lado + hueso].position, En(sigue) - En(hueso));
                }
                var pie = s[lado + "Foot"];
                pie.position = En("Foot");
                Girar(pie, s[lado + "Toe0"].position - pie.position, En("Toe0") - En("Foot"));
            }

            // Cada punto se mueve como el del soldado que tiene más cerca.
            var malla = piel.sharedMesh;
            var (puntos, pesos) = (malla.vertices, malla.boneWeights);
            var mueve = piel.bones.Select((b, i) => b.localToWorldMatrix * malla.bindposes[i]).ToArray();
            var suyos = puntos.Select((p, v) => mueve[pesos[v].boneIndex0].MultiplyPoint3x4(p) * pesos[v].weight0 + mueve[pesos[v].boneIndex1].MultiplyPoint3x4(p) * pesos[v].weight1
                + mueve[pesos[v].boneIndex2].MultiplyPoint3x4(p) * pesos[v].weight2 + mueve[pesos[v].boneIndex3].MultiplyPoint3x4(p) * pesos[v].weight3).ToArray();
            var cuantos = piel.bones.Length;
            const int vecinos = 6;
            var de = new Dictionary<int, float>[m.puntos.Length];
            Parallel.For(0, m.puntos.Length, i =>
            {
                var (cerca, lejos) = (new int[vecinos], new float[vecinos]);
                Array.Fill(lejos, float.MaxValue);
                for (var v = 0; v < suyos.Length; v++)
                {
                    var d = (suyos[v] - m.puntos[i]).sqrMagnitude;
                    // Las manos quedan junto a los muslos: cada punto busca solo en su lado.
                    if (d >= lejos[vecinos - 1])
                        continue;
                    var k = vecinos - 1;
                    for (; k > 0 && lejos[k - 1] > d; k--)
                        (lejos[k], cerca[k]) = (lejos[k - 1], cerca[k - 1]);
                    (lejos[k], cerca[k]) = (d, v);
                }
                var suma = new Dictionary<int, float>();
                for (var k = 0; k < vecinos; k++)
                {
                    var (w, fuerza) = (pesos[cerca[k]], 1f / (lejos[k] + 1e-5f));
                    foreach (var (hueso, peso) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                    {
                        if (peso > 0f)
                            suma[hueso] = suma.GetValueOrDefault(hueso) + peso * fuerza;
                    }
                }
                de[i] = suma;
            });

            // El metal no se dobla: toda la placa va con los mismos huesos, dos como mucho.
            var nombre = piel.bones.Select(b => b.name.Replace("Bip01 ", "")).ToArray();
            var cabeza = Array.IndexOf(nombre, "Head");
            var dePlaca = new Dictionary<int, Dictionary<int, float>>();
            var cajas = new Dictionary<int, Bounds>();
            for (var c = 0; c < m.placa.Length; c++)
            {
                if (!rigida(m.material[c]))
                    continue;
                if (!dePlaca.TryGetValue(m.placa[c], out var suma))
                {
                    suma = dePlaca[m.placa[c]] = new Dictionary<int, float>();
                    cajas[m.placa[c]] = new Bounds(m.puntos[m.puntas[c * 3]], Vector3.zero);
                }
                for (var k = 0; k < 3; k++)
                {
                    var i = m.puntas[c * 3 + k];
                    var caja = cajas[m.placa[c]];
                    caja.Encapsulate(m.puntos[i]);
                    cajas[m.placa[c]] = caja;
                    var total = de[i].Values.Sum();
                    foreach (var (hueso, peso) in de[i])
                        suma[hueso] = suma.GetValueOrDefault(hueso) + peso / total;
                }
            }
            foreach (var placa in dePlaca.Keys.ToArray())
            {
                var orden = dePlaca[placa].OrderByDescending(p => p.Value).Take(2).ToArray();
                var parte = orden[0].Value / orden.Sum(p => p.Value);
                dePlaca[placa] = cajas[placa].center.y > sitios["Head"].y || cajas[placa].min.y > sitios["Neck"].y - 0.02f ? new() { [cabeza] = 1f }
                    : parte > 0.68f ? new() { [orden[0].Key] = 1f } : orden.ToDictionary(p => p.Key, p => p.Value);
            }
            foreach (var (placa, hueso) in fijas)
            {
                if (!cajas.TryGetValue(placa, out var caja))
                    continue;
                // Sin decir el lado, el suyo.
                var cual = Array.IndexOf(nombre, hueso);
                dePlaca[placa] = new() { [cual >= 0 ? cual : Array.IndexOf(nombre, lados.First(l => l.Item2 * caja.center.x > 0f).Item1 + hueso)] = 1f };
            }
            // Lo que queda justo debajo de una placa se mueve con ella: si no, al doblarse la atravesaría.
            var placas = Enumerable.Range(0, m.placa.Length).Where(c => rigida(m.material[c]) && dePlaca.ContainsKey(m.placa[c])).SelectMany(c => new[] { (m.puntas[c * 3], m.placa[c]), (m.puntas[c * 3 + 1], m.placa[c]), (m.puntas[c * 3 + 2], m.placa[c]) }).Distinct()
                .Select(p => (sitio: m.puntos[p.Item1], pesos: dePlaca[p.Item2])).ToArray();
            var debajo = Enumerable.Range(0, m.placa.Length).Where(c => !rigida(m.material[c])).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).Distinct().ToArray();
            Parallel.ForEach(debajo, i =>
            {
                var (cual, d) = (-1, 0.045f * 0.045f);
                for (var k = 0; k < placas.Length; k++)
                {
                    if ((placas[k].sitio - m.puntos[i]).sqrMagnitude < d)
                        (cual, d) = (k, (placas[k].sitio - m.puntos[i]).sqrMagnitude);
                }
                if (cual < 0)
                    return;
                var cuanto = Mathf.SmoothStep(0f, 1f, (0.045f - Mathf.Sqrt(d)) / 0.022f);
                var (total, mezcla) = (de[i].Values.Sum(), new Dictionary<int, float>());
                foreach (var (hueso, peso) in de[i])
                    mezcla[hueso] = peso / total * (1f - cuanto);
                var suyo2 = placas[cual].pesos.Values.Sum();
                foreach (var (hueso, peso) in placas[cual].pesos)
                    mezcla[hueso] = mezcla.GetValueOrDefault(hueso) + peso / suyo2 * cuanto;
                de[i] = mezcla;
            });
            for (var c = 0; c < m.placa.Length; c++)
            {
                if (!dePlaca.TryGetValue(m.placa[c], out var suma) || !rigida(m.material[c]))
                    continue;
                for (var k = 0; k < 3; k++)
                    de[m.puntas[c * 3 + k]] = suma;
            }
            var finales = de.Select(suma =>
            {
                var orden = suma.OrderByDescending(p => p.Value).Take(4).Select(p => (p.Key, p.Value)).Concat(Enumerable.Repeat((0, 0f), 4)).Take(4).ToArray();
                var total = orden.Sum(p => p.Item2);
                return new BoneWeight
                {
                    boneIndex0 = orden[0].Item1, weight0 = orden[0].Item2 / total, boneIndex1 = orden[1].Item1, weight1 = orden[1].Item2 / total,
                    boneIndex2 = orden[2].Item1, weight2 = orden[2].Item2 / total, boneIndex3 = orden[3].Item1, weight3 = orden[3].Item2 / total
                };
            }).ToList();
            numero = nombre.Select((n, i) => (n, i)).GroupBy(p => p.n).ToDictionary(g => g.Key, g => g.First().i);

            // Las manos del soldado, con algo de muñeca para que entre en el puño de la armadura.
            var (normalesSuyas, fotoSuya, carasSuyas) = (malla.normals, malla.uv, malla.triangles);
            var mano = nombre.Select(n => n.Contains("Hand") || n.Contains("Finger") ? 1 : n.Contains("Forearm") ? 2 : 0).ToArray();
            deLaFoto = default;
            var (puntosM, normalesM, dibujoM, puntasM, materialM, placaM) = (m.puntos.ToList(), m.normales.ToList(), m.dibujo.ToList(), m.puntas.ToList(), m.material.ToList(), m.placa.ToList());
            for (var l = 0; l < 2; l++)
            {
                var (lado, signo) = lados[l];
                bool Sirve(int v) => mano[pesos[v].boneIndex0] > 0 && Mathf.Sign(suyos[v].x) == signo && EnLaMano(suyos[v], sitios) > -0.11f;
                var suyas = Enumerable.Range(0, carasSuyas.Length / 3).Where(c => Sirve(carasSuyas[c * 3]) && Sirve(carasSuyas[c * 3 + 1]) && Sirve(carasSuyas[c * 3 + 2])).ToArray();
                var usados = suyas.SelectMany(c => new[] { carasSuyas[c * 3], carasSuyas[c * 3 + 1], carasSuyas[c * 3 + 2] }).Distinct().ToArray();
                var (x0, x1, y0, y1) = (usados.Min(v => fotoSuya[v].x), usados.Max(v => fotoSuya[v].x), usados.Min(v => fotoSuya[v].y), usados.Max(v => fotoSuya[v].y));
                if (l == 0)
                    deLaFoto = new Rect(x0, y0, x1 - x0, y1 - y0);
                var nuevo = new Dictionary<int, int>();
                foreach (var v in usados)
                {
                    nuevo[v] = puntosM.Count;
                    // Dentro del puño se estrecha, para no atravesar la armadura.
                    var brazo = Vector3.Scale(sitios["Hand"] - sitios["Forearm"], new Vector3(signo, 1f, 1f)).normalized;
                    var eje = Vector3.Scale(sitios["Hand"], new Vector3(signo, 1f, 1f)) + brazo * EnLaMano(suyos[v], sitios);
                    puntosM.Add(Vector3.Lerp(suyos[v], eje, 0.32f * Mathf.Clamp01((-0.04f - EnLaMano(suyos[v], sitios)) / 0.04f)));
                    normalesM.Add(mueve[pesos[v].boneIndex0].MultiplyVector(normalesSuyas[v]).normalized);
                    var u = (fotoSuya[v].x - x0) / (x1 - x0);
                    dibujoM.Add(EnSitio(guantes, new Vector2(l == 0 ? u : 1f - u, (fotoSuya[v].y - y0) / (y1 - y0))));
                    finales.Add(pesos[v]);
                }
                foreach (var c in suyas)
                {
                    for (var k = 0; k < 3; k++)
                        puntasM.Add(nuevo[carasSuyas[c * 3 + k]]);
                    materialM.Add(DeGuante);
                    placaM.Add(-1);
                }
                if (piernas is { } botas)
                {
                    // Las piernas del soldado, de la rodilla abajo, para quien no trae.
                    bool Baja(int v) => (nombre[pesos[v].boneIndex0].Contains("Calf") || nombre[pesos[v].boneIndex0].Contains("Foot") || nombre[pesos[v].boneIndex0].Contains("Toe")) && Mathf.Sign(suyos[v].x) == signo;
                    var bajas = Enumerable.Range(0, carasSuyas.Length / 3).Where(c => Baja(carasSuyas[c * 3]) && Baja(carasSuyas[c * 3 + 1]) && Baja(carasSuyas[c * 3 + 2])).ToArray();
                    var suyosB = bajas.SelectMany(c => new[] { carasSuyas[c * 3], carasSuyas[c * 3 + 1], carasSuyas[c * 3 + 2] }).Distinct().ToArray();
                    var (bx0, bx1, by0, by1) = (suyosB.Min(v => fotoSuya[v].x), suyosB.Max(v => fotoSuya[v].x), suyosB.Min(v => fotoSuya[v].y), suyosB.Max(v => fotoSuya[v].y));
                    if (l == 0)
                        DeLasPiernas = new Rect(bx0, by0, bx1 - bx0, by1 - by0);
                    var otro = new Dictionary<int, int>();
                    foreach (var v in suyosB)
                    {
                        otro[v] = puntosM.Count;
                        puntosM.Add(suyos[v]);
                        normalesM.Add(mueve[pesos[v].boneIndex0].MultiplyVector(normalesSuyas[v]).normalized);
                        var u = (fotoSuya[v].x - bx0) / (bx1 - bx0);
                        dibujoM.Add(EnSitio(botas, new Vector2(l == 0 ? u : 1f - u, (fotoSuya[v].y - by0) / (by1 - by0))));
                        finales.Add(pesos[v]);
                    }
                    foreach (var c in bajas)
                    {
                        for (var k = 0; k < 3; k++)
                            puntasM.Add(otro[carasSuyas[c * 3 + k]]);
                        materialM.Add(DeBota);
                        placaM.Add(-1);
                    }
                }
                Dorso(s[lado + "Hand"].position, s[lado + "Finger2"].position, s[lado + "Finger21"].position, s[lado + "Finger22"].position, s[lado + "Finger1"].position - s[lado + "Finger4"].position, Array.IndexOf(nombre, lado + "Hand"));
            }
            // Láminas sobre el dorso de la mano, como las del brazo, pegadas al guante.
            void Dorso(Vector3 muneca, Vector3 nudillo, Vector3 falange, Vector3 punta, Vector3 alLado, int hueso)
            {
                var largo = nudillo - muneca;
                var hacia = largo.normalized;
                var ancho = Vector3.ProjectOnPlane(alLado, hacia).normalized;
                var fuera = Vector3.Cross(hacia, ancho).normalized;
                // Los dedos se cierran hacia la palma: el dorso es el otro lado.
                if (Vector3.Dot(fuera, (punta - falange).normalized - hacia) > 0f)
                    fuera = -fuera;
                var choca = new GameObject("Guante").AddComponent<MeshCollider>();
                choca.sharedMesh = new Mesh { vertices = suyos, triangles = carasSuyas, indexFormat = IndexFormat.UInt32 };
                const int laminas = 4, trozos = 6;
                for (var k = 0; k < laminas; k++)
                {
                    var (empieza, acaba) = (Mathf.Lerp(-0.12f, 0.8f, k / (float)laminas), Mathf.Lerp(-0.12f, 0.8f, (k + 1.35f) / laminas));
                    var primero = puntosM.Count;
                    for (var x = 0; x <= trozos; x++)
                    foreach (var y in new[] { 0, 1, 2 })
                    {
                        var a = x / (float)trozos;
                        var cerca = muneca + largo * Mathf.Lerp(empieza, acaba, y == 0 ? 0f : 1f) + ancho * ((a - 0.5f) * Mathf.Lerp(0.068f, 0.088f, (k + (y == 0 ? 0f : 1f)) / laminas));
                        // El centro acaba en punta y el canto cae hacia el guante.
                        if (y > 0)
                            cerca += hacia * (0.012f * (1f - Mathf.Abs(a - 0.5f) * 2f));
                        var toca = choca.Raycast(new Ray(cerca + fuera * 0.08f, -fuera), out var golpe, 0.14f) ? golpe.point : cerca;
                        var sube = y == 0 ? 0.003f : y == 1 ? 0.0075f : 0.001f;
                        puntosM.Add(toca + fuera * (sube + 0.004f * (1f - Mathf.Pow(2f * a - 1f, 2f))));
                        normalesM.Add((fuera + ancho * ((a - 0.5f) * 1.5f) + (y == 2 ? hacia * 1.5f : Vector3.zero)).normalized);
                        dibujoM.Add(EnSitio(dorso, new Vector2(a, y * 0.5f)));
                        finales.Add(new BoneWeight { boneIndex0 = hueso, weight0 = 1f });
                    }
                    for (var x = 0; x < trozos; x++)
                    foreach (var y in new[] { 0, 1 })
                    {
                        var i = primero + x * 3 + y;
                        // Que la cara buena mire hacia fuera.
                        var derecha = Vector3.Dot(Vector3.Cross(puntosM[i + 1] - puntosM[i], puntosM[i + 4] - puntosM[i]), normalesM[i]) > 0f;
                        puntasM.AddRange(derecha ? new[] { i, i + 1, i + 4, i, i + 4, i + 3 } : new[] { i, i + 4, i + 1, i, i + 3, i + 4 });
                        materialM.AddRange(new[] { DeGuante, DeGuante });
                        placaM.AddRange(new[] { -2, -2 });
                    }
                }
                Object.DestroyImmediate(choca.gameObject);
            }
            (m.puntos, m.normales, m.dibujo, m.puntas, m.material, m.placa) = (puntosM.ToArray(), normalesM.ToArray(), dibujoM.ToArray(), puntasM.ToArray(), materialM.ToArray(), placaM.ToArray());

            var nueva = new Mesh { indexFormat = IndexFormat.UInt32 };
            nueva.vertices = m.puntos;
            nueva.normals = m.normales;
            nueva.uv = m.dibujo;
            nueva.boneWeights = finales.ToArray();
            nueva.bindposes = piel.bones.Select(b => b.worldToLocalMatrix).ToArray();
            nueva.triangles = m.puntas;
            foreach (var otra in suyo.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r != piel))
                Object.DestroyImmediate(otra);
            var (huesos, raiz) = (piel.bones, piel.rootBone);
            Object.DestroyImmediate(piel);
            var cuerpo = new GameObject("Modelado", typeof(SkinnedMeshRenderer)).GetComponent<SkinnedMeshRenderer>();
            cuerpo.transform.SetParent(suyo.transform, true);
            cuerpo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var escala = suyo.transform.lossyScale;
            cuerpo.transform.localScale = new Vector3(1f / escala.x, 1f / escala.y, 1f / escala.z);
            (cuerpo.sharedMesh, cuerpo.bones, cuerpo.rootBone, cuerpo.sharedMaterials) = (nueva, huesos, raiz, new Material[1]);
            return suyo;
        }

        static MeshCollider Choque(Modelado m)
        {
            var malla = new Mesh { indexFormat = IndexFormat.UInt32, vertices = m.puntos, triangles = m.puntas };
            var choque = new GameObject("Choque").AddComponent<MeshCollider>();
            choque.sharedMesh = malla;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            return choque;
        }

        // Direcciones repartidas por igual en media esfera alrededor de Y.
        static Vector3[] MediaEsfera(int cuantas) => Enumerable.Range(0, cuantas).Select(i =>
        {
            var (y, a) = ((i + 0.5f) / cuantas, i * 2.39996f);
            var r = Mathf.Sqrt(1f - y * y);
            return new Vector3(r * Mathf.Cos(a), y, r * Mathf.Sin(a));
        }).ToArray();

        /// <summary>Los triángulos que alguna vez pueden verse: la cara de dentro de cada plancha, no.</summary>
        static List<int> SeVen(Modelado m, MeshCollider choque, Func<int, bool> sirve)
        {
            var hacia = MediaEsfera(36);
            var salida = new List<int>();
            for (var c = 0; c < m.material.Length; c++)
            {
                if (!sirve(m.material[c]))
                    continue;
                var (a, b, d) = (m.puntos[m.puntas[c * 3]], m.puntos[m.puntas[c * 3 + 1]], m.puntos[m.puntas[c * 3 + 2]]);
                var medio = (a + b + d) / 3f;
                var normal = Vector3.Cross(b - a, d - a).normalized;
                var seVe = false;
                // Por detrás solo cuenta si de verdad se sale al aire: el cuerpo está hueco.
                foreach (var (lado, lejos) in new[] { (normal, 0.13f), (-normal, 0.7f) })
                foreach (var sitio in new[] { medio, Vector3.Lerp(medio, a, 0.7f), Vector3.Lerp(medio, b, 0.7f), Vector3.Lerp(medio, d, 0.7f) })
                {
                    if (seVe)
                        break;
                    var giro = Quaternion.FromToRotation(Vector3.up, lado);
                    var libres = 0;
                    foreach (var h in hacia)
                    {
                        if (!choque.Raycast(new Ray(sitio + lado * 0.0004f, giro * h), out _, lejos) && ++libres >= 3)
                            break;
                    }
                    seVe = libres >= 3;
                }
                if (seVe)
                    salida.Add(c);
            }
            return salida;
        }

        /// <summary>De 0, en un rincón, a 1, al aire: cuánto cielo ve cada punto a un palmo.</summary>
        static float[] Rincones(Modelado m, MeshCollider choque)
        {
            var hacia = MediaEsfera(40);
            return m.puntos.Select((p, i) =>
            {
                var giro = Quaternion.FromToRotation(Vector3.up, m.normales[i]);
                var (ve, total) = (0f, 0f);
                foreach (var h in hacia)
                {
                    total += h.y;
                    if (!choque.Raycast(new Ray(p + m.normales[i] * 0.003f, giro * h), out var toca, 0.11f))
                        ve += h.y;
                    else
                        ve += h.y * 0.6f * toca.distance / 0.11f;
                }
                return Mathf.Clamp01(ve / total * 1.25f);
            }).ToArray();
        }

        /// <summary>Rehace hacia dónde mira cada punto: liso donde la superficie sigue, en arista donde dobla más de esos grados.</summary>
        static void Alisar(Modelado m, float grados)
        {
            var caras = Enumerable.Range(0, m.puntas.Length / 3).Select(c => Vector3.Cross(m.puntos[m.puntas[c * 3 + 1]] - m.puntos[m.puntas[c * 3]], m.puntos[m.puntas[c * 3 + 2]] - m.puntos[m.puntas[c * 3]])).ToArray();
            var rectas = caras.Select(n => n.normalized).ToArray();
            var juntas = new Dictionary<Vector3Int, List<int>>();
            for (var i = 0; i < m.puntas.Length; i++)
            {
                var llave = Vector3Int.RoundToInt(m.puntos[m.puntas[i]] * 20000f);
                if (!juntas.TryGetValue(llave, out var lista))
                    juntas[llave] = lista = new List<int>();
                lista.Add(i / 3);
            }
            var limite = Mathf.Cos(grados * Mathf.Deg2Rad);
            var hechos = new Dictionary<(int, Vector3Int), int>();
            var (puntos, normales, dibujo, puntas) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new int[m.puntas.Length]);
            for (var i = 0; i < m.puntas.Length; i++)
            {
                var (v, suya) = (m.puntas[i], rectas[i / 3]);
                var n = Vector3.zero;
                foreach (var c in juntas[Vector3Int.RoundToInt(m.puntos[v] * 20000f)])
                {
                    if (Vector3.Dot(rectas[c], suya) >= limite)
                        n += caras[c];
                }
                n = n.normalized;
                var llave = (v, Vector3Int.RoundToInt(n * 40f));
                if (!hechos.TryGetValue(llave, out var nuevo))
                {
                    nuevo = hechos[llave] = puntos.Count;
                    puntos.Add(m.puntos[v]);
                    normales.Add(n);
                    dibujo.Add(m.dibujo[v]);
                }
                puntas[i] = nuevo;
            }
            (m.puntos, m.normales, m.dibujo, m.puntas) = (puntos.ToArray(), normales.ToArray(), dibujo.ToArray(), puntas);
        }

        // --- Eclipse -----------------------------------------------------------------------------------

        // Dónde queda cada foto en la imagen final: metal, malla, cuero, la capa, los guantes y las láminas del dorso.
        static readonly RectInt DelMetal = new(0, 0, 1024, 1024), DeLaMalla = new(1024, 0, 1024, 512), DelCuero = new(1024, 512, 256, 512), DeLosGuantes = new(1280, 512, 512, 480), DelDorso = new(1280, 992, 512, 32), DeLaCapa = new(1792, 512, 256, 512);
        // Donde lleva el eclipse, en el pecho.
        static readonly Vector3 EnElPecho = new(0f, 1.335f, 0.142f);

        static readonly Color Plata = new(0.72f, 0.77f, 0.88f), Noche = new(0.05f, 0.075f, 0.17f), Corona = new(1f, 0.93f, 0.76f), OroViejo = new(0.72f, 0.5f, 0.22f), Luna = new(0.62f, 0.76f, 1f);

        [MenuItem("LightWars/Preparar legendarios")]
        public static void PrepararLegendarios()
        {
            Directory.CreateDirectory(TallerLegendarios);
            var control = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Destino + "muneco.controller");
            var elegidos = Environment.GetEnvironmentVariable("HACER")?.Split(',');
            if (elegidos == null || elegidos.Contains("eclipse"))
                Eclipse(control);
            // Que el fallo de uno no deje sin hacer a los demás.
            var fallos = new List<string>();
            foreach (var diseno in Disenos().Where(d => elegidos == null || elegidos.Contains(d.clave)))
            {
                try
                {
                    Construir(diseno, control);
                }
                catch (Exception error)
                {
                    fallos.Add(diseno.clave);
                    Debug.LogException(error);
                }
            }
            AssetDatabase.SaveAssets();
            if (fallos.Count > 0)
                Debug.LogError("MIL sin hacer: " + string.Join(", ", fallos));
        }

        static void Eclipse(RuntimeAnimatorController control)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            const string carpeta = Descargas + "eclipse/";
            var m = LeerModelo(carpeta + "caballero.bin");
            var antes = m.puntas.Length / 3;
            var choque = Choque(m);
            // La cara y los ojos no se ven: detrás de la rendija solo hay luz.
            var visibles = SeVen(m, choque, material => material is 0 or 2 or 3);
            // Las manos del modelo se cambian por unos guantes: cada placa que caiga más allá de la muñeca sobra entera.
            var centros = Enumerable.Range(0, antes).GroupBy(c => m.placa[c]).ToDictionary(g => g.Key, g => g.Select(c => m.puntos[m.puntas[c * 3]]).Aggregate((a, b) => a + b) / g.Count());
            visibles = visibles.Where(c => (m.material[c] == 3 ? EnLaMano(m.puntos[m.puntas[c * 3]], Caballero) : EnLaMano(centros[m.placa[c]], Caballero)) < 0.004f).ToList();
            var enElCuerpo = EnElCuerpo(m, visibles, DelMetal.width);
            // Cada material se aligera por su cuenta: la malla de las piernas es sencilla y no debe pagar por las placas.
            var suyo = new int[m.puntos.Length];
            for (var c = 0; c < antes; c++)
            for (var k = 0; k < 3; k++)
                suyo[m.puntas[c * 3 + k]] = c;
            var (quedan, puestos) = (new List<int>(), (Vector3[])m.puntos.Clone());
            foreach (var (cual, tope) in new[] { (0, 10600), (2, 1700), (3, 2700) })
            {
                var mudan = new Vector3[m.puntos.Length];
                var suyas = Aligerador.Reducir(m.puntos, visibles.Where(c => m.material[c] == cual).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).ToArray(), tope, mudan);
                foreach (var i in suyas)
                    puestos[i] = mudan[i];
                quedan.AddRange(suyas);
                Debug.Log($"MIL eclipse, material {cual}: {visibles.Count(c => m.material[c] == cual)} triángulos a la vista, {suyas.Count / 3} quedan");
            }
            m.puntos = puestos;
            (m.material, m.placa) = (Enumerable.Range(0, quedan.Count / 3).Select(c => m.material[suyo[quedan[c * 3]]]).ToArray(), Enumerable.Range(0, quedan.Count / 3).Select(c => m.placa[suyo[quedan[c * 3]]]).ToArray());
            m.puntas = quedan.ToArray();
            Alisar(m, 48f);
            var rincones = Rincones(m, choque);

            var objeto = PonerHuesos(m, Caballero, material => material is 0 or 2, new() { [374] = "Spine2", [375] = "Spine2" }, DeLosGuantes, out var numero, out var deLaFoto, DelDorso);
            var (colores, relieve) = PintarEclipse(carpeta + "textures/", enElCuerpo, deLaFoto);
            var piel = objeto.GetComponentInChildren<SkinnedMeshRenderer>();
            var malla = piel.sharedMesh;
            var sitios = new[] { DelMetal, DelCuero, DelCuero, DeLaMalla, DelCuero };
            var dibujo = malla.uv;
            var esMetal = new float[dibujo.Length];
            var puesto = new bool[dibujo.Length];
            for (var c = 0; c < m.material.Length; c++)
            for (var k = 0; k < 3; k++)
            {
                var v = m.puntas[c * 3 + k];
                if (puesto[v])
                    continue;
                puesto[v] = true;
                esMetal[v] = m.material[c] == 0 ? 1f : 0f;
                if (m.material[c] != DeGuante)
                    dibujo[v] = EnSitio(sitios[m.material[c]], dibujo[v]);
                else if (m.placa[c] == -2)
                    esMetal[v] = 1f;
            }
            var (puntos, normales, uv, pesos, quieto, caras) = (malla.vertices.ToList(), malla.normals.ToList(), dibujo.ToList(), malla.boneWeights.ToList(),
                malla.vertices.Select((p, i) => new Vector4(i < rincones.Length ? rincones[i] : 0.9f, p.x * 9f - p.y * 5f, p.y, esMetal[i])).ToList(), m.puntas.ToList());
            Capa(numero, puntos, normales, uv, pesos, quieto, caras);
            var poses = malla.bindposes;
            malla.Clear();
            malla.SetVertices(puntos);
            malla.SetNormals(normales);
            malla.SetUVs(0, uv);
            malla.SetUVs(1, quieto);
            malla.boneWeights = pesos.ToArray();
            malla.bindposes = poses;
            malla.SetTriangles(caras, 0);
            malla.RecalculateTangents();

            var cuerpo = Unir(objeto, "eclipse");
            var cerca = GuardarLegendaria(SoloLoUsado(cuerpo.malla, cuerpo.malla.triangles.ToList()), "eclipse");
            var sitiosDeLejos = new Vector3[cerca.vertexCount];
            var sencilla = SoloLoUsado(cerca, Aligerador.Reducir(cerca.vertices, cerca.triangles, CarasDeLejos, sitiosDeLejos), sitiosDeLejos);
            var lejos = GuardarLegendaria(sencilla, "eclipse_lejos");
            var ruta = TallerLegendarios + "eclipse.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(Shader.Find("LightWars/Legendario")), ruta);
            material.SetTexture("_Colores", colores);
            material.SetTexture("_Relieve", relieve);
            material.SetColor("_Borde", new Color(0.4f, 0.55f, 1f));
            material.SetColor("_Luz", new Color(1f, 0.83f, 0.55f));
            EditorUtility.SetDirty(material);
            var vestido = Piel(cuerpo, "Piel", cerca, material, SkinQuality.Bone4);
            PonerDePie(cuerpo);
            var adornos = new List<Renderer>();
            AdornosDeEclipse(cuerpo, choque, adornos);
            Object.DestroyImmediate(choque.gameObject);
            Terminar(cuerpo, vestido, lejos, control, null, adornos.ToArray());
            Debug.Log($"MIL eclipse: de {antes} a {cerca.GetIndexCount(0) / 3} triángulos de cerca y {lejos.GetIndexCount(0) / 3} de lejos, {cerca.vertexCount} puntos, {reloj.Elapsed.TotalSeconds:0} s");
        }

        static Vector2 EnSitio(RectInt sitio, Vector2 uv) => new((sitio.x + 1f + Mathf.Clamp01(uv.x) * (sitio.width - 2f)) / AnchoFinal, (sitio.y + 1f + Mathf.Clamp01(uv.y) * (sitio.height - 2f)) / AltoFinal);

        static Mesh GuardarLegendaria(Mesh malla, string nombre)
        {
            malla.name = nombre;
            malla.RecalculateBounds();
            MeshUtility.Optimize(malla);
            MeshUtility.SetMeshCompression(malla, ModelImporterMeshCompression.Medium);
            var ruta = $"{TallerLegendarios}{nombre}.asset";
            AssetDatabase.DeleteAsset(ruta);
            AssetDatabase.CreateAsset(malla, ruta);
            return malla;
        }

        // Hacia dónde sale cada hebra del eclipse de la capa, en grados, y su largo en metros.
        static readonly (float hacia, float largo)[] Hebras = { (12f, 0.03f), (41f, 0.055f), (88f, 0.036f), (113f, 0.022f), (164f, 0.05f), (191f, 0.026f), (233f, 0.062f), (262f, 0.02f), (301f, 0.04f), (337f, 0.024f) };
        const int ColumnasDeCapa = 26;
        static readonly float[] Rotos = Jirones();

        static float[] Jirones()
        {
            var azar = new System.Random(5);
            return Enumerable.Range(0, ColumnasDeCapa + 1).Select(x => (float)azar.NextDouble() * (x % 3 == 0 ? 1f : 0.35f)).ToArray();
        }

        // Más corta hacia el centro de la espalda, con jirones. En metros, a cada parte de su ancho.
        static float LargoDeCapa(float a)
        {
            var x = Mathf.Clamp01(a) * ColumnasDeCapa;
            var i = Mathf.Min((int)x, ColumnasDeCapa - 1);
            return Mathf.Lerp(0.98f, 0.58f, a) - 0.17f * Mathf.Lerp(Rotos[i], Rotos[i + 1], x - i);
        }

        // Media capa rota que cuelga del hombro izquierdo. Arriba va con el pecho y abajo con la cadera; lo que ondea lo dice el dibujo.
        static void Capa(Dictionary<string, int> numero, List<Vector3> puntos, List<Vector3> normales, List<Vector2> uv, List<BoneWeight> pesos, List<Vector4> quieto, List<int> caras)
        {
            const int columnas = ColumnasDeCapa, filas = 20;
            var primero = puntos.Count;
            var sitios = new Vector3[columnas + 1, filas + 1];
            for (var x = 0; x <= columnas; x++)
            {
                var a = x / (float)columnas;
                var largo = LargoDeCapa(a);
                for (var y = 0; y <= filas; y++)
                {
                    var t = y / (float)filas;
                    var ancho = Mathf.Lerp(1f, 1.35f, t);
                    var pliegue = Mathf.Sin(a * 17f + t * 1.6f) * 0.016f * Mathf.SmoothStep(0f, 1f, t * 2f);
                    sitios[x, y] = new Vector3(Mathf.Lerp(-0.235f, 0.1f, a) * ancho, 1.515f - 0.03f * Mathf.Abs(a - 0.4f) - largo * t, -0.165f - 0.05f * Mathf.Sin(t * 1.5f) - 0.05f * t - pliegue - 0.05f * (1f - Mathf.Pow(2f * Mathf.Abs(a - 0.42f), 2f)) * (1f - t));
                }
            }
            for (var x = 0; x <= columnas; x++)
            for (var y = 0; y <= filas; y++)
            {
                var (p, t) = (sitios[x, y], y / (float)filas);
                var alLado = sitios[Mathf.Min(x + 1, columnas), y] - sitios[Mathf.Max(x - 1, 0), y];
                var abajo = sitios[x, Mathf.Min(y + 1, filas)] - sitios[x, Mathf.Max(y - 1, 0)];
                puntos.Add(p);
                normales.Add(Vector3.Cross(abajo, alLado).normalized * (Vector3.Cross(abajo, alLado).z > 0f ? -1f : 1f));
                uv.Add(EnSitio(DeLaCapa, new Vector2(x / (float)columnas, 1f - t * LargoDeCapa(x / (float)columnas))));
                var cadera = Mathf.SmoothStep(0f, 0.75f, (t - 0.25f) / 0.6f);
                pesos.Add(new BoneWeight { boneIndex0 = numero["Spine2"], weight0 = 1f - cadera, boneIndex1 = numero["Pelvis"], weight1 = cadera });
                quieto.Add(new Vector4(1f, p.x * 9f - p.y * 5f, p.y, -0.05f * t * t - 1e-4f));
            }
            for (var x = 0; x < columnas; x++)
            for (var y = 0; y < filas; y++)
            {
                var i = primero + x * (filas + 1) + y;
                caras.AddRange(new[] { i, i + filas + 1, i + filas + 2, i, i + filas + 2, i + 1 });
            }
        }

        static float Ruido(Vector3 p) => (Mathf.PerlinNoise(p.x + 31.7f, p.y + 11.3f) + Mathf.PerlinNoise(p.y + 57.1f, p.z + 23.9f) + Mathf.PerlinNoise(p.z + 71.3f, p.x + 43.1f)) / 3f;

        // Las grietas son los bordes de unos pedazos repartidos al azar. Se abren junto al sol del pecho y en unas pocas zonas más.
        // Devuelve lo encendido y, aparte, lo hondo.
        static (float luz, float hondo) Grieta(Vector3 p)
        {
            const float pedazo = 0.105f;
            var q = p + new Vector3(Ruido(p * 13f) - 0.5f, Ruido(p * 13f + Vector3.one * 9f) - 0.5f, Ruido(p * 13f + Vector3.one * 17f) - 0.5f) * 0.05f;
            var celda = Vector3Int.FloorToInt(q / pedazo);
            static float Azar(Vector3Int c, int n)
            {
                var h = (uint)(c.x * 73856093 ^ c.y * 19349663 ^ c.z * 83492791 ^ n * 2654435);
                h = (h ^ h >> 13) * 1274126177u;
                return ((h ^ h >> 16) & 0xffff) / 65535f;
            }
            Vector3 Centro(Vector3Int c) => (c + new Vector3(Azar(c, 1), Azar(c, 2), Azar(c, 3)) * 0.9f) * pedazo;
            var (cerca, d) = (Vector3.zero, float.MaxValue);
            for (var i = 0; i < 27; i++)
            {
                var s = Centro(celda + new Vector3Int(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1));
                if ((s - q).sqrMagnitude < d)
                    (cerca, d) = (s, (s - q).sqrMagnitude);
            }
            var borde = float.MaxValue;
            for (var i = 0; i < 125; i++)
            {
                var s = Centro(celda + new Vector3Int(i % 5 - 2, i / 5 % 5 - 2, i / 25 - 2));
                if ((s - cerca).sqrMagnitude > 1e-8f)
                    borde = Mathf.Min(borde, Vector3.Dot((s + cerca) / 2f - q, (s - cerca).normalized));
            }
            var alSol = (p - EnElPecho).magnitude;
            var zona = Mathf.Max(Mathf.Exp(-alSol * alSol / 0.036f), 0.85f * Mathf.SmoothStep(0f, 1f, (Ruido(p * 5.5f + Vector3.one * 3f) - 0.555f) / 0.06f));
            // En el yelmo, una sola, que sube desde un lado y no llega a los ojos.
            if (p.y > 1.55f)
                zona *= Mathf.SmoothStep(0f, 1f, (p.x - 0.015f + (p.y - 1.75f) * 0.35f) / 0.03f) * Mathf.SmoothStep(0f, 1f, (Mathf.Abs(p.y - 1.7f) - (p.z > 0.05f ? 0.03f : -0.1f)) / 0.02f);
            var ancho = 0.0052f * zona + 0.006f * Mathf.Exp(-alSol * alSol / 0.006f);
            var nucleo = zona < 0.06f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, (borde - ancho * 0.45f) / (ancho * 0.75f));
            return (Mathf.Clamp01(Mathf.Max(nucleo, 0.5f * zona * Mathf.Exp(-borde / 0.014f))), nucleo);
        }

        // Dónde cae en el cuerpo cada punto de la foto del metal. La cuarta cifra dice si cae en alguna parte.
        static Vector4[] EnElCuerpo(Modelado m, List<int> caras, int lado)
        {
            var sitios = new Vector4[lado * lado];
            // Los remaches y los ribetes no se agrietan.
            var tamano = caras.GroupBy(c => m.placa[c]).ToDictionary(g => g.Key, g => g.Sum(c => Vector3.Cross(m.puntos[m.puntas[c * 3 + 1]] - m.puntos[m.puntas[c * 3]], m.puntos[m.puntas[c * 3 + 2]] - m.puntos[m.puntas[c * 3]]).magnitude / 2f));
            foreach (var c in caras.Where(c => m.material[c] == 0 && tamano[m.placa[c]] > 0.006f))
            {
                var (a, b, d) = (m.dibujo[m.puntas[c * 3]] * lado, m.dibujo[m.puntas[c * 3 + 1]] * lado, m.dibujo[m.puntas[c * 3 + 2]] * lado);
                var area = (b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x);
                // En las tiras finísimas la grieta saldría a puntos.
                if (Mathf.Abs(area) < 3f * Mathf.Max((b - a).magnitude, Mathf.Max((d - b).magnitude, (a - d).magnitude)))
                    continue;
                var (x0, x1) = (Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, d.x))) - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, d.x))) + 1);
                var (y0, y1) = (Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, d.y))) - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, d.y))) + 1);
                var margen = 1.2f * Mathf.Max((b - a).magnitude, Mathf.Max((d - b).magnitude, (a - d).magnitude)) / Mathf.Abs(area);
                for (var y = Mathf.Max(y0, 0); y <= Mathf.Min(y1, lado - 1); y++)
                for (var x = Mathf.Max(x0, 0); x <= Mathf.Min(x1, lado - 1); x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var w1 = ((p.x - a.x) * (d.y - a.y) - (p.y - a.y) * (d.x - a.x)) / area;
                    var w2 = ((b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x)) / area;
                    var dentro = Mathf.Min(1f - w1 - w2, Mathf.Min(w1, w2));
                    var n = y * lado + x;
                    // Se sale un poco del borde, para que al verse de lejos no asome otra cosa por la costura.
                    if (dentro < -margen || dentro < 0f && sitios[n].w > 0f)
                        continue;
                    Vector4 s = m.puntos[m.puntas[c * 3]] * (1f - w1 - w2) + m.puntos[m.puntas[c * 3 + 1]] * w1 + m.puntos[m.puntas[c * 3 + 2]] * w2;
                    s.w = dentro < 0f ? 0.5f : 1f;
                    if (s.w >= sitios[n].w)
                        sitios[n] = s;
                }
            }
            return sitios;
        }

        static (Texture2D colores, Texture2D relieve) PintarEclipse(string carpeta, Vector4[] enElCuerpo, Rect deLaFoto)
        {
            var (colores, relieve) = (new Color[AnchoFinal * AltoFinal], new Color[AnchoFinal * AltoFinal]);
            Array.Fill(relieve, new Color(0.5f, 0.5f, 0.2f, 0f));
            var esmalte = new Tonos(0x040508, 0x0b0d15, 0x171b29, 0x2c3448, 0xa3afc6);
            var tela = new Tonos(0x04050a, 0x121826, 0x3f4c68);
            var cuero = new Tonos(0x0a0909, 0x3a3432, 0x8a7d76);
            foreach (var (foto, sitio, tonos, tine, metal) in new[] { ("Metal", DelMetal, esmalte, 0f, 1f), ("ChainMail", DeLaMalla, tela, 0f, 0.35f), ("Leather", DelCuero, cuero, 0.85f, 0f) })
            {
                var color = Leer(carpeta + foto + "_baseColor.jpeg");
                var normal = Leer(carpeta + foto + "_normal.png");
                var aspero = Leer(carpeta + foto + "_metallicRoughness.png");
                float Gris(Color32 c) => (0.3f * c.r + 0.59f * c.g + 0.11f * c.b) / 255f;
                // De lo más oscuro a lo más claro de cada foto, sin contar las esquinas vacías.
                var orden = Enumerable.Range(0, 40000).Select(i => Gris(color.pixeles[(int)((long)i * 7919 * 13 % color.pixeles.Length)])).Where(g => g > 0.02f).OrderBy(g => g).ToArray();
                var (bajo, alto) = (orden[orden.Length / 25], orden[orden.Length * 49 / 50]);
                Parallel.For(0, sitio.height, y =>
                {
                    for (var x = 0; x < sitio.width; x++)
                    {
                        var n = (sitio.y + y) * AnchoFinal + sitio.x + x;
                        var g = Media(sitio, color, x, y, i => new Color(Gris(color.pixeles[i]), 0f, 0f)).r;
                        var r = Media(sitio, normal, x, y, i => new Color(normal.pixeles[i].r / 255f, normal.pixeles[i].g / 255f, 0f));
                        var a = Media(sitio, aspero, x, y, i => new Color(aspero.pixeles[i].g / 255f, 0f, 0f)).r;
                        // Lo gastado, que es lo claro y lo áspero, deja ver la plata de debajo.
                        var c = tonos.De(Mathf.Pow(Mathf.InverseLerp(bajo, alto, g), metal == 1f ? 1.7f : 1.25f));
                        colores[n] = new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b), tine);
                        relieve[n] = new Color(r.r, r.g, Mathf.Clamp01(1f - a), metal);
                    }
                });
            }
            // Los guantes del soldado, en cuero negro azulado, y las láminas del dorso: oscuras, con el filo gastado y una luz en la junta.
            var guante = new Tonos(0x060709, 0x171a21, 0x4c5361);
            var militar = DeLosGuantesDe;
            Foto Trozo(string que, Rect de)
            {
                var foto = Leer(Ruta($"{Fotos}{militar.modelo}/{militar.prefijo}_", "body", que));
                var (x0, y0, an, al) = ((int)(de.x * foto.ancho), (int)(de.y * foto.alto), (int)(de.width * foto.ancho), (int)(de.height * foto.alto));
                return new Foto { ancho = an, alto = al, pixeles = Enumerable.Range(0, an * al).Select(i => foto.pixeles[Mathf.Clamp(y0 + i / an, 0, foto.alto - 1) * foto.ancho + Mathf.Clamp(x0 + i % an, 0, foto.ancho - 1)]).ToArray() };
            }
            {
                var (sitio, color, normal, brilla) = (DeLosGuantes, Trozo("color", deLaFoto), Trozo("normal", deLaFoto), Trozo("specular", deLaFoto));
                for (var y = 0; y < sitio.height; y++)
                for (var x = 0; x < sitio.width; x++)
                {
                    var n = (sitio.y + y) * AnchoFinal + sitio.x + x;
                    var g = Media(sitio, color, x, y, i => new Color((0.3f * color.pixeles[i].r + 0.59f * color.pixeles[i].g + 0.11f * color.pixeles[i].b) / 255f, 0f, 0f)).r;
                    var r = Media(sitio, normal, x, y, i => new Color(normal.pixeles[i].r / 255f, normal.pixeles[i].g / 255f, 0f));
                    var c = guante.De(Mathf.InverseLerp(0.05f, 0.6f, g)).gamma;
                    colores[n] = new Color(c.r, c.g, c.b, 0f);
                    relieve[n] = new Color(r.r, r.g, 0.2f + 0.6f * Media(sitio, brilla, x, y, i => new Color(brilla.pixeles[i].g / 255f, 0f, 0f)).r, 0f);
                }
            }
            for (var y = 0; y < DelDorso.height; y++)
            for (var x = 0; x < DelDorso.width; x++)
            {
                var (n, v) = ((DelDorso.y + y) * AnchoFinal + DelDorso.x + x, y / (float)DelDorso.height);
                var filo = Mathf.Exp(-Mathf.Pow((v - 0.5f) / 0.05f, 2f)) * (0.55f + 0.45f * Mathf.PerlinNoise(x * 0.11f, 3f));
                var c = Color.Lerp(new Color(0.075f, 0.085f, 0.12f), new Color(0.66f, 0.71f, 0.8f), filo);
                colores[n] = new Color(c.r, c.g, c.b, v > 0.8f ? 0.55f : 0f);
                relieve[n] = new Color(0.5f, 0.5f, 0.72f, 1f);
            }

            var lado = DelMetal.width;
            var grietas = new (float luz, float hondo)[lado * lado];
            Parallel.For(0, lado, y =>
            {
                for (var n = y * lado; n < (y + 1) * lado; n++)
                {
                    if (enElCuerpo[n].w > 0f)
                        grietas[n] = Grieta(enElCuerpo[n]);
                }
            });
            Parallel.For(1, lado - 1, y =>
            {
                for (var x = 1; x < lado - 1; x++)
                {
                    var (n, sitio) = (y * lado + x, (DelMetal.y + y) * AnchoFinal + DelMetal.x + x);
                    if (enElCuerpo[n].w <= 0f)
                        continue;
                    // El borde de la grieta queda quemado y hundido.
                    var c = colores[sitio] * Mathf.Lerp(1f, 0.25f, Mathf.Clamp01(grietas[n].luz * 1.6f));
                    colores[sitio] = new Color(c.r, c.g, c.b, grietas[n].luz);
                    var (dx, dy) = (grietas[n + 1].hondo - grietas[n - 1].hondo, grietas[n + lado].hondo - grietas[n - lado].hondo);
                    relieve[sitio].r = Mathf.Clamp01(relieve[sitio].r + dx * 0.35f);
                    relieve[sitio].g = Mathf.Clamp01(relieve[sitio].g + dy * 0.35f);
                }
            });
            Parallel.For(0, DeLaCapa.height, y =>
            {
                for (var x = 0; x < DeLaCapa.width; x++)
                {
                    var (u, v) = (x / (float)DeLaCapa.width, y / (float)DeLaCapa.height);
                    var trama = 0.9f + 0.2f * Mathf.PerlinNoise(x * 0.9f, y * 0.13f);
                    var mancha = Mathf.PerlinNoise(u * 7f + 3f, v * 9f + 1f) * 0.6f + Mathf.PerlinNoise(u * 23f, v * 31f) * 0.4f;
                    // Casi negra, con el eclipse bordado en plata. Los jirones de abajo todavía arden.
                    var alBorde = LargoDeCapa(u) - (1f - v);
                    var quemado = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.36f, alBorde + (mancha - 0.5f) * 0.28f));
                    var c = Color.Lerp(new Color(0.03f, 0.028f, 0.035f), new Color(0.125f, 0.135f, 0.2f), quemado) * (trama * (0.7f + 0.5f * mancha));
                    var (ex, ey) = ((u - 0.45f) * 0.38f, v - 0.7f);
                    var (er, ea) = (Mathf.Sqrt(ex * ex + ey * ey), Mathf.Atan2(ey, ex) * Mathf.Rad2Deg);
                    // La luna casi tapa el sol: queda un filo que engorda hacia un lado, un destello en él y unas hebras de luz.
                    var bordado = er < 0.08f && new Vector2(ex - 0.0075f, ey + 0.0075f).magnitude > 0.0695f ? 1f : 0f;
                    var (dx, dy) = (Mathf.Abs(ex + 0.053f), Mathf.Abs(ey - 0.053f));
                    if (Mathf.Pow(Mathf.Sqrt(dx) + Mathf.Sqrt(dy), 2f) < 0.05f)
                        bordado = 1f;
                    foreach (var (hacia, largoHebra) in Hebras)
                    {
                        if (er > 0.086f && Mathf.Abs(Mathf.DeltaAngle(ea, hacia)) * Mathf.Deg2Rad * er < 0.0026f * (1f - (er - 0.086f) / largoHebra))
                            bordado = 1f;
                    }
                    var cenefa = Mathf.Max(bordado * (0.6f + 0.4f * mancha), u > 0.045f && u < 0.075f || u > 0.085f && u < 0.092f ? quemado : 0f);
                    c = Color.Lerp(c, new Color(0.62f, 0.67f, 0.78f), cenefa * 0.8f);
                    var brasa = Mathf.Clamp01(1f - alBorde / (0.01f + 0.045f * mancha * mancha));
                    var arde = Mathf.Max(brasa, 0.45f * Mathf.Exp(-Mathf.Max(alBorde, 0f) / 0.045f) * mancha);
                    var n = (DeLaCapa.y + y) * AnchoFinal + DeLaCapa.x + x;
                    colores[n] = new Color(c.r, c.g, c.b, arde);
                    relieve[n] = new Color(0.5f + 0.06f * (Mathf.PerlinNoise(x * 0.9f, y * 0.13f) - 0.5f), 0.5f, 0.12f + 0.4f * cenefa, cenefa);
                }
            });
            return (ImagenLegendaria("eclipse_colores", colores, true), ImagenLegendaria("eclipse_relieve", relieve, false));
        }

        static Texture2D ImagenLegendaria(string nombre, Color[] pixeles, bool esColor)
        {
            var imagen = new Texture2D(AnchoFinal, AltoFinal, TextureFormat.RGBA32, false);
            imagen.SetPixels(pixeles);
            var ruta = $"{TallerLegendarios}{nombre}.png";
            File.WriteAllBytes(ruta, imagen.EncodeToPNG());
            Object.DestroyImmediate(imagen);
            AssetDatabase.ImportAsset(ruta);
            var i = (TextureImporter)AssetImporter.GetAtPath(ruta);
            (i.sRGBTexture, i.alphaIsTransparency, i.wrapMode, i.mipmapEnabled, i.maxTextureSize) = (esColor, false, TextureWrapMode.Clamp, true, AnchoFinal);
            i.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = esColor ? AnchoFinal : AnchoFinal / 2, format = esColor ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6 });
            i.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        // Un pedazo de armadura arrancado: oscuro por las caras y encendido por donde se rompió.
        static void Esquirla(PrepararRelieves.Pieza p, Vector3 medio, Quaternion giro, float radio, System.Random azar)
        {
            var lados = 4 + azar.Next(2);
            var fuera = Enumerable.Range(0, lados).Select(k => giro * (Quaternion.Euler(0f, 0f, 360f * (k + 0.55f * (float)azar.NextDouble()) / lados) * Vector3.up * (radio * (0.55f + 0.6f * (float)azar.NextDouble())))).ToArray();
            var grueso = giro * Vector3.forward * (radio * 0.13f);
            for (var k = 0; k < lados; k++)
            {
                var (a, b) = (fuera[k], fuera[(k + 1) % lados]);
                p.De(new Color(0.06f, 0.07f, 0.1f), 1f, 0.9f);
                p.Cara(medio + grueso * 1.6f, medio + a + grueso, medio + b + grueso, medio + b + grueso);
                p.Cara(medio - grueso * 1.6f, medio + b - grueso, medio + a - grueso, medio + a - grueso);
                p.De(Corona, 0f, 0.5f, 1f);
                p.Cara(medio + a - grueso, medio + b - grueso, medio + b + grueso, medio + a + grueso);
            }
        }

        // Lo que flota a su alrededor. Se diseña sobre el modelo quieto y se cuelga del hueso que le toca.
        static void AdornosDeEclipse(Cuerpo cuerpo, MeshCollider choque, List<Renderer> adornos)
        {
            var (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
            var azar = new System.Random(11);
            // El eclipse del pecho: una bola sin brillo hundida en el peto, su corona y unas hebras de luz, pegadas al metal.
            var recto = new Vector3(0f, 0.3f, 1f).normalized;
            var arriba = Vector3.Cross(Vector3.right, recto) * -1f;
            Vector3 Pegar(float angulo, float r)
            {
                var sitio = EnElPecho + (Vector3.right * Mathf.Sin(angulo) + arriba * Mathf.Cos(angulo)) * r;
                return choque.Raycast(new Ray(sitio + recto * 0.1f, -recto), out var toca, 0.16f) ? toca.point : sitio;
            }
            p.De(new Color(0.002f, 0.002f, 0.004f), 0f, 0f);
            p.Bola(EnElPecho - recto * 0.019f, 0.047f, 18);
            p.De(Corona, 0f, 0.5f, 1f);
            var vuelta = Enumerable.Range(0, 29).Select(k => Pegar(2f * Mathf.PI * k / 28f, 0.046f) + recto * 0.003f).ToArray();
            p.Varilla(vuelta, _ => 0.0032f, 5);
            for (var k = 0; k < 11; k++)
            {
                var a = 2f * Mathf.PI * (k + 0.75f * (float)azar.NextDouble()) / 11f;
                var largo = 0.014f + 0.05f * Mathf.Pow((float)azar.NextDouble(), 1.6f);
                Vector3 En(float r, float lado) => Pegar(a + lado / r, r) + recto * 0.0015f;
                var grueso = 0.0028f;
                p.Plancha(new[] { En(0.053f, -grueso), En(0.053f + largo * 0.5f, -grueso * 0.6f), En(0.053f + largo, -0.0004f) },
                    new[] { En(0.053f, grueso), En(0.053f + largo * 0.5f, grueso * 0.6f), En(0.053f + largo, 0.0004f) }, recto, 0.003f, 0.001f);
            }
            luces.Halo(EnElPecho + recto * 0.008f, 0.17f, Corona, 0.5f, 0f);

            // La corona de detrás está hueca: es el yelmo, oscuro, el que tapa la luz.
            var centro = new Vector3(0f, 1.7f, -0.235f);
            p.De(Corona, 0f, 0.5f, 1f);
            p.Aro(centro, Vector3.forward, 0.152f, 0.005f, 0.007f, 52);
            p.Gira(centro, Vector3.forward, 1.6f);
            luces.Gira(centro, Vector3.forward, 1.6f);
            for (var k = 0; k < 28; k++)
            {
                var giro = Quaternion.Euler(0f, 0f, 360f * k / 28f + (float)azar.NextDouble() * 6f);
                var largo = k % 7 == 0 ? 0.09f : k % 2 == 0 ? 0.038f : 0.02f;
                Vector3 En(float r, float ancho) => centro + giro * new Vector3(ancho, r, 0f);
                p.De(k % 7 == 0 ? Corona : Color.Lerp(Corona, Plata, 0.4f), 0f, 0.5f, k % 7 == 0 ? 1f : 0.75f);
                var grueso = k % 7 == 0 ? 0.0065f : 0.004f;
                foreach (var cual in new[] { -1f, 1f })
                    p.Plancha(new[] { En(0.153f, -grueso), En(0.153f + largo * 0.4f, -grueso * 0.55f), En(0.153f + largo, -0.0003f) },
                        new[] { En(0.153f, grueso), En(0.153f + largo * 0.4f, grueso * 0.55f), En(0.153f + largo, 0.0003f) }, Vector3.forward * cual, 0.0026f, 0.001f);
            }
            // El aro de fuera está partido en tres y gira al revés, con dos lunas.
            p.Gira(centro, Vector3.forward, -2.6f);
            luces.Gira(centro, Vector3.forward, -2.6f);
            foreach (var (desde, hasta) in new[] { (0.02f, 0.4f), (0.45f, 0.66f), (0.71f, 0.94f) })
            {
                p.De(new Color(0.07f, 0.08f, 0.12f), 1f, 0.92f);
                p.Aro(centro, Vector3.forward, 0.268f, 0.018f, 0.013f, Mathf.CeilToInt((hasta - desde) * 60f), 0, 0f, desde, hasta);
                p.De(Plata, 1f, 0.9f);
                p.Aro(centro, Vector3.forward, 0.2785f, 0.004f, 0.016f, Mathf.CeilToInt((hasta - desde) * 60f), 3, 0.004f, desde, hasta);
                p.De(Luna, 0f, 0.6f, 0.9f);
                p.Aro(centro, Vector3.forward, 0.2577f, 0.0025f, 0.015f, Mathf.CeilToInt((hasta - desde) * 60f), 0, 0f, desde, hasta);
            }
            foreach (var (angulo, radio, color) in new[] { (155f, 0.021f, new Color(0.8f, 0.82f, 0.88f)), (-112f, 0.013f, new Color(0.55f, 0.62f, 0.8f)) })
            {
                var sitio = centro + Quaternion.Euler(0f, 0f, angulo) * Vector3.up * 0.268f;
                p.De(Color.white, 0f, 0.55f, 0.12f);
                p.Bola(sitio, radio, 14, t => Color.Lerp(color, color * 0.55f, Mathf.PerlinNoise(t * 9f, radio * 70f)));
                luces.Halo(sitio, radio * 3f, Luna, 0.4f);
            }
            luces.Quieta();
            // Por detrás del yelmo se mire desde donde se mire: siempre lo tapa él.
            luces.Halo(centro, 0.42f, Corona, 0.42f, -0.8f);
            // Pedazos arrancados que flotan detrás del hombro sin capa y entre los jirones.
            foreach (var (sitio, radio) in new[] { (new Vector3(0.27f, 1.62f, -0.16f), 0.034f), (new Vector3(0.36f, 1.55f, -0.12f), 0.022f), (new Vector3(0.33f, 1.7f, -0.2f), 0.017f), (new Vector3(0.24f, 1.36f, -0.27f), 0.03f),
                (new Vector3(0.3f, 1.2f, -0.24f), 0.019f), (new Vector3(-0.35f, 1.6f, -0.17f), 0.02f), (new Vector3(-0.29f, 1.68f, -0.22f), 0.013f), (new Vector3(0.17f, 1.1f, -0.29f), 0.015f) })
            {
                p.Gira(sitio, EjeAlAzar(azar), 3f + 4f * (float)azar.NextDouble());
                Esquirla(p, sitio, Quaternion.Euler((float)azar.NextDouble() * 70f - 35f, (float)azar.NextDouble() * 90f - 45f, 0f), radio * 1.65f, azar);
                luces.Halo(sitio, radio * 2.6f, Corona, 0.2f, 0f);
            }
            Colgar(cuerpo, "Chest", p, luces, "eclipse_corona", adornos);

            // Los ojos, detrás de la rendija del yelmo.
            (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
            foreach (var lado in new[] { -1f, 1f })
            {
                var ojo = new Vector3(lado * 0.034f, 1.7f, 0.118f);
                p.De(Corona, 0f, 0.5f, 1f);
                p.Plancha(new[] { ojo + new Vector3(-0.017f, 0.002f, 0f), ojo + new Vector3(0f, 0.0055f, 0.003f), ojo + new Vector3(0.017f, 0.002f, 0f) },
                    new[] { ojo + new Vector3(-0.017f, -0.002f, 0f), ojo + new Vector3(0f, -0.0055f, 0.003f), ojo + new Vector3(0.017f, -0.002f, 0f) }, Vector3.forward, 0.002f, 0.0005f);
                luces.Halo(ojo + Vector3.forward * 0.02f, 0.05f, Corona, 0.6f, 0.3f);
            }
            Colgar(cuerpo, "Head", p, luces, "eclipse_ojos", adornos);
        }

        // El mismo aspecto de los relieves de las armas, sin dibujo.
        static Material DeAdorno()
        {
            const string ruta = TallerLegendarios + "adorno.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(Shader.Find("LightWars/Relieve")), ruta);
            return material;
        }

        static Vector3 EjeAlAzar(System.Random azar) => new Vector3((float)azar.NextDouble() - 0.5f, (float)azar.NextDouble() + 0.2f, (float)azar.NextDouble() - 0.5f).normalized;

        static void Colgar(Cuerpo cuerpo, string hueso, PrepararRelieves.Pieza piezas, PrepararRelieves.Pieza luces, string nombre, List<Renderer> adornos)
        {
            var padre = cuerpo.porNombre[hueso];
            // Del modelo quieto al hueso: el mismo camino que siguen los puntos de su piel.
            var m = cuerpo.malla.bindposes[Array.IndexOf(cuerpo.huesos, padre)];
            foreach (var (pieza, material, cual) in new[] { (piezas, "relieve", ""), (luces, "halo", "_luces") })
            {
                var objeto = new GameObject(nombre + cual, typeof(MeshFilter), typeof(MeshRenderer));
                objeto.transform.SetParent(padre, false);
                objeto.transform.SetLocalPositionAndRotation(m.GetPosition(), m.rotation);
                objeto.transform.localScale = m.lossyScale;
                Debug.Log($"MIL adorno {nombre}{cual}: {pieza.Puntos} puntos");
                objeto.GetComponent<MeshFilter>().sharedMesh = GuardarLegendaria(pieza.Malla(nombre + cual), nombre + cual);
                var pintor = objeto.GetComponent<MeshRenderer>();
                pintor.sharedMaterial = material == "relieve" ? DeAdorno() : AssetDatabase.LoadAssetAtPath<Material>($"Assets/Resources/Camuflajes/Relieve/{material}.mat");
                (pintor.shadowCastingMode, pintor.receiveShadows) = (ShadowCastingMode.Off, false);
                (pintor.lightProbeUsage, pintor.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
                adornos.Add(pintor);
            }
        }

        public static void LegendariosSolos()
        {
            PrepararLegendarios();
            Retratos();
        }

        public static void LegendariosYRetratos()
        {
            PrepararRelieves.Preparar();
            PrepararLegendarios();
            Retratos();
            PrepararRelieves.Fotos();
        }
    }
}
