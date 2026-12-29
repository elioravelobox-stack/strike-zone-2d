using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Quita triángulos a una malla que ya trae su dibujo, sin que se corra: une cada punto con uno vecino que ya existe, y por las
    /// costuras del dibujo solo a lo largo de ellas. Para mallas sin dibujo está <see cref="Simplificador"/>.
    /// </summary>
    public static class Aligerador
    {
        /// <param name="puntos">Los de una costura se repiten, uno por cada lado.</param>
        /// <param name="mudan">Si se da, los puntos de una costura también pueden irse con el vecino y aquí queda dónde acaba cada uno. Aligera
        /// mucho más, a cambio de que el dibujo se corra un poco en las costuras.</param>
        /// <returns>Los triángulos que quedan, con los mismos puntos de antes.</returns>
        public static List<int> Reducir(Vector3[] puntos, int[] triangulos, int caras, Vector3[] mudan = null)
        {
            // Cada sitio, con todos los puntos que caen en él.
            var numero = new Dictionary<Vector3Int, int>();
            var sitio = puntos.Select(q => numero.TryGetValue(Vector3Int.RoundToInt(q * 20000f), out var n) ? n
                : numero[Vector3Int.RoundToInt(q * 20000f)] = numero.Count).ToArray();
            var cuantos = numero.Count;
            var p = new Vector3[cuantos];
            for (var i = 0; i < puntos.Length; i++)
                p[sitio[i]] = puntos[i];
            var t = (int[])triangulos.Clone();
            var total = t.Length / 3;
            var viva = new bool[total];
            var vecinas = Enumerable.Range(0, cuantos).Select(_ => new List<int>(6)).ToArray();
            var suma = new Matrix4x4[cuantos];
            var quedan = 0;
            for (var c = 0; c < total; c++)
            {
                var (a, b, d) = (sitio[t[c * 3]], sitio[t[c * 3 + 1]], sitio[t[c * 3 + 2]]);
                if (a == b || b == d || a == d)
                    continue;
                (viva[c], quedan) = (true, quedan + 1);
                foreach (var v in new[] { a, b, d })
                    vecinas[v].Add(c);
            }
            for (var c = 0; c < total; c++)
            {
                if (!viva[c])
                    continue;
                var normal = Vector3.Cross(p[sitio[t[c * 3 + 1]]] - p[sitio[t[c * 3]]], p[sitio[t[c * 3 + 2]]] - p[sitio[t[c * 3]]]);
                for (var k = 0; k < 3; k++)
                    Sumar(ref suma[sitio[t[c * 3 + k]]], normal.normalized, p[sitio[t[c * 3 + k]]], normal.magnitude);
            }
            // Los bordes sueltos, como el filo de una manga, no deben encogerse.
            var usos = new Dictionary<(int, int), (int veces, int cara)>();
            for (var c = 0; c < total; c++)
            for (var k = 0; viva[c] && k < 3; k++)
            {
                var (a, b) = (sitio[t[c * 3 + k]], sitio[t[c * 3 + (k + 1) % 3]]);
                var llave = (Math.Min(a, b), Math.Max(a, b));
                usos[llave] = (usos.TryGetValue(llave, out var u) ? u.veces + 1 : 1, c);
            }
            foreach (var ((a, b), (veces, cara)) in usos)
            {
                if (veces != 1)
                    continue;
                var filo = p[b] - p[a];
                var normal = Vector3.Cross(p[sitio[t[cara * 3 + 1]]] - p[sitio[t[cara * 3]]], p[sitio[t[cara * 3 + 2]]] - p[sitio[t[cara * 3]]]).normalized;
                foreach (var v in new[] { a, b })
                    Sumar(ref suma[v], Vector3.Cross(filo, normal).normalized, p[v], filo.sqrMagnitude * 8f);
            }

            var version = new int[cuantos];
            var monton = new SortedSet<(float coste, int de, int a, int version)>();
            void Meter(int de, int a)
            {
                var q = Mas(suma[de], suma[a]);
                var largo = (p[de] - p[a]).magnitude;
                monton.Add(((float)Error(q, p[a]) + largo * largo * largo * largo * 0.002f, de, a, version[de] * 100003 + version[a]));
            }
            foreach (var (a, b) in usos.Keys)
            {
                Meter(a, b);
                Meter(b, a);
            }

            while (quedan > caras && monton.Count > 0)
            {
                var mejor = monton.Min;
                monton.Remove(mejor);
                var (de, a) = (mejor.de, mejor.a);
                if (vecinas[de] == null || vecinas[a] == null || mejor.version != version[de] * 100003 + version[a])
                    continue;
                // Los triángulos que desaparecen dicen qué punto de allí sigue al de aquí en cada lado de la costura.
                var pasa = new Dictionary<int, int>();
                foreach (var c in vecinas[de])
                {
                    var (uno, otro) = (-1, -1);
                    for (var k = 0; k < 3; k++)
                    {
                        if (sitio[t[c * 3 + k]] == de)
                            uno = t[c * 3 + k];
                        else if (sitio[t[c * 3 + k]] == a)
                            otro = t[c * 3 + k];
                    }
                    if (otro >= 0)
                        pasa[uno] = otro;
                }
                if (pasa.Count == 0 || !Vale(de, a, pasa))
                    continue;
                var sueltos = mudan == null ? null : vecinas[de].SelectMany(c => new[] { t[c * 3], t[c * 3 + 1], t[c * 3 + 2] }).Where(i => sitio[i] == de && !pasa.ContainsKey(i)).Distinct().ToArray();
                foreach (var i in sueltos ?? Array.Empty<int>())
                    pasa[i] = i;

                suma[a] = Mas(suma[a], suma[de]);
                foreach (var c in vecinas[de])
                {
                    if (sitio[t[c * 3]] == a || sitio[t[c * 3 + 1]] == a || sitio[t[c * 3 + 2]] == a)
                    {
                        viva[c] = false;
                        quedan--;
                        for (var k = 0; k < 3; k++)
                            if (sitio[t[c * 3 + k]] != de)
                                vecinas[sitio[t[c * 3 + k]]].Remove(c);
                        continue;
                    }
                    for (var k = 0; k < 3; k++)
                        if (sitio[t[c * 3 + k]] == de)
                            t[c * 3 + k] = pasa[t[c * 3 + k]];
                    vecinas[a].Add(c);
                }
                foreach (var i in sueltos ?? Array.Empty<int>())
                    sitio[i] = a;
                vecinas[de] = null;
                version[a]++;
                foreach (var otro in vecinas[a].SelectMany(c => new[] { sitio[t[c * 3]], sitio[t[c * 3 + 1]], sitio[t[c * 3 + 2]] }).Distinct().Where(v => v != a).ToArray())
                {
                    Meter(a, otro);
                    Meter(otro, a);
                }
            }
            for (var i = 0; mudan != null && i < puntos.Length; i++)
                mudan[i] = p[sitio[i]];
            return Enumerable.Range(0, total).Where(c => viva[c]).SelectMany(c => new[] { t[c * 3], t[c * 3 + 1], t[c * 3 + 2] }).ToList();

            bool Vale(int de, int a, Dictionary<int, int> pasa)
            {
                foreach (var c in vecinas[de])
                {
                    var (i, j, k) = (sitio[t[c * 3]], sitio[t[c * 3 + 1]], sitio[t[c * 3 + 2]]);
                    if (i == a || j == a || k == a)
                        continue;
                    for (var n = 0; n < 3; n++)
                        if (mudan == null && sitio[t[c * 3 + n]] == de && !pasa.ContainsKey(t[c * 3 + n]))
                            return false;
                    var antes = Vector3.Cross(p[j] - p[i], p[k] - p[i]);
                    var (pi, pj, pk) = (p[i == de ? a : i], p[j == de ? a : j], p[k == de ? a : k]);
                    var luego = Vector3.Cross(pj - pi, pk - pi);
                    if (Vector3.Dot(antes.normalized, luego.normalized) < (mudan == null ? 0.35f : 0.2f))
                        return false;
                }
                return true;
            }
        }

        static void Sumar(ref Matrix4x4 q, Vector3 n, Vector3 punto, float peso)
        {
            var f = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, punto));
            for (var i = 0; i < 4; i++)
            for (var j = 0; j < 4; j++)
                q[i, j] += f[i] * f[j] * peso;
        }

        static Matrix4x4 Mas(Matrix4x4 a, Matrix4x4 b)
        {
            for (var i = 0; i < 16; i++)
                a[i] += b[i];
            return a;
        }

        static double Error(Matrix4x4 q, Vector3 p)
        {
            var v = new Vector4(p.x, p.y, p.z, 1f);
            var suma = 0.0;
            for (var i = 0; i < 4; i++)
            for (var j = 0; j < 4; j++)
                suma += (double)q[i, j] * v[i] * v[j];
            return Math.Max(0.0, suma);
        }
    }
}
