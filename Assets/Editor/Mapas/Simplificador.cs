using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Quita triángulos a una malla esculpida hasta dejarla ligera para un teléfono, empezando por donde menos se nota.
    /// Une los extremos de una arista cada vez y mide cuánto se aleja cada punto de las caras que tenía al principio.
    /// </summary>
    public static class Simplificador
    {
        // Suma de distancias al cuadrado a varios planos: diez números bastan para guardarla.
        struct Cuadrica
        {
            double xx, xy, xz, xw, yy, yz, yw, zz, zw, ww;

            public static Cuadrica Plano(double a, double b, double c, double d, double peso) => new()
            {
                xx = a * a * peso, xy = a * b * peso, xz = a * c * peso, xw = a * d * peso,
                yy = b * b * peso, yz = b * c * peso, yw = b * d * peso,
                zz = c * c * peso, zw = c * d * peso, ww = d * d * peso
            };

            public static Cuadrica operator +(Cuadrica a, Cuadrica b) => new()
            {
                xx = a.xx + b.xx, xy = a.xy + b.xy, xz = a.xz + b.xz, xw = a.xw + b.xw,
                yy = a.yy + b.yy, yz = a.yz + b.yz, yw = a.yw + b.yw,
                zz = a.zz + b.zz, zw = a.zw + b.zw, ww = a.ww + b.ww
            };

            public readonly double Error(Vector3 p) => Math.Max(0.0,
                xx * p.x * p.x + 2 * xy * p.x * p.y + 2 * xz * p.x * p.z + 2 * xw * p.x
                + yy * p.y * p.y + 2 * yz * p.y * p.z + 2 * yw * p.y
                + zz * p.z * p.z + 2 * zw * p.z + ww);

            public readonly bool Mejor(out Vector3 p)
            {
                p = default;
                var det = xx * (yy * zz - yz * yz) - xy * (xy * zz - yz * xz) + xz * (xy * yz - yy * xz);
                var escala = xx + yy + zz;
                if (Math.Abs(det) < 1e-4 * escala * escala * escala)
                    return false;
                p = new Vector3(
                    (float)(-(xw * (yy * zz - yz * yz) - xy * (yw * zz - yz * zw) + xz * (yw * yz - yy * zw)) / det),
                    (float)(-(xx * (yw * zz - zw * yz) - xw * (xy * zz - yz * xz) + xz * (xy * zw - yw * xz)) / det),
                    (float)(-(xx * (yy * zw - yz * yw) - xy * (xy * zw - yw * xz) + xw * (xy * yz - yy * xz)) / det));
                return true;
            }
        }

        struct Arista
        {
            public float coste;
            public int a, b, version;
            public Vector3 destino;
        }

        /// <param name="caras">Cuántos triángulos deben quedar.</param>
        /// <param name="colores">Si se dan, se conservan los bordes entre colores distintos.</param>
        /// <param name="origen">De qué punto de la malla original sale cada uno, para copiar su normal y su color.</param>
        public static (Vector3[] puntos, int[] triangulos) Reducir(Vector3[] puntos, int[] triangulos, int caras, Color[] colores,
            out int[] origen)
        {
            var p = (Vector3[])puntos.Clone();
            var t = (int[])triangulos.Clone();
            var n = p.Length;
            var suma = new Cuadrica[n];
            var version = new int[n];
            var vivo = new bool[n];
            var vecinas = new List<int>[n];
            var fuente = new int[n];
            for (var i = 0; i < n; i++)
                (vecinas[i], vivo[i], fuente[i]) = (new List<int>(6), true, i);

            var total = t.Length / 3;
            var quedan = total;
            var borrada = new bool[total];
            for (var c = 0; c < total; c++)
            {
                var (a, b, d) = (p[t[c * 3]], p[t[c * 3 + 1]], p[t[c * 3 + 2]]);
                var normal = Vector3.Cross(b - a, d - a);
                var area = normal.magnitude;
                if (area > 1e-12f)
                {
                    normal /= area;
                    var q = Cuadrica.Plano(normal.x, normal.y, normal.z, -Vector3.Dot(normal, a), area);
                    for (var k = 0; k < 3; k++)
                        suma[t[c * 3 + k]] += q;
                }
                for (var k = 0; k < 3; k++)
                    vecinas[t[c * 3 + k]].Add(c);
            }

            var monton = new List<Arista>(total * 2);
            for (var c = 0; c < total; c++)
            for (var k = 0; k < 3; k++)
            {
                var (a, b) = (t[c * 3 + k], t[c * 3 + (k + 1) % 3]);
                if (a < b)
                    Meter(Medir(a, b));
            }

            while (quedan > caras && monton.Count > 0)
            {
                var mejor = Sacar();
                var (a, b) = (mejor.a, mejor.b);
                if (!vivo[a] || !vivo[b] || mejor.version != version[a] + version[b])
                    continue;
                if (DaLaVuelta(a, b, mejor.destino) || DaLaVuelta(b, a, mejor.destino))
                    continue;

                if ((p[b] - mejor.destino).sqrMagnitude < (p[a] - mejor.destino).sqrMagnitude)
                    fuente[a] = fuente[b];
                p[a] = mejor.destino;
                suma[a] += suma[b];
                vivo[b] = false;
                version[a]++;
                foreach (var c in vecinas[b])
                {
                    if (borrada[c])
                        continue;
                    var tieneA = t[c * 3] == a || t[c * 3 + 1] == a || t[c * 3 + 2] == a;
                    if (tieneA)
                    {
                        borrada[c] = true;
                        quedan--;
                        continue;
                    }
                    for (var k = 0; k < 3; k++)
                        if (t[c * 3 + k] == b)
                            t[c * 3 + k] = a;
                    vecinas[a].Add(c);
                }
                vecinas[a].RemoveAll(c => borrada[c]);
                vecinas[b] = null;
                var hechos = new HashSet<int>();
                foreach (var c in vecinas[a])
                for (var k = 0; k < 3; k++)
                {
                    var otro = t[c * 3 + k];
                    if (otro != a && hechos.Add(otro))
                        Meter(Medir(a, otro));
                }
            }

            var numeros = new int[n];
            var (salida, de) = (new List<Vector3>(), new List<int>());
            Array.Fill(numeros, -1);
            var final = new List<int>(quedan * 3);
            for (var c = 0; c < total; c++)
            {
                if (borrada[c])
                    continue;
                for (var k = 0; k < 3; k++)
                {
                    var v = t[c * 3 + k];
                    if (numeros[v] < 0)
                    {
                        numeros[v] = salida.Count;
                        salida.Add(p[v]);
                        de.Add(fuente[v]);
                    }
                    final.Add(numeros[v]);
                }
            }
            origen = de.ToArray();
            return (salida.ToArray(), final.ToArray());

            Arista Medir(int a, int b)
            {
                var q = suma[a] + suma[b];
                if (!q.Mejor(out var lugar) || (lugar - (p[a] + p[b]) * 0.5f).sqrMagnitude > (p[a] - p[b]).sqrMagnitude)
                {
                    lugar = (p[a] + p[b]) * 0.5f;
                    foreach (var otro in new[] { p[a], p[b] })
                        if (q.Error(otro) < q.Error(lugar))
                            lugar = otro;
                }
                var largo = (p[a] - p[b]).sqrMagnitude;
                // Lo muy corto se une antes, para que no queden astillas.
                var coste = q.Error(lugar) + largo * largo * 1e-3;
                if (colores != null)
                {
                    var (ca, cb) = (colores[fuente[a]], colores[fuente[b]]);
                    var salto = Mathf.Abs(ca.r - cb.r) + Mathf.Abs(ca.g - cb.g) + Mathf.Abs(ca.b - cb.b);
                    coste += salto * salto * largo * largo * 0.6;
                }
                return new Arista { coste = (float)coste, a = a, b = b, version = version[a] + version[b], destino = lugar };
            }

            // Mover el punto no debe dejar ninguna cara mirando hacia dentro.
            bool DaLaVuelta(int mover, int otro, Vector3 destino)
            {
                foreach (var c in vecinas[mover])
                {
                    if (borrada[c])
                        continue;
                    var (i, j, k) = (t[c * 3], t[c * 3 + 1], t[c * 3 + 2]);
                    if (i == otro || j == otro || k == otro)
                        continue;
                    var antes = Vector3.Cross(p[j] - p[i], p[k] - p[i]);
                    var (x, y, z) = (i == mover ? destino : p[i], j == mover ? destino : p[j], k == mover ? destino : p[k]);
                    var luego = Vector3.Cross(y - x, z - x);
                    if (Vector3.Dot(antes, luego) < 0.15f * antes.magnitude * luego.magnitude)
                        return true;
                }
                return false;
            }

            void Meter(Arista nueva)
            {
                monton.Add(nueva);
                var i = monton.Count - 1;
                while (i > 0 && monton[(i - 1) / 2].coste > monton[i].coste)
                {
                    (monton[i], monton[(i - 1) / 2]) = (monton[(i - 1) / 2], monton[i]);
                    i = (i - 1) / 2;
                }
            }

            Arista Sacar()
            {
                var primera = monton[0];
                monton[0] = monton[^1];
                monton.RemoveAt(monton.Count - 1);
                for (var i = 0;;)
                {
                    var menor = i;
                    for (var hijo = i * 2 + 1; hijo <= i * 2 + 2 && hijo < monton.Count; hijo++)
                        if (monton[hijo].coste < monton[menor].coste)
                            menor = hijo;
                    if (menor == i)
                        return primera;
                    (monton[i], monton[menor]) = (monton[menor], monton[i]);
                    i = menor;
                }
            }
        }
    }
}
