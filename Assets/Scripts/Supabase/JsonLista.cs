using System;
using UnityEngine;

namespace LightWars.Backend
{
    /// <summary>JsonUtility no lee un arreglo en la raíz, que es lo que devuelve la API de datos.</summary>
    static class JsonLista
    {
        public static T[] Leer<T>(string json) =>
            JsonUtility.FromJson<Envoltura<T>>("{\"filas\":" + json + "}").filas;

        [Serializable]
        class Envoltura<T>
        {
            public T[] filas;
        }
    }
}
