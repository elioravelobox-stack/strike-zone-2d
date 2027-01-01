using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Mapas;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    // Cálculo de la luz y guardado del mapa.
    public sealed partial class Obra
    {
        /// <summary>Con true, Terminar rehace solo aquello con lo que se choca. Sirve mientras lo que se ve siga igual.</summary>
        public static bool soloChoques;

        [MenuItem("LightWars/Mapas/Rehacer los choques")]
        public static void RehacerChoques()
        {
            soloChoques = true;
            try
            {
                Templo.Construir();
                Puerto.Construir();
                Desierto.Construir();
                Nevado.Construir();
            }
            finally
            {
                soloChoques = false;
            }
        }

        // Cambia los choques del mapa ya guardado, sin volver a calcular la luz.
        void Rechocar(string clave)
        {
            var (ruta, archivo) = ($"Assets/Resources/Mapas/{clave}.prefab", $"{TexturasMapa.Destino}{clave}.asset");
            var raiz = PrefabUtility.LoadPrefabContents(ruta);
            try
            {
                var adornos = extras.Select(e => e.malla.name).ToHashSet();
                var dibujadas = raiz.GetComponentsInChildren<MeshFilter>(true).Select(m => m.sharedMesh).ToArray();
                var antes = dibujadas.Where(m => !adornos.Contains(m.name)).Sum(m => m.triangles.Length / 3);
                var ahora = caras.Sum(c => c.nu * c.nv * (c.EsTriangulo ? 1 : 2)) + libres.Sum(l => l.triangulos.Length / 3);
                if (antes != ahora)
                    throw new InvalidOperationException($"{clave} no se ve igual que el guardado ({antes} triángulos y ahora {ahora}): hay que construirlo entero.");
                foreach (var hijo in raiz.transform.Cast<Transform>().Where(h => h.name is "Choques" or "Limites" or "Vista").ToArray())
                    Object.DestroyImmediate(hijo.gameObject);
                foreach (var vieja in AssetDatabase.LoadAllAssetsAtPath(archivo).OfType<Mesh>().Except(dibujadas).ToArray())
                {
                    AssetDatabase.RemoveObjectFromAsset(vieja);
                    Object.DestroyImmediate(vieja, true);
                }
                Chocar(raiz.transform, malla =>
                {
                    MeshUtility.SetMeshCompression(malla, ModelImporterMeshCompression.Low);
                    AssetDatabase.AddObjectToAsset(malla, archivo);
                });
                PrefabUtility.SaveAsPrefabAsset(raiz, ruta);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(raiz);
            }
        }

        /// <summary>Lo que se ve menos las hojas, el agua y el fuego, en una sola malla: donde pegan las balas.</summary>
        Mesh LoQueSeVe()
        {
            var (puntos, numeros, triangulos) = (new List<Vector3>(), new Dictionary<Vector3Int, int>(), new List<int>());
            // Los puntos repetidos se guardan una vez.
            int Numero(Vector3 p)
            {
                var sitio = Vector3Int.RoundToInt(p * 2000f);
                if (numeros.TryGetValue(sitio, out var n))
                    return n;
                puntos.Add(p);
                return numeros[sitio] = puntos.Count - 1;
            }
            void Triangulo(Vector3 a, Vector3 b, Vector3 c)
            {
                var (i, j, k) = (Numero(a), Numero(b), Numero(c));
                if (i != j && j != k && i != k)
                    triangulos.AddRange(new[] { i, j, k });
            }
            foreach (var cara in caras)
            {
                // Una cara lisa no necesita las divisiones con que se dibuja.
                var lisa = cara.relieve == null && Mathf.Abs(Vector3.Dot(Vector3.Cross(cara.esquinas[1] - cara.esquinas[0], cara.esquinas[3] - cara.esquinas[0]).normalized,
                    cara.esquinas[2] - cara.esquinas[0])) < 0.0005f;
                var (nu, nv) = lisa ? (1, 1) : (cara.nu, cara.nv);
                for (var j = 0; j < nv; j++)
                for (var i = 0; i < nu; i++)
                {
                    Vector3 P(int x, int y) => cara.Punto(x / (float)nu, y / (float)nv);
                    if (!cara.EsTriangulo)
                        Triangulo(P(i, j), P(i, j + 1), P(i + 1, j + 1));
                    Triangulo(P(i, j), P(i + 1, j + 1), P(i + 1, j));
                }
            }
            foreach (var libre in libres.Where(l => !l.esHoja))
                for (var t = 0; t < libre.triangulos.Length; t += 3)
                    Triangulo(libre.puntos[libre.triangulos[t]], libre.puntos[libre.triangulos[t + 1]], libre.puntos[libre.triangulos[t + 2]]);
            var malla = new Mesh { name = "vista", indexFormat = puntos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            malla.SetVertices(puntos);
            malla.SetTriangles(triangulos, 0);
            return malla;
        }

        /// <summary>Calcula la luz y guarda el mapa en Assets/Resources/Mapas/, listo para el juego.</summary>
        /// <param name="calidad">Menos de 1 calcula con menos rayos, para probar más rápido.</param>
        public void Terminar(string clave, Func<Mapa> hacerPlantilla, float calidad = 1f)
        {
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            var cerca = Cercanos();
            Podar(cerca);
            if (soloChoques)
            {
                Rechocar(clave);
                return;
            }
            RepartirLuz();
            var bulto = Levantar();
            Physics.SyncTransforms();

            var (puntos, normales) = Muestras();
            var (directa, resto) = Iluminar(puntos, normales, Mathf.Max(6, Mathf.RoundToInt(RayosDeCielo * calidad)));
            Object.DestroyImmediate(bulto);
            Debug.Log($"MAPA {clave}: {caras.Count} caras, {libres.Count} formas, {puntos.Length} puntos de luz, {reloj.Elapsed.TotalSeconds:0} s");

            var luces = GuardarLuz(clave, cerca, puntos, normales, directa, resto);
            // Aquí, porque calcular la luz abre una escena nueva y borra lo que hubiera.
            Guardar(clave, hacerPlantilla(), luces, puntos, normales, directa, resto);
            Debug.Log($"MAPA {clave} listo en {reloj.Elapsed.TotalSeconds:0} s");
        }

        // Las caras tapadas por otras piedras, o que miran hacia fuera de la muralla, no las ve nadie.
        void Podar(List<Bloqueo>[,] cerca)
        {
            var antes = caras.Count;
            var sobra = new bool[antes];
            Parallel.For(0, antes, c =>
            {
                var cara = caras[c];
                if (cara.relieve != null || cara.capa != null)
                    return;
                var visible = false;
                // Repartidos sin cuadrícula: unas vigas en fila podrían taparlos todos y se perdería un techo entero.
                for (var i = 0; i < 40 && !visible; i++)
                {
                    var (s, t) = (0.02f + 0.96f * Mathf.Repeat(0.31f + i * 0.7548777f, 1f), 0.02f + 0.96f * Mathf.Repeat(0.17f + i * 0.5698403f, 1f));
                    var (p, n) = (cara.Punto(s, t), cara.Normal(s, t));
                    var fuera = Mathf.Abs(p.x) > limite && p.x * n.x > 0f && Mathf.Abs(n.x) > 0.5f || Mathf.Abs(p.z) > limite && p.z * n.z > 0f && Mathf.Abs(n.z) > 0.5f;
                    visible = !fuera && !Enterrado(p + n * 0.012f, cerca);
                }
                sobra[c] = !visible;
            });
            var numero = 0;
            caras.RemoveAll(_ => sobra[numero++]);
            Debug.Log($"MAPA quitadas {antes - caras.Count} caras que no se ven de {antes}");
        }

        List<Bloqueo>[,] Cercanos()
        {
            var cerca = new List<Bloqueo>[Celdas, Celdas];
            foreach (var s in solidos)
            {
                var radio = s.medio.magnitude;
                for (var i = Celda(s.centro.x - radio); i <= Celda(s.centro.x + radio); i++)
                for (var j = Celda(s.centro.z - radio); j <= Celda(s.centro.z + radio); j++)
                    (cerca[i, j] ??= new List<Bloqueo>()).Add(s);
            }
            return cerca;
        }

        // --- Sitio de cada cara en la imagen de luz --------------------------------

        // Con todo el detalle que quepa.
        void RepartirLuz()
        {
            var detalle = PuntosPorMetro;
            while (!Cabe(detalle, out var filas))
                detalle *= Mathf.Clamp(Mathf.Sqrt(LadoDeLuz / (float)filas), 0.9f, 0.995f);
            Debug.Log($"MAPA luz: {detalle:0.0} puntos por metro");
        }

        bool Cabe(float detalle, out int filas)
        {
            foreach (var cara in caras)
            {
                var ancho = Mathf.Max(Vector3.Distance(cara.esquinas[0], cara.esquinas[1]), Vector3.Distance(cara.esquinas[3], cara.esquinas[2]));
                var alto = Mathf.Max(Vector3.Distance(cara.esquinas[0], cara.esquinas[3]), Vector3.Distance(cara.esquinas[1], cara.esquinas[2]));
                cara.sitio = new RectInt(0, 0, Mathf.Clamp(Mathf.CeilToInt(ancho * detalle) + 1, 2, 1250), Mathf.Clamp(Mathf.CeilToInt(alto * detalle) + 1, 2, 1250));
            }
            var orden = caras.OrderByDescending(c => c.sitio.height).ToArray();
            var puestas = 0;
            // La esquina de abajo queda libre.
            filas = Llenar(new RectInt(0, 0, LadoDeLuz, int.MaxValue / 2), 4);
            return filas <= LadoDeLuz;

            // Por filas, de la más alta a la más baja. Si lo que sigue es mucho más bajo, lo que queda de la fila se llena con filas más pequeñas.
            int Llenar(RectInt hueco, int margen)
            {
                var y = 0;
                while (puestas < orden.Length)
                {
                    var alto = orden[puestas].sitio.height + 2;
                    var (x, antes) = (y == 0 ? margen : 0, puestas);
                    if (y + alto > hueco.height)
                        break;
                    while (puestas < orden.Length && x + orden[puestas].sitio.width + 2 <= hueco.width)
                    {
                        var sitio = orden[puestas].sitio;
                        if (sitio.height + 2 < alto * 0.7f)
                        {
                            Llenar(new RectInt(hueco.x + x, hueco.y + y, hueco.width - x, alto), 0);
                            break;
                        }
                        orden[puestas++].sitio.position = new Vector2Int(hueco.x + x + 1, hueco.y + y + 1);
                        x += sitio.width + 2;
                    }
                    if (puestas == antes)
                        break;
                    y += alto;
                }
                return y;
            }
        }

        // Todo lo que da sombra, en una sola malla para los rayos.
        GameObject Levantar()
        {
            var raiz = new GameObject("Bulto");
            var (puntos, triangulos) = (new List<Vector3>(), new List<int>());
            foreach (var cara in caras)
            {
                var n = puntos.Count;
                if (cara.cuesta != null)
                {
                    for (var j = 0; j <= cara.nv; j++)
                    for (var i = 0; i <= cara.nu; i++)
                    {
                        puntos.Add(cara.Punto(i / (float)cara.nu, j / (float)cara.nv));
                        var k = n + j * (cara.nu + 1) + i;
                        if (i < cara.nu && j < cara.nv)
                            triangulos.AddRange(new[] { k, k + cara.nu + 1, k + cara.nu + 2, k, k + cara.nu + 2, k + 1 });
                    }
                    continue;
                }
                puntos.AddRange(new[] { cara.Punto(0f, 0f), cara.Punto(1f, 0f), cara.Punto(1f, 1f), cara.Punto(0f, 1f) });
                triangulos.AddRange(new[] { n, n + 3, n + 2, n, n + 2, n + 1 });
            }
            foreach (var libre in libres.Where(l => !l.esHoja))
            {
                var n = puntos.Count;
                puntos.AddRange(libre.puntos);
                triangulos.AddRange(libre.triangulos.Select(t => t + n));
            }
            var malla = new Mesh { indexFormat = IndexFormat.UInt32, vertices = puntos.ToArray(), triangles = triangulos.ToArray() };
            raiz.AddComponent<MeshCollider>().sharedMesh = malla;
            return raiz;
        }

        (Vector3[], Vector3[]) Muestras()
        {
            var total = caras.Sum(c => c.sitio.width * c.sitio.height) + libres.Sum(l => l.puntos.Length);
            var (puntos, normales) = (new Vector3[total], new Vector3[total]);
            var n = 0;
            foreach (var cara in caras)
            for (var j = 0; j < cara.sitio.height; j++)
            for (var i = 0; i < cara.sitio.width; i++, n++)
            {
                var (s, t) = (i / (cara.sitio.width - 1f), j / (cara.sitio.height - 1f));
                (puntos[n], normales[n]) = (cara.Punto(s, t), cara.Normal(s, t));
            }
            foreach (var libre in libres)
            for (var i = 0; i < libre.puntos.Length; i++, n++)
                // Una hoja recibe la luz que llega a su sitio, mire hacia donde mire.
                (puntos[n], normales[n]) = libre.esHoja ? (libre.puntos[i] + Vector3.up * 0.06f, Vector3.up) : (libre.puntos[i], libre.normales[i]);
            return (puntos, normales);
        }

        // --- Rayos ------------------------------------------------------------------

        static Vector3 Mezclar(Vector3 a, Color b) => new(a.x * b.r, a.y * b.g, a.z * b.b);
        static Vector3 V(Color c) => new(c.r, c.g, c.b);

        static float Dado(int i, int j)
        {
            unchecked
            {
                var n = (uint)(i * 374761393 + j * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffffff) / 16777216f;
            }
        }

        Vector3 Cielo(Vector3 d)
        {
            // Más abajo del borde de la selva casi no llega cielo.
            var alto = Mathf.Clamp01((d.y - 0.18f) / 0.5f);
            var haciaSol = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, sol) * 0.5f + 0.5f), 4f);
            return Vector3.Lerp(V(cieloBajo) * (0.6f + haciaSol), V(cieloAlto), alto) * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(d.y / 0.22f));
        }

        (Vector3[] directa, Vector3[] resto) Iluminar(Vector3[] puntos, Vector3[] normales, int rayos)
        {
            const int tanda = 24000;
            var (directa, resto) = (new Vector3[puntos.Length], new Vector3[puntos.Length]);
            var ejeA = Vector3.Cross(sol, Vector3.up).normalized;
            var ejeB = Vector3.Cross(ejeA, sol);
            var filtro = new QueryParameters(~0, false, QueryTriggerInteraction.Ignore, false);
            const int alSol = 5;
            var porPunto = rayos + alSol + antorchas.Count;

            for (var inicio = 0; inicio < puntos.Length; inicio += tanda)
            {
                var n = Mathf.Min(tanda, puntos.Length - inicio);
                var salida = new NativeArray<RaycastCommand>(n * porPunto, Allocator.TempJob);
                var golpes = new NativeArray<RaycastHit>(n * porPunto, Allocator.TempJob);
                var ordenes = new RaycastCommand[n * porPunto];
                Parallel.For(0, n, i =>
                {
                    var (p, normal) = (puntos[inicio + i], normales[inicio + i]);
                    // En una cuesta, los rayos salen de algo más arriba: la malla es más basta que la luz.
                    var origen = p + normal * (conCuestas ? 0.03f : 0.012f);
                    var tangente = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    var otra = Vector3.Cross(normal, tangente);
                    for (var k = 0; k < rayos; k++)
                    {
                        // Reparto parejo sobre la media esfera, girado al azar en cada punto.
                        var (u, v) = ((k + Dado(inicio + i, k)) / rayos, Mathf.Repeat(k * 0.618034f + Dado(inicio + i, 991), 1f));
                        var (r, g) = (Mathf.Sqrt(u), v * Mathf.PI * 2f);
                        var d = tangente * (r * Mathf.Cos(g)) + otra * (r * Mathf.Sin(g)) + normal * Mathf.Sqrt(1f - u);
                        ordenes[i * porPunto + k] = new RaycastCommand(origen, d, filtro, lejos);
                    }
                    for (var k = 0; k < alSol; k++)
                    {
                        var (r, g) = (0.018f * Mathf.Sqrt((k + Dado(inicio + i, 500 + k)) / alSol), k * 2.4f + Dado(inicio + i, 77) * 6.283f);
                        ordenes[i * porPunto + rayos + k] = new RaycastCommand(origen, (sol + ejeA * (r * Mathf.Cos(g)) + ejeB * (r * Mathf.Sin(g))).normalized, filtro, lejos);
                    }
                    for (var k = 0; k < antorchas.Count; k++)
                    {
                        var hacia = antorchas[k].lugar - origen;
                        ordenes[i * porPunto + rayos + alSol + k] = new RaycastCommand(origen, hacia.normalized, filtro, Mathf.Max(0.01f, Mathf.Min(hacia.magnitude - 0.25f, antorchas[k].alcance)));
                    }
                });
                salida.CopyFrom(ordenes);
                RaycastCommand.ScheduleBatch(salida, golpes, 256).Complete();
                var primeros = golpes.Select(g => (g.distance, g.normal, hay: g.colliderEntityId != default)).ToArray();
                golpes.Dispose();
                salida.Dispose();

                // Desde donde pega cada rayo se mira si a ese sitio le da el sol: es el rebote.
                var rebotes = new NativeArray<RaycastCommand>(n * rayos, Allocator.TempJob);
                var vistos = new NativeArray<RaycastHit>(n * rayos, Allocator.TempJob);
                var segundas = new RaycastCommand[n * rayos];
                Parallel.For(0, n, i =>
                {
                    for (var k = 0; k < rayos; k++)
                    {
                        var g = primeros[i * porPunto + k];
                        var o = ordenes[i * porPunto + k];
                        var util = g.hay && Vector3.Dot(g.normal, sol) > 0.05f;
                        segundas[i * rayos + k] = new RaycastCommand(o.from + o.direction * g.distance + g.normal * 0.02f, sol, filtro, util ? lejos : 0.001f);
                    }
                });
                rebotes.CopyFrom(segundas);
                RaycastCommand.ScheduleBatch(rebotes, vistos, 256).Complete();
                var tapados = vistos.Select(g => g.colliderEntityId != default).ToArray();
                vistos.Dispose();
                rebotes.Dispose();

                Parallel.For(0, n, i =>
                {
                    var (p, normal) = (puntos[inicio + i], normales[inicio + i]);
                    var suma = Vector3.zero;
                    for (var k = 0; k < rayos; k++)
                    {
                        var g = primeros[i * porPunto + k];
                        var d = ordenes[i * porPunto + k].direction;
                        if (!g.hay)
                        {
                            suma += Cielo(d);
                            continue;
                        }
                        var cos = Vector3.Dot(g.normal, sol);
                        var lugar = segundas[i * rayos + k].from;
                        var llega = cos > 0.05f && !tapados[i * rayos + k] ? cos * copas(lugar) : 0f;
                        suma += Mezclar(V(colorSol) * llega + V(cieloAlto) * 0.22f, suelo);
                    }
                    resto[inicio + i] = suma / rayos;

                    var claro = 0f;
                    for (var k = 0; k < alSol; k++)
                        claro += primeros[i * porPunto + rayos + k].hay ? 0f : 1f / alSol;
                    directa[inicio + i] = V(colorSol) * (claro * Mathf.Max(0f, Vector3.Dot(normal, sol)) * (claro > 0f ? copas(p) : 0f));
                    for (var k = 0; k < antorchas.Count; k++)
                    {
                        var hacia = antorchas[k].lugar - p;
                        var distancia = hacia.magnitude;
                        if (distancia > antorchas[k].alcance || primeros[i * porPunto + rayos + alSol + k].hay)
                            continue;
                        var fuerza = Mathf.Pow(1f - distancia / antorchas[k].alcance, 2f) / (0.35f + distancia * distancia) * (0.25f + 0.75f * Mathf.Max(0f, Vector3.Dot(normal, hacia / distancia)));
                        resto[inicio + i] += V(antorchas[k].color) * fuerza;
                    }
                });
            }
            return (directa, resto);
        }

        // --- Imagen de luz -----------------------------------------------------------

        // Dentro de otra piedra no hay luz que valga: ese punto se rellena con lo que tenga al lado.
        bool Enterrado(Vector3 p, List<Bloqueo>[,] cerca)
        {
            var lista = cerca[Celda(p.x), Celda(p.z)];
            if (lista == null)
                return false;
            foreach (var s in lista)
            {
                var q = Quaternion.Inverse(s.giro) * (p - s.centro);
                if (Mathf.Abs(q.x) < s.medio.x - 0.004f && Mathf.Abs(q.y) < s.medio.y - 0.004f && Mathf.Abs(q.z) < s.medio.z - 0.004f)
                    return true;
            }
            return false;
        }

        const int Celdas = 110;

        static int Celda(float x) => Mathf.Clamp(Mathf.FloorToInt(x / 1.5f) + Celdas / 2, 0, Celdas - 1);

        float Musgo(Vector3 p, Vector3 n, float extra, float sombra)
        {
            var manchas = Escultor.Ruido(p * 0.55f) * 0.5f + Escultor.Ruido(p * 1.9f + Vector3.one * 7f) * 0.3f + Escultor.Ruido(p * 6.5f) * 0.2f;
            return Mathf.Clamp01((manchas - 0.5f) * 1.5f + extra + 0.24f + Mathf.Clamp01(n.y) * 0.2f + Mathf.SmoothStep(0f, 1f, (n.y - 0.25f) * 2.2f) * porArriba + Mathf.Clamp01(0.75f - p.y) * 0.24f + sombra * 0.08f);
        }

        Texture2D GuardarLuz(string clave, List<Bloqueo>[,] cerca, Vector3[] puntos, Vector3[] normales, Vector3[] directa, Vector3[] resto)
        {
            var pixeles = new Color[LadoDeLuz * LadoDeLuz];
            // La esquina blanca es para las formas propias, que llevan su luz en cada punto.
            var blanco = Mathf.Sqrt(1f / TopeDeLuz);
            for (var y = 0; y < 4; y++)
            for (var x = 0; x < 4; x++)
                pixeles[y * LadoDeLuz + x] = new Color(blanco, blanco, blanco, 0f);

            var inicios = new int[caras.Count];
            for (int i = 0, n = 0; i < caras.Count; i++)
            {
                inicios[i] = n;
                n += caras[i].sitio.width * caras[i].sitio.height;
            }
            Parallel.For(0, caras.Count, c =>
            {
                var (cara, inicio) = (caras[c], inicios[c]);
                var (w, h) = (cara.sitio.width, cara.sitio.height);
                var valido = new bool[w * h];
                for (var i = 0; i < w * h; i++)
                    valido[i] = !Enterrado(puntos[inicio + i] + normales[inicio + i] * 0.012f, cerca);
                // El cielo y el rebote cambian despacio: se alisan para quitarles el grano.
                var liso = Alisar(resto, inicio, w, h, valido, 3, 1.6f);
                var sol = Alisar(directa, inicio, w, h, valido, 1, 0.7f);
                for (var y = -1; y <= h; y++)
                for (var x = -1; x <= w; x++)
                {
                    var i = Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1);
                    var luz = (sol[i] + liso[i]) / TopeDeLuz;
                    var (p, normal) = (puntos[inicio + i], normales[inicio + i]);
                    var a = cara.capa?.Invoke(p) ?? Musgo(p, normal, cara.musgo, 1f - Mathf.Clamp01(sol[i].x));
                    pixeles[(cara.sitio.y + y) * LadoDeLuz + cara.sitio.x + x] =
                        new Color(Mathf.Sqrt(Mathf.Clamp01(luz.x)), Mathf.Sqrt(Mathf.Clamp01(luz.y)), Mathf.Sqrt(Mathf.Clamp01(luz.z)), a);
                }
            });

            var ruta = $"{TexturasMapa.Destino}{clave}_luz.png";
            var imagen = new Texture2D(LadoDeLuz, LadoDeLuz, TextureFormat.RGBA32, false);
            imagen.SetPixels(pixeles);
            File.WriteAllBytes(ruta, imagen.EncodeToPNG());
            Object.DestroyImmediate(imagen);
            AssetDatabase.ImportAsset(ruta);
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.sRGBTexture = false;
            importador.mipmapEnabled = false;
            importador.wrapMode = TextureWrapMode.Clamp;
            importador.npotScale = TextureImporterNPOTScale.None;
            importador.maxTextureSize = 4096;
            importador.textureCompression = TextureImporterCompression.CompressedHQ;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                { name = "Android", overridden = true, maxTextureSize = 4096, format = TextureImporterFormat.ASTC_8x8, compressionQuality = 100 });
            importador.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        }

        // Al comprimir, los dos dibujos de una malla se miden con la misma regla, y el de la textura es muy largo.
        // Agrandado, el de la luz no se corre ni la décima parte de un punto. Mapa.shader lo vuelve a su tamaño.
        const float EscalaLuz = 16f;

        static Vector3[] Alisar(Vector3[] luz, int inicio, int w, int h, bool[] valido, int radio, float ancho)
        {
            var salida = new Vector3[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var (suma, peso) = (Vector3.zero, 0f);
                // Si alrededor no hay nada válido se busca más lejos.
                for (var r = radio; peso <= 0f && r < 40; r *= 2)
                for (var j = Mathf.Max(0, y - r); j <= Mathf.Min(h - 1, y + r); j++)
                for (var i = Mathf.Max(0, x - r); i <= Mathf.Min(w - 1, x + r); i++)
                {
                    if (!valido[j * w + i])
                        continue;
                    var k = Mathf.Exp(-((i - x) * (i - x) + (j - y) * (j - y)) / (2f * ancho * ancho * r / radio));
                    suma += luz[inicio + j * w + i] * k;
                    peso += k;
                }
                salida[y * w + x] = peso > 0f ? suma / peso : luz[inicio + y * w + x];
            }
            return salida;
        }

        // --- Mallas y prefab -----------------------------------------------------------

        sealed class Monton
        {
            public readonly List<Vector3> puntos = new();
            public readonly List<Color> colores = new();
            public readonly List<Vector2> uv = new(), uvLuz = new();
            public readonly List<int> triangulos = new();
        }

        void Guardar(string clave, Mapa plantilla, Texture2D luces, Vector3[] puntos, Vector3[] normales, Vector3[] directa, Vector3[] resto)
        {
            var montones = new Dictionary<(string, int), Monton>();
            // En nueve zonas, para no dibujar lo que queda a la espalda.
            int Tercio(float x) => Mathf.Clamp(Mathf.FloorToInt((x / plantilla.Medio + 1f) * 1.5f), 0, 2);
            Monton En(string material, Vector3 p) => montones.TryGetValue((material, Tercio(p.x) + Tercio(p.z) * 3), out var m)
                ? m : montones[(material, Tercio(p.x) + Tercio(p.z) * 3)] = new Monton();

            var n = 0;
            foreach (var cara in caras)
            {
                var m = En(cara.material, (cara.esquinas[0] + cara.esquinas[2]) / 2f);
                var (w, h) = (cara.sitio.width, cara.sitio.height);
                var primero = m.puntos.Count;
                for (var j = 0; j <= cara.nv; j++)
                for (var i = 0; i <= cara.nu; i++)
                {
                    var (s, t) = (i / (float)cara.nu, j / (float)cara.nv);
                    m.puntos.Add(cara.Punto(s, t));
                    m.colores.Add(new Color(cara.tono.r / 2f, cara.tono.g / 2f, cara.tono.b / 2f, 0f));
                    m.uv.Add(Vector2.Lerp(Vector2.Lerp(cara.uv[0], cara.uv[1], s), Vector2.Lerp(cara.uv[3], cara.uv[2], s), t));
                    m.uvLuz.Add(new Vector2(cara.sitio.x + 0.5f + s * (w - 1), cara.sitio.y + 0.5f + t * (h - 1)) / LadoDeLuz);
                }
                for (var j = 0; j < cara.nv; j++)
                for (var i = 0; i < cara.nu; i++)
                {
                    var (a, b) = (primero + j * (cara.nu + 1) + i, primero + (j + 1) * (cara.nu + 1) + i);
                    // Los triángulos se guardan como cuatro esquinas con las dos últimas iguales.
                    if (!cara.EsTriangulo)
                        m.triangulos.AddRange(new[] { a, b, b + 1 });
                    m.triangulos.AddRange(new[] { a, b + 1, a + 1 });
                }
                n += w * h;
            }
            foreach (var libre in libres)
            {
                var m = En(libre.material, libre.puntos[0]);
                var primero = m.puntos.Count;
                for (var i = 0; i < libre.puntos.Length; i++, n++)
                {
                    var luz = directa[n] + resto[n];
                    if (libre.esHoja)
                        luz *= Escultor.Ruido(puntos[n] * 0.8f) * 0.35f + 0.75f;
                    var tono = libre.tonos[i];
                    m.puntos.Add(libre.puntos[i]);
                    var alfa = libre.esHoja ? 1f : Musgo(puntos[n], normales[n], libre.musgo, 1f - Mathf.Clamp01(directa[n].x));
                    m.colores.Add(new Color(Mathf.Clamp01(luz.x * tono.r / 2f), Mathf.Clamp01(luz.y * tono.g / 2f), Mathf.Clamp01(luz.z * tono.b / 2f), alfa));
                    m.uv.Add(libre.uv[i]);
                    m.uvLuz.Add(Vector2.one * (2f / LadoDeLuz));
                }
                m.triangulos.AddRange(libre.triangulos.Select(t => t + primero));
            }

            var raiz = new GameObject(clave);
            var mapa = raiz.AddComponent<Mapa>();
            EditorUtility.CopySerialized(plantilla, mapa);
            mapa.Adornar(reflejos.ToArray(), aire, Reflejar(clave), conCuestas);
            foreach (Transform hijo in plantilla.transform.Cast<Transform>().ToArray())
                hijo.SetParent(raiz.transform, false);

            var ruta = $"{TexturasMapa.Destino}{clave}.asset";
            AssetDatabase.DeleteAsset(ruta);
            var primera = true;
            void Archivar(Mesh malla, bool deMontones = false)
            {
                // En la app ocupa mucho menos y no se nota: quedan pasos de un milímetro.
                MeshUtility.SetMeshCompression(malla, deMontones ? ModelImporterMeshCompression.Medium : ModelImporterMeshCompression.Low);
                if (primera)
                    AssetDatabase.CreateAsset(malla, ruta);
                else
                    AssetDatabase.AddObjectToAsset(malla, ruta);
                primera = false;
            }

            var materiales = montones.Keys.Select(k => k.Item1).Distinct().ToDictionary(k => k, k => Material(clave, k, luces));
            foreach (var ((material, zona), m) in montones.OrderBy(k => k.Key.Item1))
            {
                var malla = new Mesh { name = $"{material}_{zona}", indexFormat = m.puntos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                malla.SetVertices(m.puntos);
                malla.SetColors(m.colores.Select(c => (Color32)c).ToArray());
                malla.SetUVs(0, m.uv);
                if (material != "hojas")
                    malla.SetUVs(1, m.uvLuz.Select(x => x * EscalaLuz).ToList());
                malla.SetTriangles(m.triangulos, 0);
                malla.RecalculateBounds();
                MeshUtility.Optimize(malla);
                malla.UploadMeshData(false);
                Archivar(malla, true);
                var pieza = new GameObject(malla.name, typeof(MeshFilter), typeof(MeshRenderer));
                pieza.transform.SetParent(raiz.transform, false);
                pieza.GetComponent<MeshFilter>().sharedMesh = malla;
                Lisa(pieza.GetComponent<MeshRenderer>(), materiales[material]);
            }

            foreach (var (malla, sombreado, ajustar) in extras)
            {
                malla.hideFlags = HideFlags.None;
                Archivar(malla);
                var rutaMaterial = $"{TexturasMapa.Destino}{clave}_{malla.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
                if (material == null)
                    AssetDatabase.CreateAsset(material = new Material(Shader.Find(sombreado)), rutaMaterial);
                material.shader = Shader.Find(sombreado);
                ajustar?.Invoke(material);
                EditorUtility.SetDirty(material);
                var pieza = new GameObject(malla.name, typeof(MeshFilter), typeof(MeshRenderer));
                pieza.transform.SetParent(raiz.transform, false);
                pieza.GetComponent<MeshFilter>().sharedMesh = malla;
                Lisa(pieza.GetComponent<MeshRenderer>(), material);
            }

            Chocar(raiz.transform, malla => Archivar(malla));

            Directory.CreateDirectory("Assets/Resources/Mapas");
            PrefabUtility.SaveAsPrefabAsset(raiz, $"Assets/Resources/Mapas/{clave}.prefab");
            AssetDatabase.SaveAssets();
            Debug.Log($"MAPA {clave}: {montones.Values.Sum(m => m.triangulos.Count) / 3} triángulos en {montones.Count} piezas; "
                + string.Join(", ", montones.GroupBy(m => m.Key.Item1).Select(g => $"{g.Key} {g.Sum(m => m.Value.triangulos.Count) / 3}")));
            Object.DestroyImmediate(raiz);
        }

        /// <summary>Levanta solo aquello con lo que se choca y lo revisa: antes de calcular la luz, que tarda minutos.</summary>
        public void Revisar(Action revisar)
        {
            var prueba = new GameObject("Prueba");
            Chocar(prueba.transform);
            Physics.SyncTransforms();
            try
            {
                revisar();
            }
            finally
            {
                Object.DestroyImmediate(prueba);
            }
        }

        /// <param name="archivar">Qué hacer con cada malla. Null si es solo para probar.</param>
        void Chocar(Transform raiz, Action<Mesh> archivar = null)
        {
            if (archivar != null)
            {
                foreach (var forma in choquesDeMalla.Select(c => c.malla).Distinct())
                    archivar(forma);
                var vista = LoQueSeVe();
                archivar(vista);
                var bulto = new GameObject("Vista") { layer = Capas.NumeroVista };
                bulto.transform.SetParent(raiz, false);
                bulto.AddComponent<MeshCollider>().sharedMesh = vista;
                Debug.Log($"MAPA {raiz.name}: balas contra {vista.triangles.Length / 3} triángulos y {vista.vertexCount} puntos");
            }
            var solido = new GameObject("Choques").transform;
            solido.SetParent(raiz, false);
            foreach (var (centro, medida, giro) in choques)
            {
                // Las cajas sin girar van juntas en un objeto; las demás necesitan el suyo.
                var recta = Quaternion.Angle(giro, Quaternion.identity) < 0.01f;
                var caja = (recta ? solido.gameObject : new GameObject("Caja")).AddComponent<BoxCollider>();
                caja.size = medida;
                if (recta)
                    caja.center = centro;
                else
                {
                    caja.transform.SetParent(solido, false);
                    caja.transform.SetLocalPositionAndRotation(centro, giro);
                }
            }
            foreach (var (centro, radio, alto, _) in troncos)
            {
                var tronco = solido.gameObject.AddComponent<CapsuleCollider>();
                (tronco.center, tronco.radius, tronco.height) = (centro, radio, alto);
            }
            if (limites.Count > 0)
            {
                var tope = new GameObject("Limites") { layer = Capas.NumeroLimite };
                tope.transform.SetParent(raiz, false);
                foreach (var (centro, medida, giro) in limites)
                {
                    var caja = new GameObject("Tope") { layer = Capas.NumeroLimite }.AddComponent<BoxCollider>();
                    caja.size = medida;
                    caja.transform.SetParent(tope.transform, false);
                    caja.transform.SetLocalPositionAndRotation(centro, giro);
                }
            }
            foreach (var (malla, lugar, giro, tamano, redonda) in choquesDeMalla)
            {
                var pieza = new GameObject("Forma", typeof(MeshCollider));
                pieza.transform.SetParent(solido, false);
                pieza.transform.SetLocalPositionAndRotation(lugar, giro);
                pieza.transform.localScale = Vector3.one * tamano;
                var choque = pieza.GetComponent<MeshCollider>();
                choque.convex = redonda;
                choque.sharedMesh = malla;
            }
        }

        static void Lisa(MeshRenderer dibujo, Material material)
        {
            dibujo.sharedMaterial = material;
            dibujo.shadowCastingMode = ShadowCastingMode.Off;
            dibujo.receiveShadows = false;
            dibujo.lightProbeUsage = LightProbeUsage.Off;
            dibujo.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        Material Material(string clave, string nombre, Texture2D luces)
        {
            var ruta = $"{TexturasMapa.Destino}{clave}_{nombre}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            var sombreado = Shader.Find(nombre == "hojas" ? "LightWars/MapaHojas" : "LightWars/Mapa");
            if (material == null)
                AssetDatabase.CreateAsset(material = new Material(sombreado), ruta);
            material.shader = sombreado;
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + (nombre == "hojas" ? imagenDeHojas : nombre + ".jpg")));
            if (nombre != "hojas")
            {
                material.SetTexture("_Luces", luces);
                var relieve = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + nombre + "_relieve.jpg");
                var (hondo, brillo, mojado) = acabado(nombre);
                material.SetTexture("_Relieve", relieve);
                material.SetFloat("_Hondo", relieve == null ? 0f : hondo);
                material.SetFloat("_Brillo", brillo);
                material.SetFloat("_Mojado", mojado);
                material.SetFloat("_Destello", destello(nombre));
                material.SetFloat("_Gris", gris(nombre));
                var (textura, escala) = encima(nombre);
                material.SetTexture("_Encima", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturasMapa.Destino + textura + ".jpg"));
                material.SetFloat("_EscalaEncima", escala);
                material.SetFloat("_TinteEncima", tinteEncima ? 1f : 0f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
