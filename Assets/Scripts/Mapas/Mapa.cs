using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Un mapa ya construido: dónde empieza cada jugador y cómo son su luz y su bruma. Lo crean las herramientas del menú
    /// LightWars > Mapas y se carga de Assets/Resources/Mapas solo al jugar en él.
    /// </summary>
    public sealed class Mapa : MonoBehaviour
    {
        static readonly int Niebla = Shader.PropertyToID("_MapaNiebla");
        static readonly int NieblaSol = Shader.PropertyToID("_MapaNieblaSol");
        static readonly int Sol = Shader.PropertyToID("_MapaSol");
        static readonly int ColorSol = Shader.PropertyToID("_MapaColorSol");
        static readonly int Cielo = Shader.PropertyToID("_MapaCielo");
        static readonly int Suelo = Shader.PropertyToID("_MapaSuelo");

        [SerializeField] Transform[] inicios;
        [SerializeField] Vector3 sol = Vector3.up;
        [SerializeField] Color colorSol = Color.white;
        [SerializeField] Color cielo = Color.gray;
        [SerializeField] Color suelo = Color.gray;
        [SerializeField] Color niebla = Color.gray;
        [SerializeField] Color nieblaSol = Color.gray;
        [SerializeField] float espesor = 0.02f;

        /// <summary>Hacia dónde está el sol.</summary>
        public Vector3 HaciaSol => sol;

        public static Mapa Abrir(string clave) =>
            Instantiate(Resources.Load<GameObject>("Mapas/" + clave)).GetComponent<Mapa>();

        /// <summary>Sitio de inicio de un jugador, de 0 a 5.</summary>
        public Transform Inicio(int puesto) => inicios[puesto % inicios.Length];

        public void Configurar(Transform[] inicios, Vector3 sol, Color colorSol, Color cielo, Color suelo, Color niebla, Color nieblaSol,
            float espesor) =>
            (this.inicios, this.sol, this.colorSol, this.cielo, this.suelo, this.niebla, this.nieblaSol, this.espesor) =
            (inicios, sol, colorSol, cielo, suelo, niebla, nieblaSol, espesor);

        void OnEnable()
        {
            Shader.SetGlobalVector(Niebla, new Vector4(niebla.linear.r, niebla.linear.g, niebla.linear.b, espesor));
            Shader.SetGlobalVector(NieblaSol, nieblaSol.linear);
            Shader.SetGlobalVector(Sol, sol);
            Shader.SetGlobalVector(ColorSol, colorSol);
            Shader.SetGlobalVector(Cielo, cielo);
            Shader.SetGlobalVector(Suelo, suelo);
        }
    }
}
