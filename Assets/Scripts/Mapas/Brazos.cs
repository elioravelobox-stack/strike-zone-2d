using System.Collections.Generic;
using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Los brazos en primera persona, con las dos manos en el arma. Casi todos los personajes traen los suyos, con su guante. A los demás se
    /// les pone un antebrazo común y encima su manga, remangada: hasta la muñeca, vista desde los ojos, taparía la mano.
    /// </summary>
    public sealed class Brazos
    {
        // Los hombros quedan por debajo de la pantalla, más cerca del arma que en un cuerpo de verdad: solo se ven los antebrazos.
        static readonly Vector3 HombroDerecho = new(0.32f, -0.5f, 0.05f);
        static readonly Vector3 HombroIzquierdo = new(-0.16f, -0.54f, 0.4f);
        static readonly Vector3 CodoDerecho = new(0.6f, 0.4f, -1f);
        static readonly Vector3 CodoIzquierdo = new(-0.6f, -1f, -0.3f);
        // De tan cerca, el filo de luz que recorta el cuerpo contra el fondo se vería como una mancha.
        const float FiloDeCerca = 0.25f;
        static readonly int Tenido = Shader.PropertyToID("_Tenido");
        static readonly int Borde = Shader.PropertyToID("_Borde");
        static readonly int Sombra = Shader.PropertyToID("_Sombra");

        // De quién son las manos.
        const string Manos = "manos";
        // Del codo, 0, a la muñeca, 1: hasta dónde baja la manga y desde dónde se dibuja el antebrazo que asoma.
        const float FinDeManga = 0.58f;
        const float InicioDePiel = 0.5f;
        static readonly int Tono = Shader.PropertyToID("_Tono");

        // Los que no son humanos no tienen la piel como los demás.
        static readonly Dictionary<string, Color> pieles = new() { ["parca"] = new Color(0.86f, 0.86f, 0.78f, 1f) };

        static readonly Dictionary<string, Mesh> recortadas = new();

        readonly Par manos;
        readonly Par mangas;
        readonly Dedos dedosDerechos, dedosIzquierdos;

        // Los que ya traen sus propios guantes, con dedos.
        static readonly HashSet<string> conGuantes = new() { "eclipse", "geoda", "tormenta", "micelio", "polilla", "ambar", "engranaje", "marea", "panal", "vitral" };

        public Brazos(Transform padre, string personaje)
        {
            var propios = conGuantes.Contains(personaje);
            manos = new Par(padre, propios ? personaje : Manos, propios ? float.MinValue : InicioDePiel, float.MaxValue);
            if (!propios)
                mangas = new Par(padre, personaje, float.MinValue, FinDeManga);
            if (pieles.TryGetValue(personaje, out var tono))
                manos.Piel.material.SetColor(Tono, tono);
            (dedosDerechos, dedosIzquierdos) = (new Dedos(manos.Derecho[2]), new Dedos(manos.Izquierdo[2]));
            Mapa.AlumbrarSinMapa();
        }

        public bool Visible
        {
            set
            {
                manos.Piel.enabled = value;
                if (mangas != null)
                    mangas.Piel.enabled = value;
            }
        }

        /// <summary>De 0, al sol, a 1.</summary>
        public void PonerSombra(float sombra)
        {
            manos.Piel.material.SetFloat(Sombra, sombra);
            mangas?.Piel.material.SetFloat(Sombra, sombra);
        }

        /// <summary>Lleva las manos al arma. Se llama cada vez que el arma cambia de sitio.</summary>
        /// <param name="otraCosa">Lo que lleva en la mano derecha en vez del arma, o null.</param>
        public void Agarrar(Transform arma, ModeloArma modelo, float disparo, float? recarga, Transform otraCosa = null)
        {
            var (derecha, izquierda) = (modelo.ManoDerecha(dedosDerechos), modelo.ManoIzquierda(disparo, recarga, dedosIzquierdos));
            manos.Colocar(otraCosa != null ? otraCosa : arma, derecha, arma, izquierda);
            if (mangas == null)
                return;
            mangas.Colocar(otraCosa != null ? otraCosa : arma, derecha, arma, izquierda);
            mangas.Seguir(manos);
        }

        public void Quitar()
        {
            manos.Quitar();
            mangas?.Quitar();
        }

        /// <summary>Los dos brazos de un personaje, o el trozo de ellos que se pida.</summary>
        sealed class Par
        {
            public readonly SkinnedMeshRenderer Piel;
            public readonly Transform[] Derecho, Izquierdo;
            readonly GameObject raiz;
            readonly Quaternion reposoDerecho, reposoIzquierdo;

            public Par(Transform padre, string personaje, float desde, float hasta)
            {
                var muneco = Object.Instantiate(Resources.Load<GameObject>("Munecos/" + personaje), padre, false).GetComponent<Muneco>();
                raiz = muneco.gameObject;
                raiz.name = "Brazos";
                muneco.Partes(out Piel, out var piezas, out Derecho, out Izquierdo);
                (reposoDerecho, reposoIzquierdo) = (Derecho[2].localRotation, Izquierdo[2].localRotation);
                // Aquí no se mueve con la animación: los brazos siguen al arma.
                muneco.enabled = false;
                Object.Destroy(muneco);
                var animador = raiz.GetComponent<Animator>();
                animador.enabled = false;
                Object.Destroy(animador);

                // Las hombreras, la capa y los brazaletes, tan cerca, taparían el arma.
                if (piezas != null)
                    piezas.enabled = false;
                foreach (var adorno in raiz.GetComponentsInChildren<MeshRenderer>())
                    adorno.enabled = false;
                var clave = personaje + desde;
                if (!recortadas.TryGetValue(clave, out var malla) || malla == null)
                    recortadas[clave] = malla = Redondear(Recortar(Piel.sharedMesh, Piel.bones, Derecho, Izquierdo, desde, hasta), conGuantes.Contains(personaje));
                Piel.sharedMesh = malla;
                // Siempre van delante de la cámara: que nunca se dejen de dibujar por la caja del cuerpo entero.
                Piel.localBounds = new Bounds(Vector3.zero, Vector3.one * 100f);
                // En las manos se ve el uniforme: el color de cada jugador ya se distingue en su figura.
                Piel.material.SetFloat(Tenido, 0f);
                Piel.material.SetColor(Borde, Piel.material.GetColor(Borde) * FiloDeCerca);
            }

            public void Colocar(Transform enDerecha, Pose derecha, Transform arma, Pose izquierda)
            {
                Colocar(Derecho, HombroDerecho, CodoDerecho, reposoDerecho, enDerecha, derecha);
                Colocar(Izquierdo, HombroIzquierdo, CodoIzquierdo, reposoIzquierdo, arma, izquierda);
            }

            /// <summary>
            /// Pone los huesos justo sobre los de otro par: con brazos algo más cortos, el codo caería en otro sitio y la piel atravesaría
            /// la tela. Se llama después de colocar los dos.
            /// </summary>
            public void Seguir(Par otro)
            {
                Seguir(Derecho, otro.Derecho);
                Seguir(Izquierdo, otro.Izquierdo);
            }

            static void Seguir(Transform[] brazo, Transform[] otro)
            {
                for (var i = 0; i < 2; i++)
                {
                    var (tenia, quiere) = (brazo[i + 1].position - brazo[i].position, otro[i + 1].position - otro[i].position);
                    brazo[i].SetPositionAndRotation(otro[i].position, Quaternion.FromToRotation(tenia, quiere) * brazo[i].rotation);
                }
            }

            void Colocar(Transform[] brazo, Vector3 hombro, Vector3 codo, Quaternion reposo, Transform arma, Pose mano)
            {
                var destino = arma.TransformPoint(mano.position);
                var sitio = raiz.transform.TransformPoint(hombro);
                // No todos tienen los brazos igual de largos: el hombro, que no se ve, se acerca lo que haga falta.
                var alcance = ((brazo[1].position - brazo[0].position).magnitude + (brazo[2].position - brazo[1].position).magnitude) * 0.97f;
                brazo[0].position = destino + Vector3.ClampMagnitude(sitio - destino, alcance);
                Muneco.Doblar(brazo[0], brazo[1], brazo[2], destino, raiz.transform.TransformDirection(codo));
                Muneco.Torcer(brazo[1], brazo[2], reposo, arma.rotation * mano.rotation);
            }

            public void Quitar()
            {
                Object.Destroy(Piel.material);
                Object.Destroy(raiz);
            }
        }

        // Las placas de metal se reconocen por su segundo dibujo.
        static bool EsPlaca(Vector4 datos) => datos.w > 0.5f;

        // Solo los triángulos de los brazos entre dos alturas del antebrazo, con los puntos que usan.
        static Mesh Recortar(Mesh entera, Transform[] huesos, Transform[] derecho, Transform[] izquierdo, float desde, float hasta)
        {
            // A qué brazo pertenece cada hueso: lo que tire del hombro o del pecho pasa a la parte de arriba del brazo.
            var deBrazo = System.Array.ConvertAll(huesos, h => h.IsChildOf(derecho[0]) ? 1 : h.IsChildOf(izquierdo[0]) ? 2 : 0);
            var arriba = new[] { 0, System.Array.IndexOf(huesos, derecho[0]), System.Array.IndexOf(huesos, izquierdo[0]) };
            var (puntos, pesos, triangulos) = (entera.vertices, entera.boneWeights, entera.triangles);
            var lados = new int[puntos.Length];
            var suma = new float[3];
            for (var v = 0; v < lados.Length; v++)
            {
                var w = pesos[v];
                (suma[0], suma[1], suma[2]) = (0f, 0f, 0f);
                suma[deBrazo[w.boneIndex0]] += w.weight0;
                suma[deBrazo[w.boneIndex1]] += w.weight1;
                suma[deBrazo[w.boneIndex2]] += w.weight2;
                suma[deBrazo[w.boneIndex3]] += w.weight3;
                lados[v] = suma[1] >= 0.5f ? 1 : suma[2] >= 0.5f ? 2 : 0;
            }
            int Lado(int t) => lados[triangulos[t]] == lados[triangulos[t + 1]] && lados[triangulos[t]] == lados[triangulos[t + 2]] ? lados[triangulos[t]] : 0;

            Vector3 EnReposo(Transform hueso) => entera.bindposes[System.Array.IndexOf(huesos, hueso)].inverse.GetColumn(3);
            var (codos, munecas) = (new[] { Vector3.zero, EnReposo(derecho[1]), EnReposo(izquierdo[1]) }, new[] { Vector3.up, EnReposo(derecho[2]), EnReposo(izquierdo[2]) });
            var alturas = new float[puntos.Length];
            for (var v = 0; v < lados.Length; v++)
            {
                var eje = munecas[lados[v]] - codos[lados[v]];
                var altura = alturas[v] = Vector3.Dot(puntos[v] - codos[lados[v]], eje) / eje.sqrMagnitude;
                // Lo que se sale un poco se recoge hasta el corte, para que quede recto.
                puntos[v] += eje * (Mathf.Clamp(altura, desde, hasta) - altura);
                if (hasta > 1f || altura < 0f)
                    continue;
                // La tela se ciñe al brazo sin dejar que asome la piel, y acaba en una vuelta.
                var centro = codos[lados[v]] + eje * Mathf.Min(altura, hasta);
                var (fuera, radio) = (puntos[v] - centro, Mathf.Lerp(0.058f, 0.049f, altura / hasta) + (altura > hasta - 0.1f ? 0.006f : 0f));
                puntos[v] = centro + fuera.normalized * Mathf.Clamp(fuera.magnitude, radio, radio + 0.006f);
            }
            var datos = new List<Vector4>();
            entera.GetUVs(1, datos);
            // Un brazal abierto por dentro enseña el hueco desde tan cerca. Esas placas vienen marcadas con un 2.
            bool Dentro(int v) => alturas[v] >= desde && alturas[v] <= hasta && !(datos.Count > 0 && datos[v].w > 1.5f);

            var nuevos = new Dictionary<int, int>();
            var usados = new List<int>();
            var quedan = new List<int>();
            for (var t = 0; t < triangulos.Length; t += 3)
            {
                var v = triangulos[t];
                if (Lado(t) == 0 || !Dentro(v) && !Dentro(triangulos[t + 1]) && !Dentro(triangulos[t + 2]))
                    continue;
                for (var k = 0; k < 3; k++)
                {
                    v = triangulos[t + k];
                    if (!nuevos.TryGetValue(v, out var n))
                    {
                        nuevos[v] = n = usados.Count;
                        usados.Add(v);
                    }
                    quedan.Add(n);
                }
            }

            var malla = new Mesh { name = entera.name + " brazos" };
            malla.SetVertices(usados.ConvertAll(v => puntos[v]));
            void Pasar<T>(T[] lista, System.Action<List<T>> poner)
            {
                if (lista.Length > 0)
                    poner(usados.ConvertAll(v => lista[v]));
            }
            Pasar(entera.normals, malla.SetNormals);
            Pasar(entera.tangents, malla.SetTangents);
            Pasar(entera.colors32, malla.SetColors);
            Pasar(entera.uv, uv => malla.SetUVs(0, uv));
            Pasar(datos.ToArray(), uv => malla.SetUVs(1, uv));
            malla.boneWeights = usados.ConvertAll(v =>
            {
                var w = pesos[v];
                int De(int hueso) => deBrazo[hueso] == lados[v] ? hueso : arriba[lados[v]];
                (w.boneIndex0, w.boneIndex1, w.boneIndex2, w.boneIndex3) = (De(w.boneIndex0), De(w.boneIndex1), De(w.boneIndex2), De(w.boneIndex3));
                return w;
            }).ToArray();
            malla.bindposes = entera.bindposes;
            malla.SetTriangles(quedan, 0);
            return malla;
        }

        /// <summary>
        /// Parte cada triángulo en cuatro y abomba los puntos nuevos según hacia dónde mira la superficie. A la distancia de un rival la manga
        /// de ocho lados se ve redonda; pegada a la cámara, no.
        /// </summary>
        /// <param name="conPlacas">Las placas de metal no se abomban.</param>
        static Mesh Redondear(Mesh malla, bool conPlacas)
        {
            const float abombar = 0.75f;
            var (puntos, normales, pesos, triangulos) = (new List<Vector3>(malla.vertices), new List<Vector3>(malla.normals), new List<BoneWeight>(malla.boneWeights), malla.triangles);
            var (tangentes, colores, uv, datos) = (new List<Vector4>(malla.tangents), new List<Color32>(malla.colors32), new List<Vector2>(malla.uv), new List<Vector4>());
            malla.GetUVs(1, datos);
            // Donde se juntan dos trozos de la imagen hay puntos repetidos: todos se abomban igual, para que no se abra una raja.
            var suaves = new Dictionary<Vector3, Vector3>();
            for (var i = 0; i < puntos.Count; i++)
                suaves[puntos[i]] = suaves.GetValueOrDefault(puntos[i]) + normales[i];
            var medios = new Dictionary<(int, int), int>();
            int Medio(int a, int b)
            {
                var lado = a < b ? (a, b) : (b, a);
                if (medios.TryGetValue(lado, out var n))
                    return n;
                var (pa, pb) = (puntos[a], puntos[b]);
                var m = (pa + pb) / 2f;
                var (na, nb) = (suaves[pa].normalized, suaves[pb].normalized);
                var curvo = m - (na * Vector3.Dot(m - pa, na) + nb * Vector3.Dot(m - pb, nb)) / 2f;
                medios[lado] = n = puntos.Count;
                puntos.Add(Vector3.Lerp(m, curvo, conPlacas && EsPlaca(datos[a]) && EsPlaca(datos[b]) ? 0f : abombar));
                normales.Add((normales[a] + normales[b]).normalized);
                pesos.Add(Juntar(pesos[a], pesos[b]));
                if (tangentes.Count > 0)
                {
                    var t = Vector3.Lerp(tangentes[a], tangentes[b], 0.5f).normalized;
                    tangentes.Add(new Vector4(t.x, t.y, t.z, tangentes[a].w));
                }
                if (colores.Count > 0)
                    colores.Add(Color32.Lerp(colores[a], colores[b], 0.5f));
                if (uv.Count > 0)
                    uv.Add((uv[a] + uv[b]) / 2f);
                if (datos.Count > 0)
                    datos.Add((datos[a] + datos[b]) / 2f);
                return n;
            }

            var nuevos = new List<int>(triangulos.Length * 4);
            for (var t = 0; t < triangulos.Length; t += 3)
            {
                var (a, b, c) = (triangulos[t], triangulos[t + 1], triangulos[t + 2]);
                var (ab, bc, ca) = (Medio(a, b), Medio(b, c), Medio(c, a));
                nuevos.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }

            var redonda = new Mesh { name = malla.name };
            redonda.SetVertices(puntos);
            redonda.SetNormals(normales);
            if (tangentes.Count > 0)
                redonda.SetTangents(tangentes);
            if (colores.Count > 0)
                redonda.SetColors(colores);
            if (uv.Count > 0)
                redonda.SetUVs(0, uv);
            if (datos.Count > 0)
                redonda.SetUVs(1, datos);
            redonda.boneWeights = pesos.ToArray();
            redonda.bindposes = malla.bindposes;
            redonda.SetTriangles(nuevos, 0);
            Object.Destroy(malla);
            return redonda;
        }

        // Los cuatro huesos que más tiran de cualquiera de los dos puntos.
        static BoneWeight Juntar(BoneWeight a, BoneWeight b)
        {
            var suma = new Dictionary<int, float>();
            void Poner(int hueso, float peso) => suma[hueso] = suma.GetValueOrDefault(hueso) + peso;
            foreach (var w in new[] { a, b })
            {
                Poner(w.boneIndex0, w.weight0);
                Poner(w.boneIndex1, w.weight1);
                Poner(w.boneIndex2, w.weight2);
                Poner(w.boneIndex3, w.weight3);
            }
            var orden = new List<KeyValuePair<int, float>>(suma);
            orden.Sort((x, y) => y.Value.CompareTo(x.Value));
            while (orden.Count < 4)
                orden.Add(new KeyValuePair<int, float>(0, 0f));
            var total = orden[0].Value + orden[1].Value + orden[2].Value + orden[3].Value;
            return new BoneWeight
            {
                boneIndex0 = orden[0].Key, weight0 = orden[0].Value / total, boneIndex1 = orden[1].Key, weight1 = orden[1].Value / total,
                boneIndex2 = orden[2].Key, weight2 = orden[2].Value / total, boneIndex3 = orden[3].Key, weight3 = orden[3].Value / total
            };
        }
    }
}
