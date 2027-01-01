using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using static LightWars.EditorTools.Escultor;

namespace LightWars.EditorTools
{
    // Las herramientas de las piezas de los camuflajes: cabezas talladas, astillas, hojas, cristales y chispazos que se encienden al
    // disparar. Las cabezas están en PrepararRelieves.Cabezas.cs y el resto de diseños en PrepararRelieves.Fuerzas.cs.
    public static partial class PrepararRelieves
    {
        // --- Herramientas ------------------------------------------------------------------------------

        internal sealed partial class Pieza
        {
            /// <summary>Dónde va la cabeza del camuflaje, que se guarda una sola vez para todas las armas. Null si no lleva.</summary>
            public (Vector3 sitio, float talla)? cabeza;

            /// <summary>Una figura tallada a cubitos: admite huecos, dientes y bocas abiertas. Dentro de la figura da negativo.</summary>
            public void Esculpe(Func<Vector3, float> figura, Vector3 de, Vector3 a, float paso, Pose donde, float talla, Action<Vector3, Vector3> pinta)
            {
                var (nx, ny, nz) = (Mathf.CeilToInt((a.x - de.x) / paso) + 1, Mathf.CeilToInt((a.y - de.y) / paso) + 1, Mathf.CeilToInt((a.z - de.z) / paso) + 1);
                var v = new float[nx, ny, nz];
                Parallel.For(0, nx, i =>
                {
                    for (var j = 0; j < ny; j++)
                    for (var k = 0; k < nz; k++)
                        v[i, j, k] = figura(de + new Vector3(i, j, k) * paso);
                });
                var cual = new int[nx, ny, nz];
                for (var i = 0; i < nx - 1; i++)
                for (var j = 0; j < ny - 1; j++)
                for (var k = 0; k < nz - 1; k++)
                {
                    cual[i, j, k] = -1;
                    var (suma, cruces) = (Vector3.zero, 0);
                    for (var eje = 0; eje < 3; eje++)
                    for (var lado = 0; lado < 4; lado++)
                    {
                        var uno = new Vector3Int { [(eje + 1) % 3] = lado & 1, [(eje + 2) % 3] = lado >> 1 };
                        var otro = uno;
                        otro[eje] = 1;
                        var (x, y) = (v[i + uno.x, j + uno.y, k + uno.z], v[i + otro.x, j + otro.y, k + otro.z]);
                        if (x < 0f == y < 0f)
                            continue;
                        suma += Vector3.Lerp(uno, otro, x / (x - y));
                        cruces++;
                    }
                    if (cruces == 0)
                        continue;
                    var q = de + (new Vector3(i, j, k) + suma / cruces) * paso;
                    var e = paso * 0.4f;
                    var n = Recta(new Vector3(figura(q + Vector3.right * e) - figura(q - Vector3.right * e), figura(q + Vector3.up * e) - figura(q - Vector3.up * e), figura(q + Vector3.forward * e) - figura(q - Vector3.forward * e)));
                    q -= n * Mathf.Clamp(figura(q), -paso * 0.5f, paso * 0.5f);
                    pinta(q, n);
                    cual[i, j, k] = Punto(donde.position + donde.rotation * (q * talla), donde.rotation * n, color);
                }
                for (var i = 1; i < nx - 1; i++)
                for (var j = 1; j < ny - 1; j++)
                for (var k = 1; k < nz - 1; k++)
                for (var eje = 0; eje < 3; eje++)
                {
                    var sitio = new Vector3Int(i, j, k);
                    var otro = sitio;
                    otro[eje]++;
                    if (otro[eje] >= new Vector3Int(nx, ny, nz)[eje])
                        continue;
                    var dentro = v[i, j, k] < 0f;
                    if (dentro == v[otro.x, otro.y, otro.z] < 0f)
                        continue;
                    var (u, w) = ((eje + 1) % 3, (eje + 2) % 3);
                    int En(int menosU, int menosW)
                    {
                        var c = sitio;
                        c[u] -= menosU;
                        c[w] -= menosW;
                        return cual[c.x, c.y, c.z];
                    }
                    var (p0, p1, p2, p3) = (En(1, 1), En(0, 1), En(0, 0), En(1, 0));
                    if (!dentro)
                        (p1, p3) = (p3, p1);
                    triangulos.AddRange(new[] { p0, p1, p2, p0, p2, p3 });
                }
            }

            /// <summary>Una astilla de metal roto que nace en una superficie: filo mellado, lomo arriba y luz por debajo.</summary>
            /// <param name="fuera">Hacia dónde queda el lomo.</param>
            public void Astilla(Vector3 raiz, Vector3 hacia, Vector3 fuera, float largo, float ancho, float grueso, System.Random azar, Color metalico, Color luz)
            {
                float Al(float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());
                hacia.Normalize();
                var w = Vector3.Cross(hacia, fuera).normalized;
                var alto = Vector3.Cross(w, hacia);
                var curva = w * Al(-0.16f, 0.16f) + alto * Al(-0.02f, 0.14f);
                var perfil = new[] { (0f, Al(0.45f, 0.7f)), (Al(0.16f, 0.26f), 1f), (Al(0.4f, 0.5f), Al(0.62f, 0.78f)), (Al(0.66f, 0.76f), Al(0.34f, 0.46f)), (1f, 0f) };
                Vector3 Eje(float t) => raiz + (hacia * t + curva * (t * t)) * largo;
                var (izquierda, derecha, lomo) = (new Vector3[5], new Vector3[5], new Vector3[5]);
                for (var i = 0; i < 5; i++)
                {
                    var (t, r) = perfil[i];
                    // Cada filo lleva la mella a otra altura.
                    izquierda[i] = Eje(Mathf.Clamp01(t + (i is 0 or 4 ? 0f : Al(-0.07f, 0.07f)))) - w * (ancho * r * Al(0.8f, 1.15f));
                    derecha[i] = Eje(Mathf.Clamp01(t + (i is 0 or 4 ? 0f : Al(-0.07f, 0.07f)))) + w * (ancho * r * Al(0.8f, 1.15f));
                    lomo[i] = Eje(t) + alto * (grueso * (1f - t * t)) + w * (ancho * r * Al(-0.25f, 0.25f));
                }
                var brillo = Al(0.5f, 0.75f);
                patron = 0.35f;
                for (var i = 0; i < 4; i++)
                {
                    De(metalico * Al(0.75f, 1.5f), 0.85f, brillo);
                    CaraHacia(izquierda[i], izquierda[i + 1], lomo[i + 1], lomo[i], alto - w * 0.3f);
                    De(metalico * Al(0.75f, 1.5f), 0.85f, brillo);
                    CaraHacia(derecha[i], derecha[i + 1], lomo[i + 1], lomo[i], alto + w * 0.3f);
                    De(Color.Lerp(luz * 0.35f, metalico, i / 1.5f), 0.5f, 0.6f, i == 0 ? 0.3f : 0f);
                    CaraHacia(izquierda[i], izquierda[i + 1], derecha[i + 1], derecha[i], -alto);
                }
                patron = 0f;
            }

            /// <summary>Una hoja entre su filo y su lomo, más gruesa por el medio. Por el lomo le corre la luz.</summary>
            public void Cuchilla(IReadOnlyList<Vector3> filo, IReadOnlyList<Vector3> lomo, Vector3 lado, float grueso, Color metalico, Color luz, float arde)
            {
                var ultimo = filo.Count - 1;
                foreach (var signo in new[] { -1f, 1f })
                {
                    var s = lado.normalized * signo;
                    Vector3 En(int i, float donde, float alto) => Vector3.Lerp(lomo[i], filo[i], donde) + s * (grueso * alto * Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Lerp(0.06f, 0.94f, i / (float)ultimo))));
                    for (var i = 0; i < ultimo; i++)
                    {
                        patron = 0.4f;
                        De(metalico * (i % 2 == 0 ? 1.15f : 0.9f), 0.85f, 0.74f);
                        CaraHacia(filo[i], filo[i + 1], En(i + 1, 0.42f, 1f), En(i, 0.42f, 1f), s);
                        De(metalico * 0.7f, 0.85f, 0.6f);
                        CaraHacia(En(i, 0.42f, 1f), En(i + 1, 0.42f, 1f), En(i + 1, 0.12f, 0.5f), En(i, 0.12f, 0.5f), s);
                        (patron, despierta) = (0f, 0.6f);
                        De(Color.Lerp(metalico, luz, arde), 0f, 0.5f, arde);
                        CaraHacia(En(i, 0.12f, 0.5f), En(i + 1, 0.12f, 0.5f), lomo[i + 1], lomo[i], s);
                        despierta = 0f;
                    }
                }
            }

            /// <summary>Un cristal de varias caras que nace en una superficie, con la luz en la raíz.</summary>
            /// <param name="chata">De 0, acabado en punta, a 1, cortado en plano.</param>
            public void Prisma(Vector3 raiz, Vector3 hacia, float largo, float ancho, int lados, float chata, System.Random azar, Color fuera, Color luz, float arde)
            {
                float Al(float a, float b) => Mathf.Lerp(a, b, (float)azar.NextDouble());
                hacia.Normalize();
                var u = Vector3.Cross(hacia, Mathf.Abs(hacia.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var w = Vector3.Cross(hacia, u);
                var (gira, tuerce) = (Al(0f, 6.28f), u * Al(-0.15f, 0.15f) + w * Al(-0.15f, 0.15f));
                var anchos = Enumerable.Range(0, lados).Select(_ => Al(0.78f, 1.15f)).ToArray();
                var cortes = Enumerable.Range(0, lados).Select(_ => Al(0.58f, 0.8f)).ToArray();
                Vector3 En(int k, float t, float r)
                {
                    k %= lados;
                    var a = gira + 2f * Mathf.PI * k / lados;
                    return raiz + (hacia * t + tuerce * (t * t)) * largo + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * (ancho * r * anchos[k]);
                }
                var punta = raiz + (hacia + tuerce) * largo + (u * Al(-0.5f, 0.5f) + w * Al(-0.5f, 0.5f)) * (ancho * 0.5f);
                float Corte(int k) => Mathf.Lerp(cortes[k % lados], 0.97f, chata);
                for (var k = 0; k < lados; k++)
                {
                    var n = En(k, 0f, 1f) + En(k + 1, 0f, 1f) - raiz * 2f;
                    var tono = Al(0.7f, 1.4f);
                    patron = 0.2f;
                    De(Color.Lerp(fuera, luz, arde * 0.6f), 0.1f, 0.9f, arde);
                    despierta = 0.5f;
                    CaraHacia(En(k, -0.1f, 1f), En(k + 1, -0.1f, 1f), En(k + 1, 0.16f, 1.02f), En(k, 0.16f, 1.02f), n);
                    (patron, despierta) = (0.75f, 0f);
                    De(fuera * tono, 0.3f, 0.93f);
                    CaraHacia(En(k, 0.16f, 1.02f), En(k + 1, 0.16f, 1.02f), En(k + 1, Corte(k + 1), 0.9f), En(k, Corte(k), 0.9f), n);
                    De(fuera * tono * 1.5f, 0.3f, 0.95f);
                    var cima = Vector3.Lerp(punta, raiz + (hacia + tuerce) * (largo * 0.97f), chata);
                    CaraHacia(En(k, Corte(k), 0.9f), En(k + 1, Corte(k + 1), 0.9f), cima, cima, n + hacia * ancho * (1f + chata * 9f));
                }
                patron = 0f;
            }

            /// <summary>Un chispazo quebrado de un punto a otro: en calma casi no se ve.</summary>
            public void Chispazo(Vector3 a, Vector3 b, int tramos, float salto, float grueso, System.Random azar, Color luz)
            {
                float Al() => (float)azar.NextDouble() * 2f - 1f;
                var camino = Enumerable.Range(0, tramos + 1).Select(i => Vector3.Lerp(a, b, i / (float)tramos) + (i == 0 || i == tramos ? Vector3.zero : new Vector3(Al(), Al(), Al()) * salto)).ToArray();
                De(luz, 0f, 0.5f, 1f);
                despierta = 0.9f;
                Varilla(camino, t => grueso * (1f - 0.55f * t), 3);
                despierta = 0f;
            }
        }

        /// <summary>Lo que las piezas épicas no pueden pisar: la línea de la mira, las dos manos y por donde sale el cargador.</summary>
        sealed partial class Medida
        {
            Bounds? porDonde;

            public bool Libre(Vector3 q, float margen = 0f)
            {
                if (porDonde == null)
                {
                    var caja = new Bounds(new Vector3(0f, 9f, 0f), Vector3.zero);
                    if (cargador != null)
                        caja = cargador.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                    porDonde = caja;
                }
                var suya = porDonde.Value;
                var derecha = q.z > -0.1f - margen && q.z < 0.06f + margen && q.y < boca.y + 0.012f;
                var otra = Mathf.Abs(q.z - izquierda.position.z - 0.01f) < 0.085f + margen && q.y < boca.y + 0.03f;
                var sale = q.z > suya.min.z - 0.012f && q.z < suya.max.z + 0.012f && q.y < suya.max.y;
                return q.y < Techo && !derecha && !otra && !sale;
            }

            /// <summary>Lo que abulta el cañón hacia los lados: por arriba puede llevar una mira, y por abajo un bípode.</summary>
            public float Lados(float z) => new[] { -1f, 1f }.Select(c => Costado(c, boca.y, z)).Where(t => t != null).Select(t => Mathf.Abs(t.Value.x - boca.x)).DefaultIfEmpty(0.01f).Max();

            /// <summary>Hacia dónde puede ir algo de ese largo sin asomar por la mira.</summary>
            public Vector3 Bajo(Vector3 raiz, Vector3 hacia, float largo)
            {
                hacia.Normalize();
                return (raiz + hacia * largo).y <= Techo ? hacia : new Vector3(hacia.x, Mathf.Max(-0.5f, (Techo - raiz.y) / largo), hacia.z).normalized;
            }

            /// <summary>Un punto de la superficie, buscado desde fuera alrededor del cañón. El cero es arriba.</summary>
            public Vector3? Alrededor(float grados, float z, out Vector3 normal)
            {
                var d = Quaternion.Euler(0f, 0f, grados) * Vector3.up;
                // La caja del arma queda más baja que el cañón hacia la culata.
                var eje = new Vector3(boca.x, boca.y - Mathf.Clamp(-z - 0.05f, 0f, 0.1f) * 0.25f, z);
                var toca = Toca(eje + d * 0.3f, -d, out normal);
                return toca is { } q && Vector3.Dot(q - eje, d) > 0f && q.y < Encima ? q : null;
            }
        }

        /// <summary>Con sus sombras: más oscuro cuanto más metido está cada rincón.</summary>
        static Action<Vector3, Vector3> ConSombras(Pieza p, Func<Vector3, float> figura, Color claro, Color hondo, float patron, float metal, float brillo) => (q, n) =>
        {
            var abierto = 1f;
            foreach (var lejos in new[] { 0.006f, 0.014f, 0.03f })
                abierto *= Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(figura(q + n * lejos) / (lejos * 0.8f)));
            p.De(Color.Lerp(hondo, claro * (0.75f + 0.45f * Ruido(q * 70f)), Mathf.Pow(abierto, 1.2f)), metal, brillo);
            (p.patron, p.despierta) = (patron * abierto, 0f);
        };

        /// <summary>Astillas por toda el arma, menos donde estorban: hacia delante en el cañón y hacia atrás en la culata.</summary>
        static void Erizar(Medida arma, Pieza p, System.Random azar, int cuantas, float de, float a, float talla, Color metalico, Color luz, Func<float, float> inclina) =>
            Sembrar(arma, azar, cuantas, de, a, talla, inclina, (raiz, hacia, normal, largo) =>
                p.Astilla(raiz - normal * 0.002f - hacia * (largo * 0.12f), hacia, normal, largo, largo * Mathf.Lerp(0.17f, 0.27f, (float)azar.NextDouble()), largo * Mathf.Lerp(0.05f, 0.08f, (float)azar.NextDouble()), azar, metalico, luz));

        /// <summary>Reparte piezas por la superficie, sin amontonarlas ni estorbar.</summary>
        static void Sembrar(Medida arma, System.Random azar, int cuantas, float de, float a, float talla, Func<float, float> inclina, Action<Vector3, Vector3, Vector3, float> planta)
        {
            float Al(float x, float y) => Mathf.Lerp(x, y, (float)azar.NextDouble());
            var puestas = new List<Vector3>();
            for (var intento = 0; intento < cuantas * 14 && puestas.Count < cuantas; intento++)
            {
                var z = Al(de, a);
                if (arma.Alrededor(Al(0f, 360f), z, out var normal) is not { } raiz || Mathf.Abs(normal.z) > 0.7f || !arma.Libre(raiz) || puestas.Any(o => (o - raiz).sqrMagnitude < 0.00022f * talla))
                    continue;
                var hacia = Quaternion.AngleAxis(Al(-16f, 16f), normal) * Vector3.ProjectOnPlane(Vector3.forward * (z > 0.05f ? 1f : -1f), normal).normalized;
                var alza = inclina(z) * Al(0.5f, 1.3f) * Mathf.Deg2Rad;
                hacia = hacia * Mathf.Cos(alza) + normal * Mathf.Sin(alza);
                var largo = Al(0.024f, 0.055f) * talla;
                while (largo > 0.012f && !arma.Libre(raiz + hacia * largo))
                    largo *= 0.8f;
                if (largo <= 0.012f)
                    continue;
                puestas.Add(raiz);
                planta(raiz, hacia, normal, largo);
            }
        }

        /// <summary>Para que cada arma tenga las suyas, y siempre las mismas.</summary>
        static System.Random Suerte(Medida arma) => new(Mathf.RoundToInt(arma.boca.z * 10000f));

        /// <summary>Dónde va la cabeza que muerde el cañón. Si no cabe bajo la mira, cuelga de él.</summary>
        readonly struct Mordida
        {
            public readonly Vector3 sitio;
            public readonly float talla;

            public Mordida(Medida arma)
            {
                // Solo cuenta lo que abulta hacia los lados: el punto de mira de un fusil viejo puede quedar dentro de la cabeza.
                var (grueso, libre) = (arma.Lados(arma.boca.z - 0.05f), arma.Techo - arma.boca.y);
                var cuelga = libre < 0.03f || grueso > 0.02f;
                talla = cuelga ? 0.36f : Mathf.Clamp(libre / 0.17f, 0.24f, 0.4f);
                sitio = new Vector3(arma.boca.x, arma.boca.y - (cuelga ? grueso + 0.13f * talla : 0f), arma.boca.z - (cuelga ? 0.03f : 0.022f)) - (cuelga ? new Vector3(0f, 0f, 0.1f) : new Vector3(0f, -0.082f, 0.09f)) * talla;
            }

            public Vector3 En(float x, float y, float z) => sitio + new Vector3(x, y, z) * talla;
        }

        static Mordida Morder(Medida arma, Pieza p)
        {
            var donde = new Mordida(arma);
            p.cabeza = (donde.sitio, donde.talla);
            return donde;
        }

        /// <summary>Los ojos, que son una brasa hasta que se dispara.</summary>
        static void Ojos(Pieza halos, Mordida donde, Vector3 ojo, float radio, Color luz)
        {
            halos.despierta = 1f;
            foreach (var cual in new[] { -1f, 1f })
                halos.Halo(donde.En(cual * ojo.x, ojo.y, ojo.z), radio * donde.talla, luz, 0.8f);
            halos.despierta = 0f;
        }

        // --- Ánima: el humo de los que cayeron ---------------------------------------------------------

        static void Anima(Medida arma, Pieza p, Pieza halos)
        {
            var azar = Suerte(arma);
            var (alma, metalico, hueso, hondo) = (new Color(0.2f, 1f, 0.88f), new Color(0.009f, 0.0095f, 0.012f), new Color(0.04f, 0.0425f, 0.044f), new Color(0.001f, 0.002f, 0.003f));
            var punta = new Punta(arma);
            var cabeza = Morder(arma, p);
            var talla = cabeza.talla;
            Vector3 En(float x, float y, float z) => cabeza.En(x, y, z);
            Ojos(halos, cabeza, new Vector3(0.041f, 0.003f, 0.09f), 0.075f, alma);
            foreach (var cual in new[] { -1f, 1f })
            {
                // Corona de cuchillas echada hacia atrás, sin pasar de la línea de la mira.
                for (var k = 0; k < 4; k++)
                {
                    var raiz = En(cual * (0.026f + 0.013f * k), 0.074f - 0.018f * k, 0.05f - 0.02f * k);
                    var largo = (0.26f - 0.03f * k) * talla;
                    p.Astilla(raiz, arma.Bajo(raiz, new Vector3(cual * (0.28f + 0.16f * k), 0.2f - 0.12f * k, -1f), largo), new Vector3(cual * 0.8f, 1f, 0.1f), largo, 0.026f * talla, 0.016f * talla, azar, metalico, alma);
                }
            }
            halos.Halo(En(0f, -0.06f, 0.02f), 0.12f * talla, alma, 0.14f);

            // Costillas alrededor del guardamanos, de la mano a la calavera, con la luz dentro.
            var (desde, hasta) = (arma.izquierda.position.z + 0.11f, En(0f, 0f, -0.14f).z);
            var costillas = Mathf.Clamp(Mathf.FloorToInt((hasta - desde) / 0.034f), 0, 6);
            for (var k = 0; k < costillas; k++)
            {
                var z = Mathf.Lerp(desde, hasta - 0.012f, costillas < 2 ? 0.5f : k / (costillas - 1f));
                var radio = Mathf.Min(arma.Grueso(z), arma.Lados(z) + 0.014f) + 0.005f;
                foreach (var cual in new[] { -1f, 1f })
                {
                    // Nacen del espinazo, por debajo de la mira, y se cierran hacia abajo en punta.
                    var guia = new[] { 22f, 62f, 104f, 146f, 172f }.Select((g, i) =>
                    {
                        var d = Quaternion.Euler(0f, 0f, -cual * g) * Vector3.up;
                        var q = new Vector3(arma.boca.x, arma.boca.y, z + 0.0065f * i) + d * (radio + (i == 2 ? 0.006f : i == 4 ? 0.004f : 0.0025f));
                        return new Vector3(q.x, Mathf.Min(q.y, arma.Techo), q.z);
                    }).ToArray();
                    p.patron = 0.6f;
                    Cuerno(p, 0.0054f, 8, t => Color.Lerp(hueso * 0.8f, hondo * 2f, t * 0.7f), 0.3f, 0.62f, guia);
                    p.patron = 0f;
                }
                halos.Halo(new Vector3(arma.boca.x, arma.boca.y, z), radio * 2f, alma, 0.16f, -0.9f);
            }

            Erizar(arma, p, azar, arma.Corta ? 6 : 10, punta.desde - 0.03f, hasta, 1.3f, metalico, alma, _ => 9f);
            Erizar(arma, p, azar, arma.Corta ? 7 : 12, -0.02f, arma.izquierda.position.z + 0.02f, 1.1f, metalico, alma, _ => 5f);
            if (!arma.Corta)
                Erizar(arma, p, azar, 24, -0.34f, -0.08f, 2f, metalico, alma, z => 5f + 9f * Mathf.InverseLerp(-0.1f, -0.3f, z));
            // Cuchillas grandes que cuelgan bajo la culata.
            foreach (var (k, raiz) in Cresta(arma, arma.Corta ? 2 : 6))
            {
                p.Astilla(raiz + Vector3.up * 0.006f, new Vector3(k % 2 == 0 ? 0.1f : -0.1f, -0.75f, -1f), new Vector3(k % 2 == 0 ? 1f : -1f, 0f, 0f), 0.045f + 0.009f * k, 0.011f + 0.0012f * k, 0.004f, azar, metalico, alma);
                halos.Halo(raiz, 0.022f, alma, 0.3f);
            }
        }
    }
}
