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
    /// Las piezas en relieve de los camuflajes míticos (Assets/Resources/Camuflajes/Relieve). Se hacen midiendo cada arma, para que
    /// se apoyen en ella, y ninguna llega a la línea de la mira ni a donde van las manos.
    /// </summary>
    public static partial class PrepararRelieves
    {
        const string Destino = "Assets/Resources/Camuflajes/Relieve/";
        static readonly Dictionary<string, Action<Medida, Pieza, Pieza>> Hechos = new()
        {
            ["jade"] = Jade, ["obsidiana"] = Obsidiana, ["hielo"] = Hielo, ["magma"] = Magma, ["dragon"] = Dragon, ["galaxia"] = Galaxia
        };

        /// <summary>Junta caras con su color, su acabado y su giro.</summary>
        internal sealed class Pieza
        {
            readonly List<Vector3> puntos = new(), normales = new();
            readonly List<Color> colores = new();
            readonly List<Vector4> acabados = new(), giros = new(), ejes = new();
            readonly List<int> triangulos = new();

            public Color color = Color.white;
            public float metal, brillo = 0.8f, luce;
            public Vector3 centro, eje = Vector3.forward;
            public float vueltas;
            /// <summary>Cuánto se le ve el dibujo del camuflaje, de 0 a 1.</summary>
            public float patron;

            public void Quieta() => vueltas = 0f;
            public void Gira(Vector3 alrededor, Vector3 delEje, float porMinuto) => (centro, eje, vueltas) = (alrededor, delEje.normalized, porMinuto);
            public void De(Color c, float m, float b, float l = 0f) => (color, metal, brillo, luce) = (c, m, b, l);

            // Vector3.normalized da cero con caras de un par de milímetros.
            internal static Vector3 Recta(Vector3 n) => n / Mathf.Max(n.magnitude, 1e-20f);

            int Punto(Vector3 p, Vector3 n, Color c)
            {
                puntos.Add(p);
                normales.Add(n);
                colores.Add(new Color(c.r, c.g, c.b, luce * 0.5f));
                acabados.Add(new Vector4(metal, brillo, patron));
                giros.Add(new Vector4(centro.x, centro.y, centro.z, vueltas));
                ejes.Add(eje);
                return puntos.Count - 1;
            }

            public void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                var n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-16f)
                    n = Vector3.Cross(c - a, d - a);
                n = Recta(n);
                var i = Punto(a, n, color);
                Punto(b, n, color);
                Punto(c, n, color);
                Punto(d, n, color);
                triangulos.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            /// <summary>Un aro de sección cuadrada. Con dientes, sobresale una marca de cada tantas, como en un reloj.</summary>
            public void Aro(Vector3 medio, Vector3 recto, float radio, float ancho, float alto, int trozos, int cadaDiente = 0, float diente = 0f, float desde = 0f, float hasta = 1f)
            {
                recto.Normalize();
                var u = Vector3.Cross(recto, Mathf.Abs(recto.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(recto, u);
                Vector3 En(float t, float r, float h) => medio + (u * Mathf.Cos(t) + w * Mathf.Sin(t)) * r + recto * h;
                var entero = hasta - desde >= 1f;
                for (var i = 0; i < trozos; i++)
                {
                    var (t0, t1) = ((desde + (hasta - desde) * i / trozos) * 2f * Mathf.PI, (desde + (hasta - desde) * (i + 1) / trozos) * 2f * Mathf.PI);
                    var fuera = radio + ancho / 2f + (cadaDiente > 0 && i % cadaDiente == 0 ? diente : 0f);
                    var (dentro, h) = (radio - ancho / 2f, alto / 2f);
                    Cara(En(t0, fuera, -h), En(t1, fuera, -h), En(t1, fuera, h), En(t0, fuera, h));
                    Cara(En(t0, dentro, h), En(t1, dentro, h), En(t1, dentro, -h), En(t0, dentro, -h));
                    Cara(En(t0, fuera, h), En(t1, fuera, h), En(t1, dentro, h), En(t0, dentro, h));
                    Cara(En(t0, dentro, -h), En(t1, dentro, -h), En(t1, fuera, -h), En(t0, fuera, -h));
                    // Los costados del diente, y los dos cortes de un arco.
                    if (cadaDiente > 0 && i % cadaDiente == 0 || !entero && (i == 0 || i == trozos - 1))
                    {
                        Cara(En(t0, dentro, -h), En(t0, fuera, -h), En(t0, fuera, h), En(t0, dentro, h));
                        Cara(En(t1, dentro, h), En(t1, fuera, h), En(t1, fuera, -h), En(t1, dentro, -h));
                    }
                }
            }

            void CaraHacia(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 hacia)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), hacia) >= 0f)
                    Cara(a, b, c, d);
                else
                    Cara(d, c, b, a);
            }

            /// <summary>Una plancha entre dos líneas, con los cantos en bisel.</summary>
            public void Plancha(IReadOnlyList<Vector3> una, IReadOnlyList<Vector3> otra, Vector3 arriba, float alto, float bisel)
            {
                var (ultima, sube) = (una.Count - 1, arriba * alto);
                var techo = Enumerable.Range(0, una.Count).Select(i =>
                {
                    var adentro = (otra[i] - una[i]).normalized * Mathf.Min(bisel, Vector3.Distance(una[i], otra[i]) * 0.45f);
                    var largo = (una[Mathf.Min(i + 1, ultima)] - una[Mathf.Max(i - 1, 0)]).normalized * (i == 0 ? bisel : i == ultima ? -bisel : 0f);
                    return (a: una[i] + adentro + largo + sube, b: otra[i] - adentro + largo + sube);
                }).ToArray();
                for (var i = 0; i < ultima; i++)
                {
                    CaraHacia(techo[i].a, techo[i + 1].a, techo[i + 1].b, techo[i].b, arriba);
                    CaraHacia(una[i], una[i + 1], techo[i + 1].a, techo[i].a, una[i] - otra[i] + arriba * 1e-4f);
                    CaraHacia(otra[i], otra[i + 1], techo[i + 1].b, techo[i].b, otra[i] - una[i] + arriba * 1e-4f);
                }
                CaraHacia(una[0], otra[0], techo[0].b, techo[0].a, una[0] - una[1]);
                CaraHacia(una[ultima], otra[ultima], techo[ultima].b, techo[ultima].a, una[ultima] - una[ultima - 1]);
            }

            /// <summary>Un aro alrededor del cañón, sin la parte que pasaría de una altura.</summary>
            public void AroBajo(Vector3 medio, float radio, float ancho, float alto, int trozos, float techo)
            {
                var cabe = (techo - medio.y) / (radio + ancho / 2f);
                // Si casi no cabe quedaría una U abierta con las puntas al aire: mejor sin aro.
                if (cabe < 0.62f)
                    return;
                if (cabe >= 1f)
                {
                    Aro(medio, Vector3.forward, radio, ancho, alto, trozos);
                    return;
                }
                // Con el eje hacia delante, Aro empieza en -X y sube: se busca el arco que queda por debajo.
                var u = Vector3.Cross(Vector3.forward, Vector3.up).normalized;
                var w = Vector3.Cross(Vector3.forward, u);
                var arriba = Mathf.Atan2(Vector3.Dot(Vector3.up, w), Vector3.Dot(Vector3.up, u)) / (2f * Mathf.PI);
                var hueco = Mathf.Acos(Mathf.Clamp(cabe, -1f, 1f)) / (2f * Mathf.PI);
                Aro(medio, Vector3.forward, radio, ancho, alto, trozos, 0, 0f, arriba + hueco, arriba + 1f - hueco);
            }

            /// <summary>Una varilla que sigue unos puntos y puede afinarse.</summary>
            public void Varilla(IReadOnlyList<Vector3> camino, Func<float, float> grueso, int lados)
            {
                Vector3[] antes = null;
                var lado = Vector3.zero;
                for (var i = 0; i < camino.Count; i++)
                {
                    var hacia = (camino[Mathf.Min(i + 1, camino.Count - 1)] - camino[Mathf.Max(i - 1, 0)]).normalized;
                    lado = lado == Vector3.zero ? Vector3.Cross(hacia, Mathf.Abs(hacia.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                        : Vector3.ProjectOnPlane(lado, hacia).normalized;
                    var otro = Vector3.Cross(hacia, lado);
                    var r = grueso(i / (camino.Count - 1f));
                    var aro = Enumerable.Range(0, lados).Select(k => camino[i] + (lado * Mathf.Cos(2f * Mathf.PI * k / lados) + otro * Mathf.Sin(2f * Mathf.PI * k / lados)) * r).ToArray();
                    if (antes != null)
                    {
                        for (var k = 0; k < lados; k++)
                            Cara(antes[k], antes[(k + 1) % lados], aro[(k + 1) % lados], aro[k]);
                    }
                    antes = aro;
                }
            }

            /// <summary>Una varilla lisa que cambia de color por el camino: cuernos, garras y colas.</summary>
            public void VarillaPintada(IReadOnlyList<Vector3> camino, Func<float, float> grueso, int lados, Action<float> pinta)
            {
                var lado = Vector3.zero;
                var primero = puntos.Count;
                for (var i = 0; i < camino.Count; i++)
                {
                    var t = i / (camino.Count - 1f);
                    var hacia = (camino[Mathf.Min(i + 1, camino.Count - 1)] - camino[Mathf.Max(i - 1, 0)]).normalized;
                    lado = lado == Vector3.zero ? Vector3.Cross(hacia, Mathf.Abs(hacia.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                        : Vector3.ProjectOnPlane(lado, hacia).normalized;
                    var otro = Vector3.Cross(hacia, lado);
                    pinta(t);
                    for (var k = 0; k <= lados; k++)
                    {
                        var n = lado * Mathf.Cos(2f * Mathf.PI * k / lados) + otro * Mathf.Sin(2f * Mathf.PI * k / lados);
                        Punto(camino[i] + n * grueso(t), n, color);
                    }
                }
                for (var i = 0; i + 1 < camino.Count; i++)
                {
                    for (var k = 0; k < lados; k++)
                    {
                        var a = primero + i * (lados + 1) + k;
                        triangulos.AddRange(new[] { a, a + 1, a + lados + 2, a, a + lados + 2, a + lados + 1 });
                    }
                }
            }

            /// <summary>
            /// Una figura tallada: se rodea su eje y desde fuera se busca dónde empieza. Lo de fuera de la figura da positivo.
            /// </summary>
            /// <param name="frente">Hacia dónde mira, que es donde más puntos hacen falta.</param>
            /// <param name="pinta">Elige color y acabado con el sitio y hacia dónde mira la superficie, medidos en la figura.</param>
            public void Talla(Func<Vector3, float> figura, Vector3 de, Vector3 a, float radio, int largos, int alrededor, Pose donde, float talla, Vector3 frente, Action<Vector3, Vector3> pinta)
            {
                var largo = (a - de).normalized;
                var u = Vector3.ProjectOnPlane(frente, largo).normalized;
                var w = Vector3.Cross(largo, u);
                var paso = radio * 0.004f;
                var primero = puntos.Count;
                var tocados = new bool[(largos + 1) * (alrededor + 1)];
                for (var i = 0; i <= largos; i++)
                {
                    var eje = Vector3.Lerp(de, a, i / (float)largos);
                    for (var k = 0; k <= alrededor; k++)
                    {
                        var s = 2f * k / alrededor - 1f;
                        var angulo = Mathf.PI * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 1.3f);
                        var d = u * Mathf.Cos(angulo) + w * Mathf.Sin(angulo);
                        var (fuera, dentro) = (radio, 0f);
                        var toca = false;
                        for (var j = 1; j <= 70 && !toca; j++)
                        {
                            var r = radio * (1f - j / 70f);
                            if (figura(eje + d * r) < 0f)
                                (toca, dentro) = (true, r);
                            else
                                fuera = r;
                        }
                        for (var j = 0; toca && j < 9; j++)
                        {
                            var r = (fuera + dentro) / 2f;
                            if (figura(eje + d * r) < 0f)
                                dentro = r;
                            else
                                fuera = r;
                        }
                        var q = eje + d * (toca ? dentro : 0f);
                        var n = new Vector3(figura(q + Vector3.right * paso) - figura(q - Vector3.right * paso), figura(q + Vector3.up * paso) - figura(q - Vector3.up * paso),
                            figura(q + Vector3.forward * paso) - figura(q - Vector3.forward * paso));
                        n = n.sqrMagnitude > 1e-14f ? n.normalized : d;
                        pinta(q, n);
                        tocados[i * (alrededor + 1) + k] = toca;
                        Punto(donde.position + donde.rotation * (q * talla), donde.rotation * n, color);
                    }
                }
                for (var i = 0; i < largos; i++)
                {
                    for (var k = 0; k < alrededor; k++)
                    {
                        var (x, y) = (i * (alrededor + 1) + k, (i + 1) * (alrededor + 1) + k);
                        if (!tocados[x] && !tocados[x + 1] && !tocados[y] && !tocados[y + 1])
                            continue;
                        var b = primero;
                        triangulos.AddRange(new[] { b + x, b + x + 1, b + y + 1, b + x, b + y + 1, b + y });
                    }
                }
            }

            /// <summary>Va y viene en vez de dar vueltas: alas y antenas. Solo en los personajes, que guardan los números enteros.</summary>
            public void Bate(Vector3 alrededor, Vector3 delEje, float grados, float porSegundo) => (centro, eje, vueltas) = (alrededor, delEje.normalized, 1000f * Mathf.Round(porSegundo * 20f) + grados);

            /// <summary>Una superficie de puntos con las dos caras: un ala, una cinta.</summary>
            public void Paño(int largos, int anchos, Func<float, float, Vector3> en, Action<float, float> pinta)
            {
                foreach (var signo in new[] { 1f, -1f })
                {
                    var primero = puntos.Count;
                    for (var i = 0; i <= largos; i++)
                    for (var k = 0; k <= anchos; k++)
                    {
                        var (a, b) = (i / (float)largos, k / (float)anchos);
                        const float e = 0.01f;
                        var n = Recta(Vector3.Cross(en(Mathf.Min(a + e, 1f), b) - en(Mathf.Max(a - e, 0f), b), en(a, Mathf.Min(b + e, 1f)) - en(a, Mathf.Max(b - e, 0f)))) * signo;
                        pinta(a, b);
                        Punto(en(a, b) + n * 0.0008f, n, color);
                    }
                    for (var i = 0; i < largos; i++)
                    for (var k = 0; k < anchos; k++)
                    {
                        var a = primero + i * (anchos + 1) + k;
                        var (b, c, d) = (a + 1, a + anchos + 1, a + anchos + 2);
                        triangulos.AddRange(signo > 0f ? new[] { a, c, d, a, d, b } : new[] { a, d, c, a, b, d });
                    }
                }
            }

            /// <summary>Una bola lisa, con el color de cada altura: así salen las franjas de un planeta.</summary>
            public void Bola(Vector3 medio, float radio, int vuelta, Func<float, Color> franjas = null)
            {
                var alto = vuelta / 2;
                var primero = puntos.Count;
                for (var y = 0; y <= alto; y++)
                {
                    for (var x = 0; x <= vuelta; x++)
                    {
                        var (a, b) = (Mathf.PI * y / alto, 2f * Mathf.PI * x / vuelta);
                        var n = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                        Punto(medio + n * radio, n, franjas?.Invoke(y / (float)alto) ?? color);
                    }
                }
                for (var y = 0; y < alto; y++)
                {
                    for (var x = 0; x < vuelta; x++)
                    {
                        var i = primero + y * (vuelta + 1) + x;
                        triangulos.AddRange(new[] { i, i + 1, i + vuelta + 2, i, i + vuelta + 2, i + vuelta + 1 });
                    }
                }
            }

            /// <summary>Una gema de ocho caras.</summary>
            public void Gema(Vector3 medio, Vector3 punta, float largo, float ancho)
            {
                punta.Normalize();
                var u = Vector3.Cross(punta, Mathf.Abs(punta.y) < 0.9f ? Vector3.up : Vector3.right).normalized * ancho;
                var w = Vector3.Cross(punta, u);
                var cintura = new[] { u, w, -u, -w };
                for (var k = 0; k < 4; k++)
                {
                    var (a, b) = (medio + cintura[k], medio + cintura[(k + 1) % 4]);
                    Cara(a, b, medio + punta * largo, medio + punta * largo);
                    Cara(b, a, medio - punta * largo, medio - punta * largo);
                }
            }

            /// <summary>Un cristal afilado que nace en una superficie: encendido en la raíz y oscuro en la punta.</summary>
            public void Cristal(Vector3 raiz, Vector3 hacia, float largo, float ancho, Color dentro, Color fuera)
            {
                hacia.Normalize();
                var u = Vector3.Cross(hacia, Mathf.Abs(hacia.y) < 0.9f ? Vector3.up : Vector3.right).normalized * ancho;
                var w = Vector3.Cross(hacia, u) * 0.6f;
                var cintura = new[] { u, w, -u, -w }.Select(d => raiz + hacia * (largo * 0.32f) + d).ToArray();
                var (punta, fondo) = (raiz + hacia * largo, raiz - hacia * (largo * 0.12f));
                for (var k = 0; k < 4; k++)
                {
                    var (a, b) = (cintura[k], cintura[(k + 1) % 4]);
                    foreach (var (x, y, z, alta) in new[] { (a, b, punta, true), (b, a, fondo, false) })
                    {
                        var n = Recta(Vector3.Cross(y - x, z - x));
                        De(dentro, 0.4f, 0.95f, 0.26f);
                        var i = Punto(x, n, color);
                        Punto(y, n, color);
                        De(alta ? fuera : dentro, alta ? 0.8f : 0f, 0.95f, alta ? 0f : 0.7f);
                        Punto(z, n, color);
                        triangulos.AddRange(new[] { i, i + 1, i + 2 });
                    }
                }
            }

            /// <summary>El resplandor de una luz. Va en su propia malla.</summary>
            /// <param name="asoma">Cuánto se acerca a la cámara, en partes de su radio.</param>
            public void Halo(Vector3 medio, float radio, Color c, float fuerza, float asoma = 0.35f)
            {
                var i = puntos.Count;
                foreach (var (x, y) in new[] { (-1f, -1f), (-1f, 1f), (1f, 1f), (1f, -1f) })
                {
                    puntos.Add(medio);
                    normales.Add(new Vector3(asoma, 0f, 0f));
                    colores.Add(new Color(c.r, c.g, c.b, fuerza));
                    acabados.Add(new Vector4(x, y, radio, i * 0.37f % 1f));
                    giros.Add(new Vector4(centro.x, centro.y, centro.z, vueltas));
                    ejes.Add(eje);
                }
                triangulos.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            public int Puntos => puntos.Count;

            struct Compacto
            {
                public short x, y, z, w;
                public sbyte nx, ny, nz, nw;
                public Color32 color, acabado;
                public ushort cx, cy, cz, vueltas;
                public sbyte ex, ey, ez, ew;
            }

            /// <summary>La malla con cada punto en 32 bytes. Todo está a menos de un metro del origen del arma.</summary>
            public Mesh Compacta(string nombre)
            {
                static short Corto(float v) => (short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f);
                static sbyte Mini(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);
                var datos = new Compacto[puntos.Count];
                for (var i = 0; i < datos.Length; i++)
                {
                    var (p, n, g, e, a) = (puntos[i], normales[i], giros[i], ejes[i], acabados[i]);
                    datos[i] = new Compacto
                    {
                        x = Corto(p.x), y = Corto(p.y), z = Corto(p.z), nx = Mini(n.x), ny = Mini(n.y), nz = Mini(n.z), color = colores[i], acabado = new Color(a.x, a.y, a.z, a.w),
                        cx = Mathf.FloatToHalf(g.x), cy = Mathf.FloatToHalf(g.y), cz = Mathf.FloatToHalf(g.z), vueltas = Mathf.FloatToHalf(g.w), ex = Mini(e.x), ey = Mini(e.y), ez = Mini(e.z)
                    };
                }
                var malla = new Mesh { name = nombre };
                malla.SetVertexBufferParams(datos.Length, MallaGuardada.Formato);
                const MeshUpdateFlags sinMirar = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
                malla.SetVertexBufferData(datos, 0, 0, datos.Length, 0, sinMirar);
                var caja = new Bounds(puntos[0], Vector3.zero);
                foreach (var punto in puntos)
                    caja.Encapsulate(punto);
                caja.Expand(0.08f);
                if (datos.Length > 65000)
                    throw new InvalidOperationException($"{nombre}: demasiados puntos, {datos.Length}");
                malla.SetIndexBufferParams(triangulos.Count, IndexFormat.UInt16);
                malla.SetIndexBufferData(triangulos.ConvertAll(i => (ushort)i), 0, 0, triangulos.Count, sinMirar);
                malla.subMeshCount = 1;
                malla.SetSubMesh(0, new SubMeshDescriptor(0, triangulos.Count) { bounds = caja, vertexCount = datos.Length }, sinMirar);
                malla.bounds = caja;
                return malla;
            }

            public Mesh Malla(string nombre)
            {
                var malla = new Mesh { name = nombre };
                malla.SetVertices(puntos);
                malla.SetNormals(normales);
                malla.SetColors(colores.Select(c => (Color32)c).ToList());
                malla.SetUVs(0, acabados);
                malla.SetUVs(1, giros);
                malla.SetUVs(2, ejes);
                malla.SetTriangles(triangulos, 0);
                var caja = malla.bounds;
                caja.Expand(0.08f);
                malla.bounds = caja;
                return malla;
            }
        }

        /// <summary>El arma por dentro del editor: dónde está su superficie, para apoyar las piezas en ella.</summary>
        sealed class Medida
        {
            readonly List<Vector3[]> caras = new();
            public readonly Vector3 boca;
            public readonly float mira;
            public readonly Pose izquierda;
            public readonly Transform cargador;

            /// <summary>Las armas cortas se sujetan con las dos manos en la empuñadura y no tienen culata.</summary>
            public bool Corta => izquierda.position.z < 0.05f;
            /// <summary>La altura que ninguna pieza puede pasar.</summary>
            public float Techo => mira - 0.017f;
            /// <summary>Desde dónde mirar hacia abajo para dar con la culata y no con el visor de aumento.</summary>
            public float Encima => mira - boca.y > 0.09f ? boca.y + 0.045f : 0.5f;

            public Medida(Transform arma, bool soloCargador)
            {
                boca = arma.Find("Fogonazo").localPosition;
                mira = arma.Find("Visor").localPosition.y;
                izquierda = arma.GetComponent<AgarreArma>().izquierda.muneca;
                cargador = arma.Find("Cargador");
                foreach (var pieza in arma.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (pieza.transform.IsChildOf(arma.Find("Visor")) || pieza.transform.IsChildOf(arma.Find("Fogonazo")))
                        continue;
                    if ((cargador != null && pieza.transform.IsChildOf(cargador)) != soloCargador)
                        continue;
                    var paso = arma.worldToLocalMatrix * pieza.transform.localToWorldMatrix;
                    var puntos = pieza.sharedMesh.vertices.Select(p => paso.MultiplyPoint3x4(p)).ToArray();
                    var lista = pieza.sharedMesh.triangles;
                    for (var i = 0; i < lista.Length; i += 3)
                        caras.Add(new[] { puntos[lista[i]], puntos[lista[i + 1]], puntos[lista[i + 2]] });
                }
            }

            /// <summary>Lo primero que se toca al venir de fuera, o null si por ahí no hay arma.</summary>
            public Vector3? Toca(Vector3 desde, Vector3 hacia)
            {
                var cerca = float.MaxValue;
                foreach (var t in caras)
                {
                    var (e1, e2) = (t[1] - t[0], t[2] - t[0]);
                    var p = Vector3.Cross(hacia, e2);
                    var det = Vector3.Dot(e1, p);
                    if (Mathf.Abs(det) < 1e-12f)
                        continue;
                    var s = desde - t[0];
                    var u = Vector3.Dot(s, p) / det;
                    if (u < 0f || u > 1f)
                        continue;
                    var q = Vector3.Cross(s, e1);
                    var v = Vector3.Dot(hacia, q) / det;
                    if (v < 0f || u + v > 1f)
                        continue;
                    var d = Vector3.Dot(e2, q) / det;
                    if (d > 0f && d < cerca)
                        cerca = d;
                }
                return cerca < float.MaxValue ? desde + hacia * cerca : null;
            }

            /// <param name="cual">-1 el costado izquierdo, 1 el derecho.</param>
            public Vector3? Costado(float cual, float y, float z) => Toca(new Vector3(cual * 0.4f, y, z), Vector3.left * cual);

            public float Grueso(float z) => Enumerable.Range(0, 12).Select(k => Quaternion.Euler(0f, 0f, k * 30f) * Vector3.right)
                .Select(d => Toca(new Vector3(boca.x, boca.y, z) + d * 0.4f, -d)).Where(p => p != null)
                .Select(p => Vector2.Distance(p.Value, boca)).DefaultIfEmpty(0.01f).Max();
        }

        // --- Galaxia: el taller de un astrónomo montado en el arma ------------------------------------

        static readonly Color Laton = new(0.78f, 0.46f, 0.15f), Oscuro = new(0.075f, 0.065f, 0.13f), Plata = new(0.62f, 0.66f, 0.78f), Sol = new(1f, 0.86f, 0.5f), Nebulosa = new(0.62f, 0.4f, 1f), Turquesa = new(0.3f, 0.9f, 1f), Amatista = new(0.48f, 0.16f, 1f);

        static Func<float, Color> Franjas(Color a, Color b, int cuantas) => t => Color.Lerp(a, b, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * cuantas));

        static readonly (Color a, Color b)[] Planetas =
        {
            (new(0.2f, 0.55f, 0.85f), new(0.75f, 0.92f, 1f)), (new(0.75f, 0.3f, 0.15f), new(0.95f, 0.65f, 0.4f)),
            (new(0.45f, 0.25f, 0.75f), new(0.85f, 0.65f, 1f)), (new(0.15f, 0.6f, 0.45f), new(0.65f, 0.95f, 0.7f))
        };

        static void Galaxia(Medida arma, Pieza p, Pieza halos)
        {
            var punta = new Punta(arma);
            var mano = punta.desde;
            var fin = arma.boca.z;

            // Los aros inclinados de la boca: dan vueltas alrededor del cañón sin llegar a tocarlo.
            var z = Mathf.Max(mano + 0.06f, fin - 0.1f);
            var grueso = arma.Grueso(z);
            var medio = new Vector3(arma.boca.x, arma.boca.y, z);
            // Por arriba tienen que quedar por debajo de la mira.
            var tope = Mathf.Min(0.046f, arma.mira - arma.boca.y - 0.024f);
            p.Quieta();
            p.De(Laton, 1f, 0.82f);
            foreach (var donde in new[] { -0.032f, 0.032f })
                p.AroBajo(medio + Vector3.forward * donde, grueso + 0.003f, 0.007f, 0.008f, 20, arma.Techo);
            for (var k = 0; k < 3 && !punta.cuelga; k++)
            {
                var inclinado = Quaternion.AngleAxis(120f * k, Vector3.forward) * Quaternion.AngleAxis(18f + 5f * k, Vector3.right) * Vector3.forward;
                var radio = Mathf.Lerp(grueso + 0.012f, tope, (k + 1) / 3f);
                var ritmo = (k % 2 == 0 ? 1f : -1f) * (26f - 6f * k);
                p.Gira(medio, Vector3.forward, ritmo);
                p.De(k == 1 ? Oscuro : Laton, 1f, 0.85f);
                p.Aro(medio, inclinado, radio, 0.0028f, 0.0045f, 24, k == 1 ? 3 : 0, 0.0018f);
                var brazo = Vector3.Cross(inclinado, Vector3.up).normalized * radio;
                p.De(Color.white, 0f, 0.75f);
                p.Bola(medio + brazo, 0.0062f - 0.0009f * k, 10, Franjas(Planetas[k].a, Planetas[k].b, 7 + 2 * k));
                p.De(new Color(1f, 0.95f, 0.8f), 0f, 0.6f, 1f);
                p.Bola(medio - brazo, 0.0026f, 8);
                halos.Gira(medio, Vector3.forward, ritmo);
                halos.Halo(medio - brazo, 0.014f, Sol, 0.7f);
                halos.Halo(medio + brazo, 0.013f, Planetas[k].a, 0.35f);
            }

            // Dos cintas de luz que suben en espiral por el cañón.
            p.Quieta();
            halos.Quieta();
            for (var k = 0; k < 2; k++)
            {
                var camino = new List<Vector3>();
                for (var i = 0; i <= 30; i++)
                {
                    var ahi = Mathf.Lerp(mano, z - 0.036f, i / 30f);
                    var hacia = Quaternion.Euler(0f, 0f, 360f * 1.4f * i / 30f + 180f * k) * Vector3.up;
                    var centro = new Vector3(arma.boca.x, arma.boca.y, ahi);
                    // Pegada a la superficie; en los huecos sigue por donde iba.
                    var lejos = arma.Toca(centro + hacia * 0.3f, -hacia) is { } toca ? Mathf.Max(0f, Vector3.Dot(toca - centro, hacia)) : 0f;
                    camino.Add(centro + hacia * (Mathf.Max(lejos, 0.008f) + 0.0012f));
                }
                for (var vez = 0; vez < 2; vez++)
                    camino = camino.Select((c, i) => i == 0 || i == camino.Count - 1 ? c : (camino[i - 1] + c * 2f + camino[i + 1]) / 4f).ToList();
                p.De(k == 0 ? Turquesa : Nebulosa, 0f, 0.7f, 0.9f);
                p.Varilla(camino, t => 0.0018f * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.12f, 0.9f, t)), 3);
            }

            // Una luna creciente bajo la boca, con el canto de dentro encendido. Se abre hacia arriba para no tapar la mira.
            foreach (var (ancho, bajo, color, luce) in new[] { (0.036f, 0f, new Color(0.13f, 0.14f, 0.25f), 0f), (0.007f, 0.0015f, Turquesa, 0.9f) })
            {
                var (dentro, fuera) = (new List<Vector3>(), new List<Vector3>());
                for (var i = 0; i <= 22; i++)
                {
                    var (t, a) = (i / 22f, Mathf.Lerp(-205f, 12f, i / 22f) * Mathf.Deg2Rad);
                    var hacia = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a));
                    dentro.Add(medio + hacia * (tope + 0.006f + bajo));
                    fuera.Add(medio + hacia * (tope + 0.006f + bajo + Mathf.Max(0.0012f, ancho * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.02f, 0.98f, t)), 1.3f))));
                }
                p.De(color, luce > 0f ? 0f : 1f, 0.9f, luce);
                foreach (var cual in new[] { -1f, 1f })
                    p.Plancha(dentro, fuera, Vector3.right * cual, luce > 0f ? 0.0042f : 0.0034f, 0.0022f);
            }
            halos.Halo(medio + Vector3.down * (tope + 0.01f), 0.03f, Turquesa, 0.45f);

            // Dos puñales de cristal a los lados de la boca, echados hacia atrás.
            foreach (var cual in new[] { -1f, 1f })
            {
                var raiz = medio + new Vector3(cual * (grueso + 0.002f), -0.004f, -0.034f);
                p.Cristal(raiz, new Vector3(cual * (arma.Corta ? 1f : 0.42f), arma.Corta ? -0.25f : 0.1f, -1f), arma.Corta ? 0.045f : 0.075f, 0.0085f, Amatista, Oscuro);
                p.Cristal(raiz + new Vector3(0f, -0.009f, 0.004f), new Vector3(cual * (arma.Corta ? 1f : 0.55f), arma.Corta ? -1f : -0.45f, -1f), arma.Corta ? 0.035f : 0.05f, 0.0065f, Turquesa, Oscuro);
                halos.Halo(raiz, 0.03f, Nebulosa, 0.5f);
            }
            // Una cresta de cristales bajo la culata, cada vez más largos.
            for (var k = 0; k < 7; k++)
            {
                if (arma.Toca(new Vector3(arma.boca.x + (k % 2 == 0 ? 0.005f : -0.005f), -0.5f, -0.115f - 0.022f * k), Vector3.up) is not { } raiz)
                    continue;
                var largo = 0.03f + 0.0075f * k + (k % 2 == 0 ? 0.012f : 0f);
                p.Cristal(raiz, new Vector3(k % 2 == 0 ? 0.12f : -0.16f, -1f, -0.85f), largo, 0.0055f + 0.0009f * k, k % 3 == 1 ? Turquesa : Amatista, Oscuro);
                if (k % 2 == 0)
                    halos.Halo(raiz + Vector3.down * 0.006f, 0.032f, Nebulosa, 0.45f);
            }

            // Un planetario en cada costado, con su estrella en medio y un planeta en cada aro.
            foreach (var cual in new[] { -1f, 1f })
            {
                var fuera = Vector3.right * cual;
                var sitio = arma.Costado(cual, arma.boca.y - 0.012f, 0.1f) ?? new Vector3(cual * 0.02f, arma.boca.y - 0.012f, 0.1f);
                // Que se apoye en lo que más sobresale debajo de él.
                sitio.x = cual * new[] { (-0.02f, 0f), (0.02f, 0f), (0f, -0.02f), (0f, 0.02f), (0f, 0f) }
                    .Select(d => arma.Costado(cual, sitio.y + d.Item1, sitio.z + d.Item2)).Where(t => t != null).Select(t => t.Value.x * cual).DefaultIfEmpty(0.02f).Max();
                p.Quieta();
                halos.Quieta();
                p.De(new Color(0.03f, 0.03f, 0.07f), 0.4f, 0.9f);
                p.Aro(sitio + fuera * 0.001f, fuera, 0.0165f, 0.033f, 0.003f, 24);
                p.De(Laton, 1f, 0.85f);
                p.Aro(sitio + fuera * 0.003f, fuera, 0.0345f, 0.0045f, 0.008f, 36, 3, 0.0028f);
                p.De(Sol, 0f, 0.6f, 1f);
                p.Bola(sitio + fuera * 0.0055f, 0.0068f, 12);
                halos.Halo(sitio + fuera * 0.008f, 0.034f, Sol, 0.95f);
                for (var k = 0; k < 3; k++)
                {
                    var radio = 0.0125f + 0.0072f * k;
                    var ritmo = cual * (34f - 9f * k);
                    var angulo = Quaternion.AngleAxis(140f * k + 40f, fuera) * Vector3.up;
                    var alto = sitio + fuera * (0.0045f + 0.0012f * k);
                    p.Gira(sitio, fuera, ritmo);
                    p.De(Laton, 1f, 0.8f);
                    p.Aro(alto, fuera, radio, 0.0012f, 0.0016f, 18);
                    p.De(Color.white, 0f, 0.75f);
                    p.Bola(alto + angulo * radio + fuera * 0.001f, 0.0033f + 0.0008f * k, 10, Franjas(Planetas[(k + 1) % 4].a, Planetas[(k + 1) % 4].b, 6 + k));
                    if (k == 2)
                    {
                        p.De(new Color(1f, 0.8f, 0.5f), 0f, 0.8f, 0.35f);
                        p.Aro(alto + angulo * radio + fuera * 0.001f, fuera + angulo * 0.6f, 0.0078f, 0.0026f, 0.0006f, 20);
                    }
                    halos.Gira(sitio, fuera, ritmo);
                    halos.Halo(alto + angulo * radio, 0.011f, Planetas[(k + 1) % 4].a, 0.3f);
                }

                p.Quieta();
                halos.Quieta();
                // Las fases de la luna sobre una plancha oscura, de la culata a la mano.
                Vector3 EnCajon(float bajoElTecho, float ahi) => new(sitio.x + cual * 0.0008f, (arma.Toca(new Vector3(arma.boca.x, arma.Encima, ahi), Vector3.down)?.y ?? arma.boca.y + 0.03f) - bajoElTecho, ahi);
                var (delante, detras) = (arma.izquierda.position.z - 0.03f, -0.035f);
                var filas = Enumerable.Range(0, 9).Select(i => Mathf.Lerp(detras, delante, i / 8f)).ToArray();
                var techo = filas.Min(f => EnCajon(0.004f, f).y);
                // Con un visor de aumento encima, el cajón se mide desde dentro y sale el suelo en lugar del techo.
                if (techo < arma.boca.y)
                    techo = arma.boca.y + 0.026f;
                Vector3[] Linea(float baja, float diente) => filas.Select((f, i) => new Vector3(sitio.x + cual * 0.0008f, techo - baja - (i % 2 == 0 ? diente : 0f), f)).ToArray();
                if (!arma.Corta)
                {
                    p.De(Oscuro, 1f, 0.9f);
                    p.Plancha(Linea(0f, 0f), Linea(0.0165f, 0.0035f), fuera, 0.004f, 0.0018f);
                    p.De(Laton, 1f, 0.85f);
                    p.Plancha(Linea(-0.0018f, 0f), Linea(0.0004f, 0f), fuera, 0.0052f, 0.0006f);
                }
                for (var k = 1; k < 6; k++)
                {
                    if (arma.Corta)
                        break;
                    var luna = new Vector3(sitio.x + cual * 0.0048f, techo - 0.0088f, Mathf.Lerp(detras + 0.014f, delante - 0.014f, k / 6f));
                    var radio = k == 3 ? 0.0062f : 0.005f;
                    p.De(Laton, 1f, 0.85f);
                    p.Aro(luna, fuera, radio + 0.0008f, 0.0011f, 0.0014f, 9);
                    // De nueva a llena y otra vez a nueva: la parte encendida va de un borde al otro.
                    var llena = 1f - Mathf.Abs(k - 3) / 3.4f;
                    var (borde, sombra) = (new List<Vector3>(), new List<Vector3>());
                    for (var i = 0; i <= 8; i++)
                    {
                        var a = Mathf.PI * (i / 8f - 0.5f);
                        var (lado, y) = (k <= 3 ? 1f : -1f, Mathf.Sin(a) * radio);
                        borde.Add(luna + new Vector3(0f, y, lado * Mathf.Cos(a) * radio));
                        sombra.Add(luna + new Vector3(0f, y, lado * Mathf.Cos(a) * radio * (1f - 2f * llena)));
                    }
                    p.De(new Color(0.75f, 0.88f, 1f), 0f, 0.5f, 0.95f);
                    p.Plancha(borde, sombra, fuera, 0.0008f, 0.0004f);
                    halos.Halo(luna + fuera * 0.002f, 0.009f + 0.008f * llena, new Color(0.5f, 0.7f, 1f), 0.2f + 0.45f * llena);
                }

                // En la culata, cantoneras oscuras y un planeta con anillo medio hundido en la madera.
                var zs = Enumerable.Range(0, 8).Select(i => Mathf.Lerp(-0.075f, -0.262f, i / 7f)).ToArray();
                foreach (var arriba in new[] { true, false })
                {
                    var canto = zs.Select(f => (EnCulata(arma, cual, arriba ? 1.18f : -0.18f, f), EnCulata(arma, cual, arriba ? 0.86f : 0.14f, f))).ToArray();
                    foreach (var tramo in Seguidos(canto))
                    {
                        p.De(Oscuro, 1f, 0.9f);
                        p.Plancha(tramo.Select(l => l.a).ToArray(), tramo.Select(l => l.b).ToArray(), fuera, 0.0035f, 0.0016f);
                        p.De(Laton, 1f, 0.85f);
                        p.Varilla(tramo.Select(l => l.b + fuera * 0.0016f).ToArray(), _ => 0.0011f, 4);
                    }
                }
                if (Maciza(arma, cual, 0.5f, -0.215f, 0.013f) is { } mundo)
                {
                    p.Gira(mundo, new Vector3(0f, 1f, 0.25f), 9f);
                    p.De(Color.white, 0f, 0.8f);
                    p.Bola(mundo, 0.0165f, 16, Franjas(Planetas[2].a, Planetas[1].b, 9));
                    p.Quieta();
                    p.De(new Color(1f, 0.78f, 0.45f), 0f, 0.8f, 0.4f);
                    p.Aro(mundo, new Vector3(cual * 0.45f, 1f, 0.25f), 0.0255f, 0.007f, 0.0007f, 24);
                    halos.Halo(mundo + fuera * 0.012f, 0.045f, Nebulosa, 0.4f);
                }

                // Y una constelación que lleva hasta él.
                var estrellas = new[] { (0.35f, -0.085f), (0.72f, -0.105f), (0.3f, -0.13f), (0.62f, -0.155f), (0.42f, -0.18f) }
                    .Select(e => EnCulata(arma, cual, e.Item1, e.Item2)).Where(e => e != null).Select(e => e.Value + fuera * 0.0018f).ToArray();
                p.De(Laton, 1f, 0.8f);
                for (var i = 0; i + 1 < estrellas.Length; i++)
                    if ((estrellas[i] - estrellas[i + 1]).magnitude < 0.05f)
                        p.Varilla(new[] { estrellas[i], estrellas[i + 1] }, _ => 0.0011f, 4);
                for (var i = 0; i < estrellas.Length; i++)
                {
                    p.De(i % 2 == 0 ? Turquesa : Sol, 0f, 0.9f, 0.9f);
                    p.Gema(estrellas[i], fuera, 0.004f, 0.0045f);
                    halos.Halo(estrellas[i] + fuera * 0.003f, 0.017f, i % 2 == 0 ? Turquesa : Sol, 0.6f);
                }
            }
        }

        // A qué altura de la culata, de 0 abajo a 1 arriba.
        static Vector3? EnCulata(Medida arma, float cual, float alto, float z)
        {
            var (abajo, arriba) = (arma.Toca(new Vector3(arma.boca.x, -0.5f, z), Vector3.up), arma.Toca(new Vector3(arma.boca.x, arma.Encima, z), Vector3.down));
            return abajo == null || arriba == null ? null : arma.Costado(cual, Mathf.Lerp(abajo.Value.y, arriba.Value.y, Mathf.Lerp(0.15f, 0.85f, alto)), z);
        }

        /// <summary>Los trozos seguidos de una tira a lo largo de la culata: donde falta culata o da un salto, se corta.</summary>
        static IEnumerable<(Vector3 a, Vector3 b)[]> Seguidos((Vector3? a, Vector3? b)[] tira)
        {
            var tramo = new List<(Vector3 a, Vector3 b)>();
            foreach (var par in tira.Append((null, null)))
            {
                var sigue = par.a != null && par.b != null && (par.a.Value - par.b.Value).magnitude < 0.045f;
                if (sigue && (tramo.Count == 0 || (par.a.Value - tramo[^1].a).magnitude < 0.036f && (par.b.Value - tramo[^1].b).magnitude < 0.036f))
                {
                    tramo.Add((par.a.Value, par.b.Value));
                    continue;
                }
                if (tramo.Count >= 4)
                    yield return tramo.ToArray();
                tramo.Clear();
                if (sigue)
                    tramo.Add((par.a.Value, par.b.Value));
            }
        }

        /// <summary>Un sitio de la culata con material alrededor, para apoyar una pieza. Null si ahí hay un hueco.</summary>
        static Vector3? Maciza(Medida arma, float cual, float alto, float z, float radio)
        {
            if (EnCulata(arma, cual, alto, z) is not { } sitio)
                return null;
            var alrededor = new[] { (radio, 0f), (-radio, 0f), (0f, radio), (0f, -radio) }.Select(d => arma.Costado(cual, sitio.y + d.Item1, sitio.z + d.Item2)).Count(t => t != null && Mathf.Abs(t.Value.x - sitio.x) < 0.012f);
            return alrededor >= 3 ? sitio : null;
        }

        // --- Montaje -----------------------------------------------------------------------------------

        [MenuItem("LightWars/Preparar relieves")]
        public static void Preparar()
        {
            Directory.CreateDirectory(Destino);
            AssetDatabase.DeleteAsset(Destino + "relieve.mat");
            var halo = Guardar(new Material(Shader.Find("LightWars/Halo")), "halo.mat");
            var elegidas = Environment.GetEnvironmentVariable("ARMAS")?.Split(',');
            var cuales = Environment.GetEnvironmentVariable("CAMU")?.Split(',') ?? Hechos.Keys.ToArray();
            var piezas = cuales.ToDictionary(c => c, c =>
            {
                // Las piezas talladas llevan encima el dibujo del camuflaje, con su misma luz.
                var arma = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Resources/Camuflajes/{c}.mat");
                var material = new Material(Shader.Find("LightWars/Relieve"));
                material.SetTexture("_Patron", arma.GetTexture("_Patron"));
                material.SetFloat("_Metros", c == "dragon" ? 0.11f : arma.GetFloat("_Metros") * 0.7f);
                material.SetFloat("_Luz", arma.GetVector("_Luz").y);
                return Guardar(material, c + ".mat");
            });
            foreach (var clave in CatalogoArmas.Todas.Select(a => a.Clave).Where(a => elegidas == null || elegidas.Contains(a)))
            {
                var arma = Object.Instantiate(Resources.Load<GameObject>("Armas/" + clave)).transform;
                arma.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (var camuflaje in cuales)
                {
                    var (p, halos) = (new Pieza(), new Pieza());
                    Hechos[camuflaje](new Medida(arma, false), p, halos);
                    var raiz = new GameObject("Relieve");
                    Poner(raiz, null, piezas[camuflaje]);
                    raiz.AddComponent<PiezasCamuflaje>().malla = Guardar(MallaGuardada.De(p.Compacta("piezas")), $"{camuflaje}_{clave}_piezas.asset");
                    var luces = new GameObject("Halos");
                    luces.transform.SetParent(raiz.transform, false);
                    Poner(luces, Guardar(halos.Malla("halos"), $"{camuflaje}_{clave}_halos.asset"), halo);
                    PrefabUtility.SaveAsPrefabAsset(raiz, $"{Destino}{camuflaje}_{clave}.prefab");
                    Object.DestroyImmediate(raiz);
                    Debug.Log($"ARMA relieve {camuflaje} {clave}: {p.Puntos} puntos, {halos.Puntos / 4} luces");
                }
                Object.DestroyImmediate(arma.gameObject);
            }
            AssetDatabase.SaveAssets();
        }

        static void Poner(GameObject objeto, Mesh malla, Material material)
        {
            objeto.AddComponent<MeshFilter>().sharedMesh = malla;
            var pintor = objeto.AddComponent<MeshRenderer>();
            pintor.sharedMaterial = material;
            (pintor.shadowCastingMode, pintor.receiveShadows) = (ShadowCastingMode.Off, false);
            (pintor.lightProbeUsage, pintor.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
        }

        static T Guardar<T>(T nuevo, string archivo) where T : Object
        {
            var guardado = AssetDatabase.LoadAssetAtPath<T>(Destino + archivo);
            if (guardado == null)
            {
                AssetDatabase.CreateAsset(nuevo, Destino + archivo);
                return nuevo;
            }
            var nombre = guardado.name;
            EditorUtility.CopySerialized(nuevo, guardado);
            guardado.name = nombre;
            return guardado;
        }

        // --- Revisión ----------------------------------------------------------------------------------

        /// <summary>El arma por los dos lados, de cerca, en la mano de quien juega y en la de otro.</summary>
        public static void Fotos()
        {
            ShaderUtil.allowAsyncCompilation = false;
            const System.Reflection.BindingFlags dentro = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var carpeta = Environment.GetEnvironmentVariable("SS") + "/";
            var elegidas = (Environment.GetEnvironmentVariable("ARMAS") ?? "ak47").Split(',');
            foreach (var camuflaje in (Environment.GetEnvironmentVariable("CAMU") ?? "galaxia").Split(',').Select(c => CatalogoCamuflajes.Todos.First(d => d.Clave == c)))
            foreach (var datos in CatalogoArmas.Todas.Where(a => elegidas.Contains(a.Clave)))
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
                Mapa.AlumbrarSinMapa();
                var luz = new GameObject("Luz").AddComponent<Light>();
                (luz.type, luz.intensity, luz.transform.rotation) = (LightType.Directional, 1.4f, Quaternion.Euler(45f, 130f, 0f));
                (RenderSettings.ambientMode, RenderSettings.ambientLight) = (AmbientMode.Flat, new Color(0.5f, 0.52f, 0.6f));
                var camara = new GameObject("Camara").AddComponent<Camera>();
                (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane, camara.clearFlags, camara.backgroundColor) =
                    (24f, 0.02f, 60f, CameraClearFlags.SolidColor, new Color(0.1f, 0.1f, 0.15f));
                var sola = new GameObject("Sola").transform;
                _ = new ModeloArma(sola, datos.Clave, camuflaje);
                var fogonazo = sola.GetComponentsInChildren<Transform>(true).First(t => t.name == "Fogonazo");
                fogonazo.gameObject.SetActive(false);
                foreach (var (nombre, desde, medio, lejos) in new[]
                {
                    ("izq", new Vector3(-1f, 0.15f, 0.1f), new Vector3(0f, 0.02f, 0.16f), 1.5f), ("der", new Vector3(1f, 0.25f, 0.25f), new Vector3(0f, 0.02f, 0.16f), 1.5f),
                    ("boca", new Vector3(-0.75f, 0.35f, 0.65f), new Vector3(0f, 0.04f, fogonazo.localPosition.z - 0.1f), 0.5f),
                    ("costado", new Vector3(-1f, 0.2f, 0.25f), new Vector3(0f, 0.03f, 0.1f), 0.42f)
                })
                {
                    var lugar = medio + desde.normalized * lejos;
                    camara.transform.SetPositionAndRotation(lugar, Quaternion.LookRotation(medio - lugar));
                    Obra.Fotografiar(camara, $"{carpeta}{camuflaje.Clave}_{datos.Clave}_{nombre}.jpg", 1100, 620);
                }
                Object.DestroyImmediate(sola.gameObject);

                var quien = Environment.GetEnvironmentVariable("QUIEN") ?? "parca";
                var muneco = Muneco.Crear(quien, datos, camuflaje, new Color(0.85f, 0.12f, 0.1f), true);
                var animador = muneco.GetComponent<Animator>();
                animador.Rebind();
                animador.Update(0.4f);
                typeof(Muneco).GetMethod("LateUpdate", dentro).Invoke(muneco, null);
                camara.backgroundColor = new Color(0.62f, 0.68f, 0.72f);
                camara.transform.SetPositionAndRotation(new Vector3(-1.1f, 1.35f, 2.6f), Quaternion.identity);
                camara.transform.LookAt(new Vector3(0f, 1.15f, 0.2f));
                Obra.Fotografiar(camara, $"{carpeta}{camuflaje.Clave}_{datos.Clave}_otro.jpg", 1100, 620);
                Object.DestroyImmediate(muneco.gameObject);

                camara.transform.SetPositionAndRotation(new Vector3(0f, 1.6f, 0f), Quaternion.identity);
                camara.fieldOfView = 62f;
                var mano = new GameObject("Mano").transform;
                mano.SetParent(camara.transform, false);
                mano.localScale = Vector3.one * 0.36f;
                var propia = Arma.Crear(mano, datos, camuflaje, new DatosPersonaje(quien, quien, quien, ""));
                typeof(Arma).GetMethod("Colocar", dentro).Invoke(propia, null);
                Obra.Fotografiar(camara, $"{carpeta}{camuflaje.Clave}_{datos.Clave}_mio.jpg", 1600, 720);
                // Por la mira: lo que quede por encima de su altura estorbaría.
                var alta = propia.GetComponentsInChildren<MeshRenderer>().Where(r => r.sharedMaterial.shader.name == "LightWars/Relieve")
                    .SelectMany(r => r.GetComponent<MeshFilter>().sharedMesh.vertices).Max(v => v.y);
                Debug.Log($"ARMA {camuflaje.Clave} {datos.Clave}: lo más alto del relieve {alta:0.000}, la mira {Resources.Load<GameObject>("Armas/" + datos.Clave).transform.Find("Visor").localPosition.y:0.000}");
            }
            Debug.Log("ARMA fotos listas");
        }

        public static void PrepararYFotos()
        {
            PrepararCamuflajes.Preparar();
            Preparar();
            Fotos();
        }
    }
}
