using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.EditorTools
{
    /// <summary>De qué está hecho un punto de una pieza.</summary>
    public struct Pintura
    {
        public Color color;
        public float metal;
        public float brillo;
        /// <summary>Cuánto brilla por sí mismo, como un ojo encendido.</summary>
        public float luz;
        public Grano grano;

        public Pintura(Color color, float brillo, float metal = 0f, Grano grano = Grano.Liso, float luz = 0f) =>
            (this.color, this.brillo, this.metal, this.grano, this.luz) = (color, brillo, metal, grano, luz);
    }

    /// <summary>Detalle fino que dibuja Operador.shader.</summary>
    public enum Grano { Liso, Tela, Metal, Pelo, Hueso }

    /// <summary>Una pieza descrita con una fórmula: la distancia de cada punto a su superficie, en metros.</summary>
    public sealed class Pieza
    {
        public string nombre;
        public Func<Vector3, float> forma;
        public Func<Vector3, Pintura> pintura;
        public Vector3 desde;
        public Vector3 hasta;
        public float paso = 0.0022f;
    }

    /// <summary>
    /// Convierte fórmulas de distancia en mallas. Así se modelan aquí las máscaras, los cuernos y las armaduras de los
    /// operadores sin necesidad de un programa de modelado.
    /// </summary>
    public static class Escultor
    {
        const int Bloque = 8;

        // --- Formas -------------------------------------------------------------

        public static float Bola(Vector3 p, Vector3 radios)
        {
            var a = new Vector3(p.x / radios.x, p.y / radios.y, p.z / radios.z).magnitude;
            var b = new Vector3(p.x / (radios.x * radios.x), p.y / (radios.y * radios.y), p.z / (radios.z * radios.z)).magnitude;
            return b < 1e-5f ? -Mathf.Min(radios.x, Mathf.Min(radios.y, radios.z)) : a * (a - 1f) / b;
        }

        /// <summary>Tubo de punta a punta, con un grosor en cada extremo.</summary>
        public static float Tubo(Vector3 p, Vector3 a, Vector3 b, float grosorA, float grosorB)
        {
            var eje = b - a;
            var t = Mathf.Clamp01(Vector3.Dot(p - a, eje) / eje.sqrMagnitude);
            return (p - a - eje * t).magnitude - Mathf.Lerp(grosorA, grosorB, t);
        }

        /// <summary>Tubo por varios puntos, como un cuerno. Devuelve también a qué altura del recorrido queda, de 0 a 1.</summary>
        public static float Curva(Vector3 p, Vector3[] puntos, float grosorA, float grosorB, out float altura)
        {
            var mejor = float.MaxValue;
            altura = 0f;
            var tramos = puntos.Length - 1;
            for (var i = 0; i < tramos; i++)
            {
                var eje = puntos[i + 1] - puntos[i];
                var t = Mathf.Clamp01(Vector3.Dot(p - puntos[i], eje) / eje.sqrMagnitude);
                var u = (i + t) / tramos;
                var d = (p - puntos[i] - eje * t).magnitude - Mathf.Lerp(grosorA, grosorB, u);
                if (d < mejor)
                    (mejor, altura) = (d, u);
            }
            return mejor;
        }

        /// <summary>Curva suave que pasa cerca de los puntos dados.</summary>
        public static Vector3[] Suave(int tramos, params Vector3[] guia) => Enumerable.Range(0, tramos + 1).Select(i =>
        {
            var puntos = guia.ToArray();
            for (var n = puntos.Length - 1; n > 0; n--)
            for (var k = 0; k < n; k++)
                puntos[k] = Vector3.Lerp(puntos[k], puntos[k + 1], i / (float)tramos);
            return puntos[0];
        }).ToArray();

        public static float Caja(Vector3 p, Vector3 medio, float redondeo)
        {
            var q = new Vector3(Mathf.Abs(p.x) - medio.x + redondeo, Mathf.Abs(p.y) - medio.y + redondeo,
                Mathf.Abs(p.z) - medio.z + redondeo);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f) - redondeo;
        }

        /// <summary>Aro acostado, con el agujero hacia arriba.</summary>
        public static float Aro(Vector3 p, float radio, float grosor) =>
            new Vector2(new Vector2(p.x, p.z).magnitude - radio, p.y).magnitude - grosor;

        public static float Unir(float a, float b, float suavidad)
        {
            var h = Mathf.Max(suavidad - Mathf.Abs(a - b), 0f) / suavidad;
            return Mathf.Min(a, b) - h * h * suavidad * 0.25f;
        }

        public static float Quitar(float a, float b, float suavidad) => -Unir(-a, b, suavidad);

        public static float Cruzar(float a, float b, float suavidad) => -Unir(-a, -b, suavidad);

        /// <summary>El mismo punto en el lado derecho: lo que se modele ahí sale en los dos lados.</summary>
        public static Vector3 Doblar(Vector3 p) => new(Mathf.Abs(p.x), p.y, p.z);

        public static Vector3 Girar(Vector3 p, float x, float y, float z) => Quaternion.Inverse(Quaternion.Euler(x, y, z)) * p;

        // --- Ruido --------------------------------------------------------------

        public static float Ruido(Vector3 p)
        {
            var c = new Vector3Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), Mathf.FloorToInt(p.z));
            var f = p - c;
            f = new Vector3(f.x * f.x * (3f - 2f * f.x), f.y * f.y * (3f - 2f * f.y), f.z * f.z * (3f - 2f * f.z));
            float Fila(int y, int z) => Mathf.Lerp(Azar(c.x, c.y + y, c.z + z), Azar(c.x + 1, c.y + y, c.z + z), f.x);
            return Mathf.Lerp(Mathf.Lerp(Fila(0, 0), Fila(1, 0), f.y), Mathf.Lerp(Fila(0, 1), Fila(1, 1), f.y), f.z);
        }

        static float Azar(int x, int y, int z)
        {
            unchecked
            {
                var n = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        // --- Malla --------------------------------------------------------------

        // Lo que falta para llegar a la caja que contiene la pieza.
        static float Fuera(Vector3 p, Pieza pieza) =>
            Vector3.Max(Vector3.Max(pieza.desde - p, p - pieza.hasta), Vector3.zero).magnitude;

        /// <param name="todas">Las piezas que le hacen sombra de cerca.</param>
        public static Mesh Esculpir(Pieza pieza, IReadOnlyList<Pieza> todas)
        {
            var (paso, desde, forma) = (pieza.paso, pieza.desde, pieza.forma);
            var bloques = Vector3Int.CeilToInt((pieza.hasta - desde) / (paso * Bloque));
            var n = bloques * Bloque + Vector3Int.one;
            var distancias = new float[n.x * n.y * n.z];
            var cerca = new bool[bloques.x * bloques.y * bloques.z];
            int Indice(int x, int y, int z) => (z * n.y + y) * n.x + x;
            Vector3 Punto(int x, int y, int z) => desde + new Vector3(x, y, z) * paso;

            // Solo se calcula con detalle cerca de la superficie: en el resto basta saber si es dentro o fuera.
            Parallel.For(0, bloques.z, bz =>
            {
                for (var by = 0; by < bloques.y; by++)
                for (var bx = 0; bx < bloques.x; bx++)
                {
                    var centro = forma(Punto(bx * Bloque, by * Bloque, bz * Bloque) + Vector3.one * (paso * Bloque * 0.5f));
                    var calcular = Mathf.Abs(centro) < paso * Bloque * 1.7f;
                    cerca[(bz * bloques.y + by) * bloques.x + bx] = calcular;
                    for (var z = bz * Bloque; z < (bz + 1) * Bloque + (bz == bloques.z - 1 ? 1 : 0); z++)
                    for (var y = by * Bloque; y < (by + 1) * Bloque + (by == bloques.y - 1 ? 1 : 0); y++)
                    for (var x = bx * Bloque; x < (bx + 1) * Bloque + (bx == bloques.x - 1 ? 1 : 0); x++)
                        distancias[Indice(x, y, z)] = calcular ? forma(Punto(x, y, z)) : Mathf.Sign(centro);
                }
            });

            // Un punto por cada cubo que cruza la superficie, y una cara por cada arista que la cruza.
            var capa = n.x * n.y;
            var saltos = new[] { 1, n.x, capa };
            var numeros = new Dictionary<int, int>();
            var puntos = new List<Vector3>();
            var caras = new List<int>();
            for (var vuelta = 0; vuelta < 2; vuelta++)
            for (var bz = 0; bz < bloques.z; bz++)
            for (var by = 0; by < bloques.y; by++)
            for (var bx = 0; bx < bloques.x; bx++)
            {
                if (!cerca[(bz * bloques.y + by) * bloques.x + bx])
                    continue;
                for (var z = bz * Bloque; z < (bz + 1) * Bloque; z++)
                for (var y = by * Bloque; y < (by + 1) * Bloque; y++)
                for (var x = bx * Bloque; x < (bx + 1) * Bloque; x++)
                {
                    if (vuelta == 0)
                        PonerPunto(x, y, z);
                    else
                        PonerCaras(x, y, z);
                }
            }

            // Si las ocho esquinas del cubo están del mismo lado, la superficie no pasa por él.
            bool Cruza(int i)
            {
                var dentro = distancias[i] < 0f;
                return dentro != distancias[i + 1] < 0f || dentro != distancias[i + n.x] < 0f || dentro != distancias[i + n.x + 1] < 0f
                    || dentro != distancias[i + capa] < 0f || dentro != distancias[i + capa + 1] < 0f
                    || dentro != distancias[i + capa + n.x] < 0f || dentro != distancias[i + capa + n.x + 1] < 0f;
            }

            void PonerPunto(int x, int y, int z)
            {
                if (!Cruza(Indice(x, y, z)))
                    return;
                var (suma, cruces) = (Vector3.zero, 0);
                for (var eje = 0; eje < 3; eje++)
                for (var lado = 0; lado < 4; lado++)
                {
                    var a = new Vector3Int(x, y, z);
                    a[(eje + 1) % 3] += lado & 1;
                    a[(eje + 2) % 3] += lado >> 1;
                    var b = a;
                    b[eje]++;
                    var (da, db) = (distancias[Indice(a.x, a.y, a.z)], distancias[Indice(b.x, b.y, b.z)]);
                    if (da < 0f == db < 0f)
                        continue;
                    suma += Vector3.Lerp(a, b, da / (da - db));
                    cruces++;
                }
                numeros[Indice(x, y, z)] = puntos.Count;
                puntos.Add(desde + suma / cruces * paso);
            }

            void PonerCaras(int x, int y, int z)
            {
                var i = Indice(x, y, z);
                var dentro = distancias[i] < 0f;
                for (var eje = 0; eje < 3; eje++)
                {
                    if (dentro == distancias[i + saltos[eje]] < 0f)
                        continue;
                    var (u, v) = (saltos[(eje + 1) % 3], saltos[(eje + 2) % 3]);
                    // Los cuatro cubos que comparten la arista.
                    if (!numeros.TryGetValue(i - u - v, out var q0) || !numeros.TryGetValue(i - v, out var q1)
                        || !numeros.TryGetValue(i, out var q2) || !numeros.TryGetValue(i - u, out var q3))
                        continue;
                    caras.Add(q0);
                    caras.Add(dentro ? q1 : q2);
                    caras.Add(dentro ? q2 : q1);
                    caras.Add(q0);
                    caras.Add(dentro ? q2 : q3);
                    caras.Add(dentro ? q3 : q2);
                }
            }

            var posiciones = puntos.ToArray();
            var normales = new Vector3[posiciones.Length];
            var colores = new Color[posiciones.Length];
            var datos = new Vector4[posiciones.Length];
            Parallel.For(0, posiciones.Length, i =>
            {
                var p = posiciones[i];
                var e = paso * 0.8f;
                var normal = new Vector3(forma(p + Vector3.right * e) - forma(p - Vector3.right * e),
                    forma(p + Vector3.up * e) - forma(p - Vector3.up * e),
                    forma(p + Vector3.forward * e) - forma(p - Vector3.forward * e)).normalized;
                normales[i] = normal;

                // Rincones más oscuros: se mira cuánto sitio libre hay delante de la superficie.
                var sombra = 0f;
                for (var k = 1; k <= 4; k++)
                {
                    var lejos = 0.007f * k * k * 0.6f + 0.004f;
                    var libre = lejos;
                    foreach (var otra in todas)
                        if (Fuera(p + normal * lejos, otra) < libre)
                            libre = Mathf.Min(libre, otra.forma(p + normal * lejos));
                    sombra += (lejos - Mathf.Max(libre, 0f)) / lejos * 0.25f;
                }

                var pintura = pieza.pintura(p);
                colores[i] = pintura.color.linear;
                colores[i].a = Mathf.Clamp01(1f - sombra * 0.95f);
                datos[i] = new Vector4(pintura.metal, pintura.brillo, pintura.luz, (float)pintura.grano);
            });

            var malla = new Mesh { name = pieza.nombre, indexFormat = IndexFormat.UInt32 };
            malla.vertices = posiciones;
            malla.normals = normales;
            malla.colors = colores;
            malla.SetUVs(0, datos);
            malla.triangles = caras.ToArray();
            malla.RecalculateBounds();
            return malla;
        }
    }
}
