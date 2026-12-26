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

        public static Material Pintar(Material original, Color color) => new(original) { color = color };
    }
}
