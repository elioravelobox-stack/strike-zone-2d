using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Combate
{
    /// <summary>
    /// Las piezas en relieve de un camuflaje, guardadas para que la app pese poco: van por columnas y apuntando solo lo que cambia de un
    /// punto al siguiente, que así se comprimen a la tercera parte sin perder nada. La malla se arma la primera vez que hace falta.
    /// </summary>
    public sealed class MallaGuardada : ScriptableObject
    {
        const int Ancho = 32;
        const MeshUpdateFlags SinMirar = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;

        /// <summary>Lo que lleva cada punto, en 32 bytes: su sitio, hacia dónde mira, su color y su acabado, y alrededor de qué gira.</summary>
        public static readonly VertexAttributeDescriptor[] Formato =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.SNorm16, 4), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
            new(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4), new(VertexAttribute.TexCoord2, VertexAttributeFormat.SNorm8, 4)
        };

        [SerializeField, HideInInspector] int puntos;
        [SerializeField, HideInInspector] int esquinas;
        [SerializeField, HideInInspector] Bounds caja;
        [SerializeField, HideInInspector] byte[] datos;

        // La cabeza del camuflaje es la misma en todas las armas: se guarda una vez, y cada arma dice dónde la lleva y su tamaño.
        [SerializeField, HideInInspector] MallaGuardada cabeza;
        [SerializeField, HideInInspector] Vector3 sitio;
        [SerializeField, HideInInspector] float talla;

        Mesh malla;

        public Mesh Malla => malla != null ? malla : malla = Abrir();

        Mesh Abrir()
        {
            var (orden, vertices) = Desplegar();
            var entera = caja;
            if (cabeza != null)
            {
                var (suyo, suyos) = cabeza.Desplegar();
                cabeza.Llevar(suyos, sitio, talla);
                var (todos, todo) = (new ushort[orden.Length + suyo.Length], new byte[vertices.Length + suyos.Length]);
                Buffer.BlockCopy(vertices, 0, todo, 0, vertices.Length);
                Buffer.BlockCopy(suyos, 0, todo, vertices.Length, suyos.Length);
                Buffer.BlockCopy(orden, 0, todos, 0, orden.Length * 2);
                for (var i = 0; i < suyo.Length; i++)
                    todos[orden.Length + i] = (ushort)(suyo[i] + puntos);
                entera.Encapsulate(new Bounds(cabeza.caja.center * talla + sitio, cabeza.caja.size * talla));
                (orden, vertices) = (todos, todo);
            }

            var cuantos = vertices.Length / Ancho;
            var nueva = new Mesh { name = name };
            nueva.SetVertexBufferParams(cuantos, Formato);
            nueva.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, SinMirar);
            nueva.SetIndexBufferParams(orden.Length, IndexFormat.UInt16);
            nueva.SetIndexBufferData(orden, 0, 0, orden.Length, SinMirar);
            nueva.subMeshCount = 1;
            nueva.SetSubMesh(0, new SubMeshDescriptor(0, orden.Length) { bounds = entera, vertexCount = cuantos }, SinMirar);
            nueva.bounds = entera;
            // En el teléfono basta con que la tenga la tarjeta gráfica.
            nueva.UploadMeshData(!Application.isEditor);
            return nueva;
        }

        // Cambia de sitio y de tamaño los puntos y el centro alrededor del que gira cada uno.
        void Llevar(byte[] vertices, Vector3 donde, float cuanto)
        {
            var cifras = MemoryMarshal.Cast<byte, short>(vertices);
            for (var eje = 0; eje < 3; eje++)
            {
                var mueve = donde[eje] * 32767f;
                // Los puntos de una misma parte comparten el centro: casi siempre ya está calculado.
                var (antes, centro) = (cifras[eje + 10], Mitad(cifras[eje + 10]));
                for (int i = eje, fin = puntos * (Ancho / 2); i < fin; i += Ancho / 2)
                {
                    var nuevo = (int)(cifras[i] * cuanto + mueve);
                    cifras[i] = (short)(nuevo > 32767 ? 32767 : nuevo < -32767 ? -32767 : nuevo);
                    if (cifras[i + 10] != antes)
                        (antes, centro) = (cifras[i + 10], Mitad(cifras[i + 10]));
                    cifras[i + 10] = centro;
                }

                short Mitad(short suya) => (short)Mathf.FloatToHalf(Mathf.HalfToFloat((ushort)suya) * cuanto + donde[eje]);
            }
        }

        (ushort[] orden, byte[] vertices) Desplegar()
        {
            var (orden, vertices) = (new ushort[esquinas], new byte[puntos * Ancho]);
            // Cada esquina de un triángulo está contada hacia atrás desde el primer punto que aún no había salido.
            for (int i = 0, nuevo = 0; i < esquinas; i++)
            {
                orden[i] = (ushort)(nuevo - (datos[i] | datos[esquinas + i] << 8));
                nuevo = Mathf.Max(nuevo, orden[i] + 1);
            }
            var desde = esquinas * 2;
            // El sitio son tres números de 16 bits; el signo del salto va en el último bit.
            for (var columna = 0; columna < 6; columna += 2, desde += puntos * 2)
            {
                for (int i = 0, valor = 0; i < puntos; i++)
                {
                    var salto = datos[desde + i] | datos[desde + puntos + i] << 8;
                    valor += (salto >> 1) ^ -(salto & 1);
                    vertices[i * Ancho + columna] = (byte)valor;
                    vertices[i * Ancho + columna + 1] = (byte)(valor >> 8);
                }
            }
            for (var columna = 6; columna < Ancho; columna++, desde += puntos)
            {
                for (int i = 0, valor = 0; i < puntos; i++)
                    vertices[i * Ancho + columna] = (byte)(valor += datos[desde + i]);
            }
            return (orden, vertices);
        }

#if UNITY_EDITOR
        /// <summary>Le pone la cabeza del camuflaje.</summary>
        public void Poner(MallaGuardada suya, Vector3 donde, float cuanto)
        {
            if (puntos + suya.puntos > 65000)
                throw new InvalidOperationException($"{name}: demasiados puntos con la cabeza, {puntos + suya.puntos}");
            (cabeza, sitio, talla, malla) = (suya, donde, cuanto, null);
        }

        /// <param name="malla">Con los puntos en <see cref="Formato"/> y un solo grupo de triángulos de 16 bits.</param>
        public static MallaGuardada De(Mesh malla)
        {
            var (vertices, orden) = Leer(malla);
            var nueva = CreateInstance<MallaGuardada>();
            (nueva.puntos, nueva.esquinas, nueva.caja) = (malla.vertexCount, orden.Length, malla.bounds);
            var datos = nueva.datos = new byte[orden.Length * 2 + vertices.Length];
            for (int i = 0, nuevo = 0; i < orden.Length; i++)
            {
                (datos[i], datos[orden.Length + i]) = ((byte)(nuevo - orden[i]), (byte)((nuevo - orden[i]) >> 8));
                nuevo = Mathf.Max(nuevo, orden[i] + 1);
            }
            var desde = orden.Length * 2;
            for (var columna = 0; columna < 6; columna += 2, desde += nueva.puntos * 2)
            {
                for (int i = 0, antes = 0; i < nueva.puntos; i++)
                {
                    var valor = vertices[i * Ancho + columna] | vertices[i * Ancho + columna + 1] << 8;
                    var salto = (short)(valor - antes);
                    (datos[desde + i], datos[desde + nueva.puntos + i]) = ((byte)((salto << 1) ^ (salto >> 15)), (byte)(((salto << 1) ^ (salto >> 15)) >> 8));
                    antes = valor;
                }
            }
            for (var columna = 6; columna < Ancho; columna++, desde += nueva.puntos)
            {
                for (int i = 0, antes = 0; i < nueva.puntos; i++)
                    (datos[desde + i], antes) = ((byte)(vertices[i * Ancho + columna] - antes), vertices[i * Ancho + columna]);
            }

            var (mismas, mismos) = nueva.Desplegar();
            if (!System.Linq.Enumerable.SequenceEqual(vertices, mismos) || !System.Linq.Enumerable.SequenceEqual(orden, mismas))
                throw new InvalidOperationException($"{malla.name}: no sale igual que entró");
            return nueva;
        }

        static (byte[] vertices, ushort[] orden) Leer(Mesh malla)
        {
            using var lote = Mesh.AcquireReadOnlyMeshData(malla);
            return (lote[0].GetVertexData<byte>().ToArray(), lote[0].GetIndexData<ushort>().ToArray());
        }
#endif
    }
}
