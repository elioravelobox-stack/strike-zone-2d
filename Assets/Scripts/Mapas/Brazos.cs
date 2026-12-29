using System.Collections.Generic;
using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Los brazos del personaje en primera persona, con las dos manos en el arma. Son los mismos del muñeco que ven los demás, así que
    /// cada uno lleva sus mangas, sus guantes y sus brazaletes.
    /// </summary>
    public sealed class Brazos
    {
        // Los hombros quedan por debajo de la pantalla, más cerca del arma que en un cuerpo de verdad: solo se ven los antebrazos.
        static readonly Vector3 HombroDerecho = new(0.3f, -0.44f, 0.16f);
        static readonly Vector3 HombroIzquierdo = new(-0.12f, -0.42f, 0.55f);
        static readonly Vector3 CodoDerecho = new(0.8f, -0.7f, -0.1f);
        static readonly Vector3 CodoIzquierdo = new(-0.8f, -0.7f, 0f);
        static readonly int Jugador = Shader.PropertyToID("_Jugador");
        static readonly int Tela = Shader.PropertyToID("_Tela");
        static readonly int Sombra = Shader.PropertyToID("_Sombra");

        // Menos triángulos que estos son borlas del cinturón, que cuelgan junto a la mano.
        const int PiezaMinima = 40;

        // Los dedos de la mano izquierda vienen casi estirados. En las medidas del hueso de la muñeca: a qué altura empiezan, cuánto tardan
        // en doblarse y hasta dónde, para que rodeen el arma.
        const float Nudillos = 0.00125f;
        const float LargoDelDoblez = 0.0007f;
        const float GradosDelDoblez = 78f;

        static readonly Dictionary<string, Mesh> recortadas = new();

        readonly GameObject raiz;
        readonly SkinnedMeshRenderer piel;
        readonly Material material;
        readonly Transform[] derecho;
        readonly Transform[] izquierdo;
        readonly Pose manoDerecha;
        readonly Pose manoIzquierda;

        /// <param name="color">El de la camiseta en la partida. Null para llevar el uniforme del personaje.</param>
        public Brazos(Transform padre, string personaje, DatosArma arma, Color? color)
        {
            var muneco = Object.Instantiate(Resources.Load<GameObject>("Munecos/" + personaje), padre, false).GetComponent<Muneco>();
            raiz = muneco.gameObject;
            raiz.name = "Brazos";
            muneco.Partes(arma.Postura, out piel, out derecho, out izquierdo, out manoDerecha, out manoIzquierda);
            // Aquí no se mueve con la animación: los brazos siguen al arma.
            muneco.enabled = false;
            Object.Destroy(muneco);
            var animador = raiz.GetComponent<Animator>();
            animador.enabled = false;
            Object.Destroy(animador);

            if (!recortadas.TryGetValue(personaje, out var malla) || malla == null)
                recortadas[personaje] = malla = Recortar(piel.sharedMesh, piel.bones, derecho, izquierdo);
            piel.sharedMesh = malla;
            // Siempre van delante de la cámara: que nunca se dejen de dibujar por la caja del cuerpo entero.
            piel.localBounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            material = piel.material;
            material.SetColor(Jugador, color ?? material.GetColor(Tela));
            Mapa.AlumbrarSinMapa();
        }

        public bool Visible
        {
            set => piel.enabled = value;
        }

        /// <summary>De 0, al sol, a 1.</summary>
        public void PonerSombra(float sombra) => material.SetFloat(Sombra, sombra);

        /// <summary>Lleva las manos al arma. Se llama cada vez que el arma cambia de sitio.</summary>
        public void Agarrar(Transform arma, ModeloArma modelo, float disparo, float? recarga)
        {
            Colocar(derecho, HombroDerecho, CodoDerecho, arma, manoDerecha);
            Colocar(izquierdo, HombroIzquierdo, CodoIzquierdo, arma, modelo.ManoIzquierda(manoIzquierda, disparo, recarga));
        }

        void Colocar(Transform[] brazo, Vector3 hombro, Vector3 codo, Transform arma, Pose mano)
        {
            brazo[0].position = raiz.transform.TransformPoint(hombro);
            Muneco.Doblar(brazo[0], brazo[1], brazo[2], arma.TransformPoint(mano.position), raiz.transform.TransformDirection(codo));
            brazo[2].rotation = arma.rotation * mano.rotation;
        }

        public void Quitar()
        {
            Object.Destroy(raiz);
            Object.Destroy(material);
        }

        // Solo los triángulos de los brazos, con los puntos que usan.
        static Mesh Recortar(Mesh entera, Transform[] huesos, Transform[] derecho, Transform[] izquierdo)
        {
            // A qué brazo pertenece cada hueso: lo que tire del hombro o del pecho pasa a la parte de arriba del brazo.
            var deBrazo = System.Array.ConvertAll(huesos, h => h.IsChildOf(derecho[0]) ? 1 : h.IsChildOf(izquierdo[0]) ? 2 : 0);
            var arriba = new[] { 0, System.Array.IndexOf(huesos, derecho[0]), System.Array.IndexOf(huesos, izquierdo[0]) };
            var antebrazo = System.Array.ConvertAll(huesos, h => h.IsChildOf(derecho[1]) || h.IsChildOf(izquierdo[1]));
            var (puntos, pesos, triangulos) = (entera.vertices, entera.boneWeights, entera.triangles);
            var (tela, datos) = (new List<Vector2>(), new List<Vector4>());
            entera.GetUVs(0, tela);
            entera.GetUVs(1, datos);
            var lados = new int[puntos.Length];
            for (var v = 0; v < lados.Length; v++)
            {
                var (uno, dos) = (deBrazo[pesos[v].boneIndex0], deBrazo[pesos[v].boneIndex1]);
                lados[v] = uno != 0 && pesos[v].weight0 >= 0.5f ? uno : dos != 0 && pesos[v].weight1 > 0.5f ? dos : 0;
            }
            int Lado(int t) => lados[triangulos[t]] == lados[triangulos[t + 1]] && lados[triangulos[t]] == lados[triangulos[t + 2]] ? lados[triangulos[t]] : 0;

            // La capa, las colas y las alas también siguen un poco a los brazos: de lo que se lleva puesto vale lo que no sale del
            // antebrazo. Las hombreras quedarían sueltas en la esquina de la pantalla.
            var piezas = Piezas(puntos, triangulos);
            var cuantos = new Dictionary<int, int>();
            var fuera = new HashSet<int>();
            for (var t = 0; t < triangulos.Length; t += 3)
            {
                var pieza = piezas[triangulos[t]];
                cuantos[pieza] = cuantos.GetValueOrDefault(pieza) + 1;
                var peso = pesos[triangulos[t]];
                if (Lado(t) == 0 || !antebrazo[peso.weight0 >= 0.5f ? peso.boneIndex0 : peso.boneIndex1])
                    fuera.Add(pieza);
            }

            var nuevos = new Dictionary<int, int>();
            var usados = new List<int>();
            var quedan = new List<int>();
            for (var t = 0; t < triangulos.Length; t += 3)
            {
                var v = triangulos[t];
                // Con un cero va marcado lo que no es del cuerpo ni de su ropa.
                var puesto = datos[v].w < 0.5f;
                if (Lado(t) == 0 || puesto && (fuera.Contains(piezas[v]) || cuantos[piezas[v]] < PiezaMinima))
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

            var (normales, colores) = (entera.normals, entera.colors32);
            var malla = new Mesh { name = entera.name + " brazos" };
            var muneca = System.Array.IndexOf(huesos, izquierdo[2]);
            foreach (var v in usados)
            {
                if ((pesos[v].weight0 >= 0.5f ? pesos[v].boneIndex0 : pesos[v].boneIndex1) == muneca)
                    Cerrar(entera.bindposes[muneca], ref puntos[v], ref normales[v]);
            }
            malla.SetVertices(usados.ConvertAll(v => puntos[v]));
            malla.SetNormals(usados.ConvertAll(v => normales[v]));
            malla.SetColors(usados.ConvertAll(v => colores[v]));
            malla.SetUVs(0, usados.ConvertAll(v => tela[v]));
            malla.SetUVs(1, usados.ConvertAll(v => datos[v]));
            malla.boneWeights = usados.ConvertAll(v =>
            {
                var peso = pesos[v];
                if (deBrazo[peso.boneIndex0] != lados[v])
                    peso.boneIndex0 = arriba[lados[v]];
                if (deBrazo[peso.boneIndex1] != lados[v])
                    peso.boneIndex1 = arriba[lados[v]];
                return peso;
            }).ToArray();
            malla.bindposes = entera.bindposes;
            malla.SetTriangles(quedan, 0);
            return malla;
        }

        // Enrolla hacia la palma lo que pasa de los nudillos.
        static void Cerrar(Matrix4x4 alHueso, ref Vector3 punto, ref Vector3 normal)
        {
            var p = alHueso.MultiplyPoint3x4(punto);
            var pasa = p.y - Nudillos;
            if (pasa <= 0f)
                return;
            var angulo = Mathf.Min(pasa / LargoDelDoblez, 1f) * GradosDelDoblez * Mathf.Deg2Rad;
            var radio = LargoDelDoblez / (GradosDelDoblez * Mathf.Deg2Rad);
            var resto = Mathf.Max(0f, pasa - LargoDelDoblez);
            var (seno, coseno) = (Mathf.Sin(angulo), Mathf.Cos(angulo));
            p = new Vector3(p.x, Nudillos + radio * seno + resto * coseno + p.z * seno, -radio * (1f - coseno) - resto * seno + p.z * coseno);
            var vuelta = alHueso.inverse;
            punto = vuelta.MultiplyPoint3x4(p);
            var n = alHueso.MultiplyVector(normal);
            normal = vuelta.MultiplyVector(new Vector3(n.x, n.y * coseno + n.z * seno, n.z * coseno - n.y * seno)).normalized;
        }

        /// <summary>De cada punto, a qué trozo suelto de la malla pertenece.</summary>
        static int[] Piezas(Vector3[] puntos, int[] triangulos)
        {
            var padre = new int[puntos.Length];
            int Raiz(int i)
            {
                while (padre[i] != i)
                    i = padre[i] = padre[padre[i]];
                return i;
            }
            // Un mismo sitio puede estar repetido con otra normal o con otro trozo de imagen.
            var sitios = new Dictionary<Vector3, int>();
            for (var i = 0; i < padre.Length; i++)
                padre[i] = sitios.TryAdd(puntos[i], i) ? i : sitios[puntos[i]];
            for (var t = 0; t < triangulos.Length; t += 3)
            {
                padre[Raiz(triangulos[t])] = Raiz(triangulos[t + 1]);
                padre[Raiz(triangulos[t + 1])] = Raiz(triangulos[t + 2]);
            }
            for (var i = 0; i < padre.Length; i++)
                padre[i] = Raiz(i);
            return padre;
        }
    }
}
