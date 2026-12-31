using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Mapas
{
    /// <summary>Fogonazo, fuego, humo, tierra que salta y la marca que queda en el suelo. Todo en una malla que mueve la tarjeta gráfica.</summary>
    public sealed class Explosion : MonoBehaviour
    {
        const float Segundos = 2.4f;
        const float SegundosDeMarca = 14f;
        const int Trozos = 74;
        static readonly int Edad = Shader.PropertyToID("_Edad");
        static readonly int Suelo = Shader.PropertyToID("_Suelo");

        static Mesh malla;
        static Material pintura, marca;
        static AudioClip sonido;

        /// <summary>Las de los últimos segundos, para que tiemble la vista de quien esté cerca.</summary>
        static readonly List<(Vector3 lugar, float hora)> recientes = new();

        MaterialPropertyBlock bloque;
        MeshRenderer pintor;
        float inicio;

        public static void Crear(Vector3 lugar)
        {
            Preparar();
            recientes.RemoveAll(r => Time.time > r.hora + 2f);
            recientes.Add((lugar, Time.time));

            var objeto = new GameObject("Explosion", typeof(MeshFilter), typeof(MeshRenderer));
            Mapa.Dejar(objeto.transform);
            objeto.transform.SetPositionAndRotation(lugar, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var explosion = objeto.AddComponent<Explosion>();
            objeto.GetComponent<MeshFilter>().sharedMesh = malla;
            explosion.pintor = objeto.GetComponent<MeshRenderer>();
            explosion.pintor.sharedMaterial = pintura;
            Sencillo(explosion.pintor);
            // Son esquinas sueltas: su caja no dice hasta dónde llega.
            explosion.pintor.localBounds = new Bounds(Vector3.up, Vector3.one * 11f);
            (explosion.bloque, explosion.inicio) = (new MaterialPropertyBlock(), Time.time);
            var piso = Physics.Raycast(lugar + Vector3.up * 0.1f, Vector3.down, out var golpe, 1.6f, Capas.Mapa);
            // A qué altura está el suelo, para que la tierra que cae no lo atraviese.
            explosion.bloque.SetFloat(Suelo, piso ? golpe.point.y - lugar.y : -30f);
            explosion.Pintar();
            if (piso)
                Marcar(golpe);

            var altavoz = Altavoz(objeto, 7f, 85f);
            altavoz.pitch = Random.Range(0.94f, 1.04f);
            altavoz.PlayOneShot(sonido);
            Destroy(objeto, Mathf.Max(Segundos, sonido.length + 0.1f));
        }

        /// <summary>Lo que tiembla la vista desde un sitio, de 0 a 1.</summary>
        public static float Temblor(Vector3 ojos)
        {
            var fuerza = 0f;
            foreach (var (lugar, hora) in recientes)
            {
                var hace = (Time.time - hora) / 0.7f;
                if (hace is >= 0f and < 1f)
                    fuerza = Mathf.Max(fuerza, (1f - hace) * (1f - hace) * Mathf.Clamp01(1.15f - Vector3.Distance(lugar, ojos) / 18f));
            }
            return fuerza;
        }

        /// <summary>Un altavoz que se oye más flojo de lejos.</summary>
        public static AudioSource Altavoz(GameObject objeto, float cerca, float lejos)
        {
            var altavoz = objeto.AddComponent<AudioSource>();
            (altavoz.spatialBlend, altavoz.rolloffMode, altavoz.playOnAwake) = (1f, AudioRolloffMode.Linear, false);
            (altavoz.minDistance, altavoz.maxDistance, altavoz.volume) = (cerca, lejos, UI.Preferencias.Efectos);
            altavoz.dopplerLevel = 0f;
            return altavoz;
        }

        static void Sencillo(Renderer pintor)
        {
            (pintor.shadowCastingMode, pintor.receiveShadows) = (ShadowCastingMode.Off, false);
            (pintor.lightProbeUsage, pintor.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
        }

        static void Marcar(RaycastHit piso)
        {
            var mancha = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(mancha.GetComponent<Collider>());
            mancha.name = "Marca";
            Mapa.Dejar(mancha.transform);
            mancha.transform.SetPositionAndRotation(piso.point + piso.normal * 0.02f, Quaternion.LookRotation(-piso.normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            mancha.transform.localScale = Vector3.one * 2.6f;
            mancha.GetComponent<Renderer>().sharedMaterial = marca;
            Sencillo(mancha.GetComponent<Renderer>());
            Destroy(mancha, SegundosDeMarca);
        }

        static void Preparar()
        {
            if (malla != null)
                return;
            pintura = new Material(Resources.Load<Shader>("Efectos/Explosion"));
            marca = new Material(Resources.Load<Shader>("Mapas/MapaSombra"));
            sonido = Resources.Load<AudioClip>("Sonidos/explosion");
            // Cuatro esquinas por trozo; qué es y cómo se mueve lo dicen sus números al azar.
            var (puntos, azar, caras) = (new Vector3[Trozos * 4], new Vector4[Trozos * 4], new int[Trozos * 6]);
            var suerte = new System.Random(5);
            float Uno() => (float)suerte.NextDouble();
            for (var i = 0; i < Trozos; i++)
            {
                // 0, fogonazo; 1, fuego; 2, humo; 3, polvo a ras de suelo; 4, chispas y tierra.
                var clase = i < 2 ? 0 : i < 16 ? 1 : i < 28 ? 2 : i < 40 ? 3 : 4;
                var suyo = new Vector4(Uno(), Uno(), Uno(), clase + 0.8f * Uno());
                for (var k = 0; k < 4; k++)
                    (puntos[i * 4 + k], azar[i * 4 + k]) = (new Vector3(k is 1 or 2 ? 1f : -1f, k > 1 ? 1f : -1f, 0f), suyo);
                new[] { 0, 1, 2, 0, 2, 3 }.CopyTo(caras, i * 6);
                for (var k = 0; k < 6; k++)
                    caras[i * 6 + k] += i * 4;
            }
            malla = new Mesh { name = "Explosion", vertices = puntos };
            malla.SetUVs(0, azar);
            malla.triangles = caras;
        }

        void Pintar()
        {
            bloque.SetFloat(Edad, Time.time - inicio);
            pintor.SetPropertyBlock(bloque);
        }

        void Update()
        {
            pintor.enabled = Time.time < inicio + Segundos;
            Pintar();
        }
    }
}
