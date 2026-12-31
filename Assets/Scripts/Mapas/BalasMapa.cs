using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>El trazo de cada bala, la chispa donde pega y lo que deja en la pared. Se reutilizan siempre los mismos.</summary>
    public sealed class BalasMapa : MonoBehaviour
    {
        const int Cuantas = 16;
        const float Segundos = 0.07f;
        static readonly int Tinte = Shader.PropertyToID("_Tinte");
        static readonly Color Fuego = new(1f, 0.78f, 0.42f);
        static readonly Color Golpe = new(1f, 0.16f, 0.08f);

        readonly LineRenderer[] trazos = new LineRenderer[Cuantas];
        readonly Transform[] chispas = new Transform[Cuantas];
        readonly float[] horas = new float[Cuantas];
        Material trazado;
        Material claro;
        Material rojo;
        int siguiente;
        Impactos impactos;

        void Awake()
        {
            impactos = new GameObject("Impactos").AddComponent<Impactos>();
            impactos.transform.SetParent(transform, false);
            trazado = Pintura("MapaTrazo", Fuego);
            claro = Pintura("MapaChispa", Fuego);
            rojo = Pintura("MapaChispa", Golpe);
            for (var i = 0; i < Cuantas; i++)
            {
                horas[i] = float.MinValue;
                var trazo = trazos[i] = new GameObject("Trazo").AddComponent<LineRenderer>();
                trazo.transform.SetParent(transform, false);
                trazo.sharedMaterial = trazado;
                trazo.positionCount = 2;
                (trazo.startWidth, trazo.endWidth) = (0.012f, 0.03f);
                trazo.enabled = false;
                var chispa = new GameObject("Chispa", typeof(MeshFilter), typeof(MeshRenderer));
                chispa.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                chispa.transform.SetParent(transform, false);
                chispa.SetActive(false);
                chispas[i] = chispa.transform;
            }
        }

        static Material Pintura(string sombreado, Color color)
        {
            var pintura = new Material(Resources.Load<Shader>("Mapas/" + sombreado));
            pintura.SetColor(Tinte, color);
            return pintura;
        }

        /// <param name="normal">Hacia dónde mira lo que golpeó, o cero si se perdió en el aire.</param>
        public void Trazar(Vector3 desde, Vector3 hasta, Vector3 normal, bool aAlguien)
        {
            var i = siguiente;
            siguiente = (i + 1) % Cuantas;
            horas[i] = Time.time;
            trazos[i].enabled = true;
            trazos[i].SetPosition(0, desde);
            trazos[i].SetPosition(1, hasta);
            chispas[i].gameObject.SetActive(normal != Vector3.zero);
            if (normal == Vector3.zero)
                return;
            chispas[i].GetComponent<Renderer>().sharedMaterial = aAlguien ? rojo : claro;
            chispas[i].position = hasta + normal * 0.03f;
            if (!aAlguien)
                impactos.Golpe(hasta, normal, true);
        }

        void Update()
        {
            for (var i = 0; i < Cuantas; i++)
            {
                var edad = (Time.time - horas[i]) / Segundos;
                if (edad > 1f && trazos[i].enabled)
                    trazos[i].enabled = false;
                if (!chispas[i].gameObject.activeSelf)
                    continue;
                // La chispa dura el doble que el trazo y crece mientras se apaga.
                chispas[i].localScale = Vector3.one * Mathf.Lerp(0.12f, 0.34f, edad / 2f);
                if (edad > 2f)
                    chispas[i].gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            Destroy(trazado);
            Destroy(claro);
            Destroy(rojo);
        }
    }
}
