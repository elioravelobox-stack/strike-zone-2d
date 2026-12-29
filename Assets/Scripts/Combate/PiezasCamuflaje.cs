using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Le pone a las piezas de un camuflaje su malla, que en la app va guardada aparte.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class PiezasCamuflaje : MonoBehaviour
    {
        public MallaGuardada malla;

        public void Montar() => GetComponent<MeshFilter>().sharedMesh = malla.Malla;
    }
}
