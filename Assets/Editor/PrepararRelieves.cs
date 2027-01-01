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
    /// Las piezas en relieve de los camuflajes (Assets/Resources/Camuflajes/Relieve). Se hacen midiendo cada arma, para que
    /// se apoyen en ella, y ninguna llega a la línea de la mira ni a donde van las manos.
    /// </summary>
    public static partial class PrepararRelieves
    {
        const string Destino = "Assets/Resources/Camuflajes/Relieve/";
        static readonly Dictionary<string, Action<Medida, Pieza, Pieza>> Hechos = new()
        {
            ["jade"] = Jade, ["obsidiana"] = Obsidiana, ["hielo"] = Hielo, ["magma"] = Magma, ["dragon"] = Dragon, ["galaxia"] = Galaxia,
            ["anima"] = Anima, ["rayo"] = Rayo, ["nucleo"] = Nucleo, ["huesos"] = Huesos, ["vacio"] = Vacio, ["eclipse"] = Eclipse
        };

        /// <summary>Junta caras con su color, su acabado y su giro.</summary>
        internal sealed partial class Pieza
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
            /// <summary>De 0 a 1, si lo encendido es solo una brasa hasta que se dispara. Solo en los camuflajes épicos.</summary>
            public float despierta;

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
                acabados.Add(new Vector4(metal, brillo, patron, despierta));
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
                    normales.Add(new Vector3(asoma, despierta, 0f));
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
        sealed partial class Medida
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
            public Vector3? Toca(Vector3 desde, Vector3 hacia) => Toca(desde, hacia, out _);

            public Vector3? Toca(Vector3 desde, Vector3 hacia, out Vector3 normal)
            {
                var cerca = float.MaxValue;
                normal = -hacia;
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
                    if (d <= 0f || d >= cerca)
                        continue;
                    cerca = d;
                    normal = Pieza.Recta(Vector3.Cross(e1, e2));
                }
                normal *= Vector3.Dot(normal, hacia) > 0f ? -1f : 1f;
                return cerca < float.MaxValue ? desde + hacia * cerca : null;
            }

            /// <param name="cual">-1 el costado izquierdo, 1 el derecho.</param>
            public Vector3? Costado(float cual, float y, float z) => Toca(new Vector3(cual * 0.4f, y, z), Vector3.left * cual);

            public float Grueso(float z) => Enumerable.Range(0, 12).Select(k => Quaternion.Euler(0f, 0f, k * 30f) * Vector3.right)
                .Select(d => Toca(new Vector3(boca.x, boca.y, z) + d * 0.4f, -d)).Where(p => p != null)
                .Select(p => Vector2.Distance(p.Value, boca)).DefaultIfEmpty(0.01f).Max();
        }

        // A qué altura de la culata, de 0 abajo a 1 arriba.
        static Vector3? EnCulata(Medida arma, float cual, float alto, float z)
        {
            var (abajo, arriba) = (arma.Toca(new Vector3(arma.boca.x, -0.5f, z), Vector3.up), arma.Toca(new Vector3(arma.boca.x, arma.Encima, z), Vector3.down));
            return abajo == null || arriba == null ? null : arma.Costado(cual, Mathf.Lerp(abajo.Value.y, arriba.Value.y, Mathf.Lerp(0.15f, 0.85f, alto)), z);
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
                // Las piezas llevan encima el dibujo del camuflaje, con su misma luz.
                var material = new Material(Shader.Find("LightWars/RelieveEpico"));
                material.CopyMatchingPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>($"Assets/Resources/Camuflajes/{c}.mat"));
                return Guardar(material, c + ".mat");
            });
            var cabezas = cuales.Where(Cabezas.ContainsKey).ToDictionary(c => c, c =>
            {
                var p = new Pieza();
                Cabezas[c](p);
                Debug.Log($"ARMA cabeza {c}: {p.Puntos} puntos");
                return Guardar(MallaGuardada.De(p.Compacta("cabeza")), c + "_cabeza.asset");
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
                    var malla = MallaGuardada.De(p.Compacta("piezas"));
                    if (p.cabeza is { } donde)
                        malla.Poner(cabezas[camuflaje], donde.sitio, donde.talla);
                    raiz.AddComponent<PiezasCamuflaje>().malla = Guardar(malla, $"{camuflaje}_{clave}_piezas.asset");
                    var luces = new GameObject("Halos");
                    luces.transform.SetParent(raiz.transform, false);
                    Poner(luces, Guardar(halos.Malla("halos"), $"{camuflaje}_{clave}_halos.asset"), halo);
                    PrefabUtility.SaveAsPrefabAsset(raiz, $"{Destino}{camuflaje}_{clave}.prefab");
                    Object.DestroyImmediate(raiz);
                    // Por la mira: lo que quede por encima de su altura estorbaría.
                    var (alta, mira) = (malla.Malla.vertices.Max(v => v.y), arma.Find("Visor").localPosition.y);
                    Debug.Log($"ARMA relieve {camuflaje} {clave}: {malla.Malla.vertexCount} puntos, {halos.Puntos / 4} luces, llega a {alta:0.000} y la mira está a {mira:0.000}{(alta < mira ? "" : " TAPA")}");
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
            var vistas = Environment.GetEnvironmentVariable("VISTAS")?.Split(',');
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
                var modelo = new ModeloArma(sola, datos.Clave, camuflaje);
                var fogonazo = sola.GetComponentsInChildren<Transform>(true).First(t => t.name == "Fogonazo");
                fogonazo.gameObject.SetActive(false);
                foreach (var (nombre, desde, medio, lejos) in new[]
                {
                    ("izq", new Vector3(-1f, 0.15f, 0.1f), new Vector3(0f, 0.02f, 0.16f), 1.5f), ("der", new Vector3(1f, 0.25f, 0.25f), new Vector3(0f, 0.02f, 0.16f), 1.5f),
                    ("cara", new Vector3(-0.55f, 0.12f, 1f), new Vector3(0f, 0.045f, fogonazo.localPosition.z - 0.05f), 0.32f), ("boca", new Vector3(-0.75f, 0.35f, 0.65f), new Vector3(0f, 0.04f, fogonazo.localPosition.z - 0.1f), 0.5f),
                    ("costado", new Vector3(-1f, 0.2f, 0.25f), new Vector3(0f, 0.03f, 0.1f), 0.42f), ("tiro", new Vector3(-1f, 0.15f, 0.35f), new Vector3(0f, 0.02f, 0.2f), 1.3f)
                })
                {
                    if (vistas != null && !vistas.Contains(nombre))
                        continue;
                    // En plena ráfaga, con la luz ya por la mitad del cañón.
                    for (var tiro = 0; nombre == "tiro" && tiro < 12; tiro++)
                        modelo.Mover(tiro < 11 ? 0.01f + 0.06f * (1 - tiro % 2) : 0.17f, null);
                    fogonazo.gameObject.SetActive(false);
                    var lugar = medio + desde.normalized * lejos;
                    camara.transform.SetPositionAndRotation(lugar, Quaternion.LookRotation(medio - lugar));
                    Obra.Fotografiar(camara, $"{carpeta}{camuflaje.Clave}_{datos.Clave}_{nombre}.jpg", 1100, 620);
                }
                Object.DestroyImmediate(sola.gameObject);
                if (vistas != null)
                    continue;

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
            }
            Debug.Log("ARMA fotos listas");
        }

        /// <summary>Tres segundos y medio del arma: en calma, una ráfaga y cómo se apaga. Deja las fotos numeradas y cuándo se hizo cada una.</summary>
        public static void Video()
        {
            ShaderUtil.allowAsyncCompilation = false;
            var carpeta = Environment.GetEnvironmentVariable("SS") + "/";
            var camuflaje = CatalogoCamuflajes.Buscar(Environment.GetEnvironmentVariable("CAMU"));
            foreach (var datos in CatalogoArmas.Todas.Where(a => Environment.GetEnvironmentVariable("ARMAS").Split(',').Contains(a.Clave)))
            {
                UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
                Mapa.AlumbrarSinMapa();
                var luz = new GameObject("Luz").AddComponent<Light>();
                (luz.type, luz.intensity, luz.transform.rotation) = (LightType.Directional, 1.4f, Quaternion.Euler(45f, 130f, 0f));
                (RenderSettings.ambientMode, RenderSettings.ambientLight) = (AmbientMode.Flat, new Color(0.42f, 0.45f, 0.52f));
                var camara = new GameObject("Camara").AddComponent<Camera>();
                (camara.fieldOfView, camara.nearClipPlane, camara.farClipPlane, camara.clearFlags, camara.backgroundColor) = (24f, 0.02f, 60f, CameraClearFlags.SolidColor, new Color(0.05f, 0.055f, 0.075f));
                var sola = new GameObject("Sola").transform;
                var modelo = new ModeloArma(sola, datos.Clave, camuflaje);
                var boca = modelo.Boca.z;
                var campo = typeof(ModeloArma).GetField("energia", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var destino = Directory.CreateDirectory($"{carpeta}video_{camuflaje.Clave}_{datos.Clave}").FullName;
                var cada = Mathf.Max(datos.SegundosEntreDisparos, 0.12f);
                var disparos = Enumerable.Range(0, cada > 0.4f ? 1 : 8).Select(i => 1f + cada * i).ToArray();
                var reloj = System.Diagnostics.Stopwatch.StartNew();
                var (antes, lista) = (0f, new List<string>());
                for (var foto = 0; antes < 3.5f; foto++)
                {
                    var ahora = (float)reloj.Elapsed.TotalSeconds;
                    lista.Add(ahora.ToString(System.Globalization.CultureInfo.InvariantCulture));
                    var ultimo = disparos.Where(d => d <= ahora).DefaultIfEmpty(-9f).Max();
                    campo.SetValue(modelo, Mathf.Max(0f, (float)campo.GetValue(modelo) - (ahora - antes) * 0.7f));
                    modelo.Mover(ahora - ultimo, null);
                    antes = ahora;
                    sola.localPosition = Vector3.back * (0.02f * Mathf.Clamp01(1f - (ahora - ultimo) * 9f));
                    var medio = new Vector3(0f, 0.02f, Mathf.Lerp(0.5f, 0.56f, ahora / 3.5f) * (boca - 0.28f));
                    var desde = Quaternion.Euler(0f, Mathf.Lerp(-10f, 26f, ahora / 3.5f), 0f) * new Vector3(-1f, 0.16f, 0.12f);
                    camara.transform.position = medio + desde.normalized * (1.32f + Mathf.Max(0f, boca - 0.55f) * 1.3f);
                    camara.transform.LookAt(medio);
                    Obra.Fotografiar(camara, $"{destino}/{foto:000}.jpg", 1280, 640);
                }
                File.WriteAllLines(destino + "/tiempos.txt", lista);
                Debug.Log($"ARMA vídeo {datos.Clave}: {lista.Count} fotos");
            }
        }

        public static void PrepararYFotos()
        {
            PrepararCamuflajes.Preparar();
            Preparar();
            Fotos();
        }
    }
}
