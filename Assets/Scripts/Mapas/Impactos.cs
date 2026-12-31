using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Mapas
{
    /// <summary>
    /// Lo que deja una bala donde pega: el agujero, el polvo que salta y unas esquirlas. Todo va en dos mallas que mueve la tarjeta gráfica,
    /// así que da igual cuántos disparen a la vez.
    /// </summary>
    public sealed class Impactos : MonoBehaviour
    {
        const int Agujeros = 48;
        const int Golpes = 20;
        // De cada golpe: nubes de polvo y, después, esquirlas.
        const int Nubes = 5;
        const int Trozos = Nubes + 7;

        Mesh agujeros, polvo;
        Material pinturaAgujero, pinturaPolvo;
        readonly Vector3[] sitiosAgujero = new Vector3[Agujeros * 4];
        readonly Vector4[] datosAgujero = new Vector4[Agujeros * 4];
        readonly Vector3[] sitiosPolvo = new Vector3[Golpes * Trozos * 4];
        readonly Vector3[] haciaPolvo = new Vector3[Golpes * Trozos * 4];
        readonly Vector4[] datosPolvo = new Vector4[Golpes * Trozos * 4];
        int proximoAgujero, proximoGolpe;

        void Awake()
        {
            (agujeros, pinturaAgujero) = Pieza("Agujeros", "Efectos/Agujero", sitiosAgujero, datosAgujero);
            (polvo, pinturaPolvo) = Pieza("Polvo", "Efectos/Polvo", sitiosPolvo, datosPolvo);
            for (var i = 0; i < Golpes * Trozos * 4; i++)
                datosPolvo[i] = new Vector4(i % 4 is 1 or 2 ? 1f : -1f, i % 4 > 1 ? 1f : -1f, Random.value, float.MinValue);
            // El mismo número al azar en las cuatro esquinas; en las esquirlas va de 1 a 2.
            for (var i = 0; i < datosPolvo.Length; i++)
                datosPolvo[i].z = i % 4 > 0 ? datosPolvo[i - 1].z : Random.value * 0.98f + (i / 4 % Trozos < Nubes ? 0f : 1f);
            polvo.SetNormals(haciaPolvo);
            polvo.SetUVs(0, datosPolvo);
        }

        (Mesh, Material) Pieza(string nombre, string sombreado, Vector3[] sitios, Vector4[] datos)
        {
            var objeto = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
            objeto.transform.SetParent(transform, false);
            objeto.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var caras = new int[sitios.Length / 4 * 6];
            for (var i = 0; i < caras.Length; i++)
                caras[i] = i / 6 * 4 + (i % 6) switch { 0 or 3 => 0, 1 => 1, 5 => 3, _ => 2 };
            var malla = new Mesh { name = nombre, vertices = sitios };
            malla.SetUVs(0, datos);
            malla.triangles = caras;
            // Pueden estar en cualquier punto del mapa.
            malla.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            malla.MarkDynamic();
            var pintura = new Material(Resources.Load<Shader>(sombreado));
            objeto.GetComponent<MeshFilter>().sharedMesh = malla;
            var pintor = objeto.GetComponent<MeshRenderer>();
            (pintor.sharedMaterial, pintor.shadowCastingMode, pintor.receiveShadows, pintor.lightProbeUsage) = (pintura, ShadowCastingMode.Off, false, LightProbeUsage.Off);
            return (malla, pintura);
        }

        /// <param name="normal">Hacia dónde mira lo que golpeó.</param>
        /// <param name="marca">Si deja agujero: en una persona, no.</param>
        public void Golpe(Vector3 lugar, Vector3 normal, bool marca)
        {
            var hora = Time.timeSinceLevelLoad;
            if (marca)
            {
                var i = proximoAgujero * 4;
                proximoAgujero = (proximoAgujero + 1) % Agujeros;
                var giro = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                var (medio, suerte) = (Random.Range(0.055f, 0.08f), Random.value);
                for (var k = 0; k < 4; k++)
                {
                    var esquina = new Vector2(k is 1 or 2 ? 1f : -1f, k > 1 ? 1f : -1f);
                    sitiosAgujero[i + k] = lugar + normal * 0.006f + giro * (esquina * medio);
                    datosAgujero[i + k] = new Vector4(esquina.x, esquina.y, suerte, hora);
                }
                agujeros.SetVertices(sitiosAgujero, 0, sitiosAgujero.Length, MeshUpdateFlags.DontRecalculateBounds);
                agujeros.SetUVs(0, datosAgujero, 0, datosAgujero.Length, MeshUpdateFlags.DontRecalculateBounds);
            }
            var primero = proximoGolpe * Trozos * 4;
            proximoGolpe = (proximoGolpe + 1) % Golpes;
            for (var k = primero; k < primero + Trozos * 4; k++)
                (sitiosPolvo[k], haciaPolvo[k], datosPolvo[k].w) = (lugar, normal, hora);
            polvo.SetVertices(sitiosPolvo, 0, sitiosPolvo.Length, MeshUpdateFlags.DontRecalculateBounds);
            polvo.SetNormals(haciaPolvo, 0, haciaPolvo.Length, MeshUpdateFlags.DontRecalculateBounds);
            polvo.SetUVs(0, datosPolvo, 0, datosPolvo.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        void OnDestroy()
        {
            Destroy(agujeros);
            Destroy(polvo);
            Destroy(pinturaAgujero);
            Destroy(pinturaPolvo);
        }
    }
}
