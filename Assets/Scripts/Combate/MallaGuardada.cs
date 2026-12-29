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

        Mesh malla;

        public Mesh Malla => malla != null ? malla : malla = Abrir();

        Mesh Abrir()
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

            var nueva = new Mesh { name = name };
            nueva.SetVertexBufferParams(puntos, Formato);
            nueva.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, SinMirar);
            nueva.SetIndexBufferParams(esquinas, IndexFormat.UInt16);
            nueva.SetIndexBufferData(orden, 0, 0, esquinas, SinMirar);
            nueva.subMeshCount = 1;
            nueva.SetSubMesh(0, new SubMeshDescriptor(0, esquinas) { bounds = caja, vertexCount = puntos }, SinMirar);
            nueva.bounds = caja;
            // En el teléfono basta con que la tenga la tarjeta gráfica.
            nueva.UploadMeshData(!Application.isEditor);
            return nueva;
        }

#if UNITY_EDITOR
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

            var (mismos, mismas) = Leer(nueva.Malla);
            if (!System.Linq.Enumerable.SequenceEqual(vertices, mismos) || !System.Linq.Enumerable.SequenceEqual(orden, mismas))
                throw new System.InvalidOperationException($"{malla.name}: no sale igual que entró");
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
