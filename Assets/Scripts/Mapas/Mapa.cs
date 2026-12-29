using System.Linq;
using LightWars.Partida;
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

        static Mapa abierto;

        [SerializeField] Transform[] inicios;
        [SerializeField] Vector3 sol = Vector3.up;
        [SerializeField] Color colorSol = Color.white;
        [SerializeField] Color cielo = Color.gray;
        [SerializeField] Color suelo = Color.gray;
        [SerializeField] Color niebla = Color.gray;
        [SerializeField] Color nieblaSol = Color.gray;
        [SerializeField] float espesor = 0.02f;

        // Los cinco del lado azul y los cinco del rojo, cuando se juega por escuadras.
        Transform[] deEscuadra;

        /// <summary>Hacia dónde está el sol.</summary>
        public Vector3 HaciaSol => sol;

        public static Mapa Abrir(string clave) =>
            Instantiate(Resources.Load<GameObject>("Mapas/" + clave)).GetComponent<Mapa>();

        /// <summary>
        /// Sitio de inicio de un jugador: de 0 a 5 si van todos contra todos, repartidos por el borde; por escuadras, del 0 al 4 juntos en un
        /// lado y del 5 al 9 en el contrario.
        /// </summary>
        public Transform Inicio(int puesto, bool porEscuadras = false) =>
            porEscuadras ? (deEscuadra ??= Agrupar())[puesto % deEscuadra.Length] : inicios[puesto % inicios.Length];

        // Cada escuadra sale alrededor del sitio más apartado de su lado: así quedan en esquinas opuestas y ninguna ve a la otra al empezar.
        // En todos los teléfonos sale el mismo reparto.
        Transform[] Agrupar()
        {
            var rejilla = new RejillaMapa();
            return new[] { 1f, -1f }.SelectMany(lado =>
            {
                var centro = inicios.Where(i => i.position.z * lado > 0f).OrderByDescending(i => i.position.magnitude).First();
                return rejilla.Alrededor(centro.position, Escuadra.Cupo).Select(lugar =>
                {
                    var inicio = new GameObject("Inicio de escuadra").transform;
                    inicio.SetParent(transform, false);
                    inicio.SetPositionAndRotation(lugar, centro.rotation);
                    return inicio;
                });
            }).ToArray();
        }

        public void Configurar(Transform[] inicios, Vector3 sol, Color colorSol, Color cielo, Color suelo, Color niebla, Color nieblaSol,
            float espesor) =>
            (this.inicios, this.sol, this.colorSol, this.cielo, this.suelo, this.niebla, this.nieblaSol, this.espesor) =
            (inicios, sol, colorSol, cielo, suelo, niebla, nieblaSol, espesor);

        /// <summary>Luz para los brazos en el modo real, donde no hay ningún mapa abierto.</summary>
        public static void AlumbrarSinMapa()
        {
            if (abierto != null)
                return;
            Shader.SetGlobalVector(Niebla, Vector4.zero);
            Shader.SetGlobalVector(NieblaSol, Vector4.zero);
            Shader.SetGlobalVector(Sol, new Vector3(0.35f, 0.8f, -0.5f).normalized);
            Shader.SetGlobalVector(ColorSol, new Color(0.9f, 0.86f, 0.8f));
            Shader.SetGlobalVector(Cielo, new Color(0.5f, 0.54f, 0.6f));
            Shader.SetGlobalVector(Suelo, new Color(0.22f, 0.2f, 0.18f));
        }

        void OnEnable()
        {
            abierto = this;
            Shader.SetGlobalVector(Niebla, new Vector4(niebla.linear.r, niebla.linear.g, niebla.linear.b, espesor));
            Shader.SetGlobalVector(NieblaSol, nieblaSol.linear);
            Shader.SetGlobalVector(Sol, sol);
            Shader.SetGlobalVector(ColorSol, colorSol);
            Shader.SetGlobalVector(Cielo, cielo);
            Shader.SetGlobalVector(Suelo, suelo);
        }
    }
}
