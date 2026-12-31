using System;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Mapas
{
    /// <summary>Cómo es lo que flota en el aire de un mapa.</summary>
    [Serializable]
    public struct AireDelMapa
    {
        public int cuantas;
        public Color color;
        public Vector3 caja, viento;
        [Tooltip("Ancho, largo, cuánto se mece y cuánto parpadea")]
        public Vector4 forma;
        [Tooltip("Lo que queda bajo techo, de 0 a 1")]
        public float bajoTecho;
        [Tooltip("Tapa lo que tiene detrás, como la nieve, en vez de sumar luz")]
        public bool opaco;
    }

    /// <summary>Polen, llovizna o arena alrededor de quien mira. Todo en una sola malla que mueve la tarjeta gráfica (Aire.shader).</summary>
    public sealed class Aire : MonoBehaviour
    {
        const float AltoDelTecho = 14f;
        const float SegundosDeCambio = 0.5f;
        static readonly int Cuanto = Shader.PropertyToID("_Cuanto");

        Material material;
        float bajoTecho;
        float ahora = 1f;
        float quedan = 1f;
        float proxima;

        public static void Crear(Transform mapa, AireDelMapa datos)
        {
            var aire = new GameObject("Aire", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<Aire>();
            aire.transform.SetParent(mapa, false);
            aire.bajoTecho = datos.bajoTecho;
            var material = aire.material = new Material(Resources.Load<Shader>("Efectos/Aire"));
            material.SetColor("_Color", datos.color);
            material.SetVector("_Caja", datos.caja);
            material.SetVector("_Viento", datos.viento);
            material.SetVector("_Forma", datos.forma);
            material.SetFloat("_Detras", (float)(datos.opaco ? BlendMode.OneMinusSrcAlpha : BlendMode.One));
            aire.GetComponent<MeshFilter>().sharedMesh = Motas(datos.cuantas);
            var dibujo = aire.GetComponent<MeshRenderer>();
            dibujo.sharedMaterial = material;
            (dibujo.shadowCastingMode, dibujo.receiveShadows, dibujo.lightProbeUsage) = (ShadowCastingMode.Off, false, LightProbeUsage.Off);
        }

        static Mesh Motas(int cuantas)
        {
            var azar = new System.Random(7);
            float Dado() => (float)azar.NextDouble();
            var (semillas, esquinas, triangulos) = (new Vector3[cuantas * 4], new Vector4[cuantas * 4], new int[cuantas * 6]);
            for (var i = 0; i < cuantas; i++)
            {
                var (semilla, suerte, orden) = (new Vector3(Dado(), Dado(), Dado()), Dado(), (i + 0.5f) / cuantas);
                for (var e = 0; e < 4; e++)
                    (semillas[i * 4 + e], esquinas[i * 4 + e]) = (semilla, new Vector4(e is 1 or 2 ? 1f : -1f, e > 1 ? 1f : -1f, suerte, orden));
                for (var t = 0; t < 6; t++)
                    triangulos[i * 6 + t] = i * 4 + (t switch { 0 or 3 => 0, 1 => 1, 5 => 3, _ => 2 });
            }
            var malla = new Mesh { name = "aire", vertices = semillas, triangles = triangulos };
            malla.SetUVs(0, esquinas);
            // Va siempre con la cámara: nunca queda fuera de la vista.
            malla.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            return malla;
        }

        void Update()
        {
            if (Time.time >= proxima && Muneco.Vista is var camara && camara != null)
            {
                proxima = Time.time + 0.25f;
                quedan = Physics.Raycast(camara.transform.position, Vector3.up, AltoDelTecho, Capas.Mapa) ? bajoTecho : 1f;
            }
            ahora = Mathf.MoveTowards(ahora, quedan, Time.deltaTime / SegundosDeCambio);
            material.SetFloat(Cuanto, ahora);
        }

        void OnDestroy() => Destroy(material);
    }
}
