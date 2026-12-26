using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Piezas simples para armar modelos sin descargar recursos externos.</summary>
    static class Bloques
    {
        public static GameObject Cubo(Transform padre, string nombre, Vector3 posicion, Vector3 tamano, Material material,
            bool recibeDisparos = false)
        {
            var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubo.name = nombre;
            cubo.transform.SetParent(padre, false);
            cubo.transform.localPosition = posicion;
            cubo.transform.localScale = tamano;
            cubo.GetComponent<MeshRenderer>().sharedMaterial = material;
            cubo.GetComponent<BoxCollider>().enabled = recibeDisparos;
            return cubo;
        }

        /// <summary>Cilindro tumbado a lo largo de Z, para cañones.</summary>
        public static GameObject Tubo(Transform padre, string nombre, Vector3 posicion, float grosor, float largo, Material material)
        {
            var tubo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tubo.name = nombre;
            tubo.transform.SetParent(padre, false);
            tubo.transform.localPosition = posicion;
            tubo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tubo.transform.localScale = new Vector3(grosor, largo * 0.5f, grosor);
            tubo.GetComponent<MeshRenderer>().sharedMaterial = material;
            tubo.GetComponent<CapsuleCollider>().enabled = false;
            return tubo;
        }

        public static Material Pintar(Material original, Color color) => new(original) { color = color };
    }
}
