using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Blanco de práctica que flota mirando al jugador. Cae con tres impactos del rifle.</summary>
    public sealed class Dron : MonoBehaviour
    {
        const int VidaInicial = 30;
        const float SegundosDeDestello = 0.1f;

        static readonly Color ColorCuerpo = new(0.75f, 0.16f, 0.14f);

        int vida = VidaInicial;
        Transform jugador;
        Vector3 centro;
        float fase;
        float vaiven;
        float finDestello;
        Material cuerpo;
        Material oscuro;

        /// <param name="vaiven">Cuánto se mueve de su sitio: 1 es lo normal.</param>
        public static Dron Crear(Vector3 posicion, Transform jugador, Material materialBase, float vaiven)
        {
            var dron = new GameObject("Dron").AddComponent<Dron>();
            dron.transform.position = posicion;
            dron.centro = posicion;
            dron.jugador = jugador;
            dron.vaiven = vaiven;
            dron.fase = Random.Range(0f, 10f);
            dron.cuerpo = Bloques.Pintar(materialBase, ColorCuerpo);
            dron.oscuro = Bloques.Pintar(materialBase, new Color(0.1f, 0.1f, 0.12f));

            var t = dron.transform;
            Bloques.Cubo(t, "Cuerpo", Vector3.zero, new Vector3(0.5f, 0.3f, 0.4f), dron.cuerpo, recibeDisparos: true);
            Bloques.Cubo(t, "Brazos", new Vector3(0f, 0.12f, 0f), new Vector3(1.05f, 0.06f, 0.1f), dron.oscuro, recibeDisparos: true);
            Bloques.Cubo(t, "HeliceIzquierda", new Vector3(-0.5f, 0.18f, 0f), new Vector3(0.36f, 0.02f, 0.36f), dron.oscuro);
            Bloques.Cubo(t, "HeliceDerecha", new Vector3(0.5f, 0.18f, 0f), new Vector3(0.36f, 0.02f, 0.36f), dron.oscuro);
            Bloques.Cubo(t, "Ojo", new Vector3(0f, 0f, 0.21f), new Vector3(0.14f, 0.14f, 0.03f), dron.oscuro);
            return dron;
        }

        /// <summary>Devuelve true si este impacto lo derribó.</summary>
        public bool RecibirImpacto(int dano)
        {
            vida -= dano;
            finDestello = Time.time + SegundosDeDestello;
            return vida <= 0;
        }

        void Update()
        {
            var t = Time.time + fase;
            transform.position = centro + new Vector3(Mathf.Sin(t * 0.9f) * 0.5f, Mathf.Sin(t * 1.7f) * 0.15f, 0f) * vaiven;
            transform.LookAt(jugador);
            cuerpo.color = Time.time < finDestello ? Color.white : ColorCuerpo;
        }

        void OnDestroy()
        {
            Destroy(cuerpo);
            Destroy(oscuro);
        }
    }
}
