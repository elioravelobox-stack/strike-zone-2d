using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Combate
{
    /// <summary>Las partículas que flotan alrededor de un personaje mítico o de un arma con camuflaje: una malla y un material.</summary>
    public sealed class Aura : MonoBehaviour
    {
        static readonly int Arrastre = Shader.PropertyToID("_Arrastre");
        static readonly int Menos = Shader.PropertyToID("_AuraMenos");
        static readonly Dictionary<int, Mesh> mallas = new();
        static readonly Dictionary<CatalogoEfectos.Efecto, Material> materiales = new();

        MeshRenderer pintor;
        MaterialPropertyBlock bloque;
        bool sigue;
        Vector3 antes;
        Vector3 velocidad;

        /// <summary>De 0 a 1, qué parte de las partículas se dibuja: menos con los gráficos bajos.</summary>
        public static float Cantidad
        {
            set => Shader.SetGlobalFloat(Menos, 1f - value);
        }

        /// <param name="largo">De dónde a dónde, a lo largo del cañón. Cero para un personaje.</param>
        /// <param name="sigue">Las partículas se quedan atrás cuando se mueve.</param>
        /// <returns>Null si no lleva ningún efecto.</returns>
        public static Aura Poner(Transform padre, CatalogoEfectos.Efecto efecto, Vector2 largo, bool sigue)
        {
            if (efecto == null)
                return null;
            var objeto = new GameObject("Aura", typeof(MeshFilter), typeof(MeshRenderer));
            objeto.transform.SetParent(padre, false);
            objeto.layer = padre.gameObject.layer;
            var aura = objeto.AddComponent<Aura>();
            objeto.GetComponent<MeshFilter>().sharedMesh = Malla(efecto.cuantas);
            var pintor = aura.pintor = objeto.GetComponent<MeshRenderer>();
            pintor.sharedMaterial = Material(efecto);
            (pintor.shadowCastingMode, pintor.receiveShadows) = (ShadowCastingMode.Off, false);
            (pintor.lightProbeUsage, pintor.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
            aura.bloque = new MaterialPropertyBlock();
            if (largo != Vector2.zero)
                aura.bloque.SetVector("_Largo", largo);
            pintor.SetPropertyBlock(aura.bloque);
            // La malla son esquinas sueltas: su caja no dice dónde acaba cada partícula.
            pintor.localBounds = largo == Vector2.zero ? new Bounds(Vector3.up, new Vector3(2.2f, 2.8f, 2.2f))
                : new Bounds(new Vector3(0f, 0.05f, (largo.x + largo.y) / 2f), new Vector3(0.5f, 0.6f, largo.y - largo.x + 0.4f));
            (aura.sigue, aura.antes) = (sigue, padre.position);
            return aura;
        }

        public bool Visible
        {
            set => pintor.enabled = value;
        }

        void LateUpdate()
        {
            if (!sigue || Time.deltaTime <= 0f)
                return;
            var ahora = transform.position;
            var suya = (ahora - antes) / Time.deltaTime;
            antes = ahora;
            // Al reaparecer cambia de sitio de golpe: eso no es correr.
            if (suya.sqrMagnitude > 200f)
                suya = Vector3.zero;
            velocidad = Vector3.Lerp(velocidad, suya, 1f - Mathf.Exp(-5f * Time.deltaTime));
            bloque.SetVector(Arrastre, velocidad);
            pintor.SetPropertyBlock(bloque);
        }

        static Material Material(CatalogoEfectos.Efecto efecto)
        {
            if (materiales.TryGetValue(efecto, out var hecho) && hecho != null)
                return hecho;
            hecho = new Material(Resources.Load<Shader>("Efectos/Aura"));
            var n = 0;
            foreach (var capa in new[] { efecto.una, efecto.otra })
            {
                n++;
                hecho.SetVector("_Zona" + n, capa.zona);
                hecho.SetVector("_Mueve" + n, capa.mueve);
                hecho.SetVector("_Talla" + n, new Vector4(capa.nace, capa.muere, capa.alarga, (float)capa.forma));
                hecho.SetVector("_Nace" + n, new Vector4(capa.alNacer.r, capa.alNacer.g, capa.alNacer.b, capa.fuerza));
                hecho.SetVector("_Muere" + n, new Vector4(capa.alMorir.r, capa.alMorir.g, capa.alMorir.b, capa.tapa));
            }
            hecho.SetVector("_Entra", new Vector4(efecto.una.entra, efecto.otra.entra));
            return materiales[efecto] = hecho;
        }

        static Mesh Malla(int cuantas)
        {
            if (mallas.TryGetValue(cuantas, out var hecha) && hecha != null)
                return hecha;
            var (puntos, azares, triangulos) = (new List<Vector3>(), new List<Vector4>(), new List<int>());
            var azar = new System.Random(cuantas * 7 + 1);
            for (var i = 0; i < cuantas; i++)
            {
                var n = puntos.Count;
                // Una de cada clase, y las primeras son las que quedan con los gráficos bajos.
                var suyo = new Vector4((float)azar.NextDouble(), (float)azar.NextDouble(), (i + 0.5f) / cuantas, i % 2 == 0 ? 0.25f : 0.75f);
                foreach (var esquina in new[] { new Vector3(-1f, -1f), new Vector3(-1f, 1f), new Vector3(1f, 1f), new Vector3(1f, -1f) })
                {
                    puntos.Add(esquina);
                    azares.Add(suyo);
                }
                triangulos.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            hecha = new Mesh { name = "aura" + cuantas };
            hecha.SetVertices(puntos);
            hecha.SetUVs(0, azares);
            hecha.SetTriangles(triangulos, 0);
            hecha.UploadMeshData(true);
            return mallas[cuantas] = hecha;
        }
    }
}
