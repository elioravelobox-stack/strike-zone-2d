using System.Collections.Generic;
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
        static readonly int Lamparas = Shader.PropertyToID("_MapaLamparas");
        static readonly int Luces = Shader.PropertyToID("_MapaLuces");
        // Las que hacen brillar el suelo a la vez, como en Mapa.hlsl.
        const int LamparasALaVez = 4;

        static Mapa abierto;

        [SerializeField] Transform[] inicios;
        [SerializeField] Vector3 sol = Vector3.up;
        [SerializeField] Color colorSol = Color.white;
        [SerializeField] Color cielo = Color.gray;
        [SerializeField] Color suelo = Color.gray;
        [SerializeField] Color niebla = Color.gray;
        [SerializeField] Color nieblaSol = Color.gray;
        [SerializeField] float espesor = 0.02f;
        [SerializeField] float medio = 23f;
        [SerializeField] Vector3[] lamparas = System.Array.Empty<Vector3>();
        [SerializeField] Color[] luces = System.Array.Empty<Color>();
        [SerializeField] AireDelMapa aire;

        readonly Vector4[] sitios = new Vector4[LamparasALaVez];
        readonly Vector4[] colores = new Vector4[LamparasALaVez];
        readonly List<(float lejos, int cual)> cercanas = new();

        /// <summary>El relieve y los brillos de paredes y suelo. Se quitan en los teléfonos más justos.</summary>
        public static bool ConRelieve
        {
            set
            {
                if (value)
                    Shader.EnableKeyword("MAPA_RELIEVE");
                else
                    Shader.DisableKeyword("MAPA_RELIEVE");
            }
        }

        // Los cinco del lado azul y los cinco del rojo, cuando se juega por escuadras.
        Transform[] deEscuadra;

        /// <summary>Deja algo en el mapa abierto, para que al salir se vaya con él.</summary>
        public static void Dejar(Transform cosa)
        {
            if (abierto != null)
                cosa.SetParent(abierto.transform, true);
        }

        /// <summary>Hacia dónde está el sol.</summary>
        public Vector3 HaciaSol => sol;
        /// <summary>Metros del centro al borde más lejano.</summary>
        public float Medio => medio;
        public int CuantosInicios => inicios.Length;

        public static Mapa Abrir(string clave) =>
            Instantiate(Resources.Load<GameObject>("Mapas/" + clave)).GetComponent<Mapa>();

        /// <summary>
        /// Sitio de inicio de un jugador: si van todos contra todos, repartidos por el mapa; por escuadras, del 0 al 4 juntos en un
        /// lado y del 5 al 9 en el contrario.
        /// </summary>
        public Transform Inicio(int puesto, bool porEscuadras = false) =>
            porEscuadras ? (deEscuadra ??= Agrupar())[puesto % deEscuadra.Length] : inicios[puesto % inicios.Length];

        // Cada escuadra sale alrededor del sitio más apartado de su lado: así quedan en esquinas opuestas y ninguna ve a la otra al empezar.
        // En todos los teléfonos sale el mismo reparto.
        Transform[] Agrupar()
        {
            var rejilla = new RejillaMapa(medio);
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
            float espesor, float medio) =>
            (this.inicios, this.sol, this.colorSol, this.cielo, this.suelo, this.niebla, this.nieblaSol, this.espesor, this.medio) =
            (inicios, sol, colorSol, cielo, suelo, niebla, nieblaSol, espesor, medio);

        /// <param name="lamparas">Dónde está cada una, con su color.</param>
        public void Adornar((Vector3 lugar, Color color)[] lamparas, AireDelMapa aire)
        {
            this.lamparas = lamparas.Select(l => l.lugar).ToArray();
            luces = lamparas.Select(l => l.color).ToArray();
            this.aire = aire;
        }

        void Start()
        {
            if (aire.cuantas > 0)
                Aire.Crear(transform, aire);
        }

        // Las lámparas que brillan son las más cercanas a la cámara. La que está a punto de cambiarse por otra ya se ha apagado.
        void LateUpdate()
        {
            if (lamparas.Length > 0 && Muneco.Vista is var camara && camara != null)
                Encender(camara.transform.position);
        }

        /// <summary>Elige las lámparas que se reflejan para quien mira desde un punto.</summary>
        public void Encender(Vector3 desde)
        {
            cercanas.Clear();
            for (var i = 0; i < lamparas.Length; i++)
                cercanas.Add((Vector3.Distance(lamparas[i], desde), i));
            cercanas.Sort((a, b) => a.lejos.CompareTo(b.lejos));
            var tope = cercanas.Count > LamparasALaVez ? cercanas[LamparasALaVez].lejos : float.MaxValue;
            for (var i = 0; i < LamparasALaVez; i++)
            {
                if (i >= cercanas.Count)
                {
                    colores[i] = Vector4.zero;
                    continue;
                }
                var (lejos, cual) = cercanas[i];
                sitios[i] = lamparas[cual];
                sitios[i].w = 1f / 26f;
                colores[i] = luces[cual] * Mathf.Clamp01((tope - lejos) / 2.5f);
            }
            Shader.SetGlobalVectorArray(Lamparas, sitios);
            Shader.SetGlobalVectorArray(Luces, colores);
        }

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

        /// <summary>Luz de estudio para los personajes del menú: el sol de frente y un cielo frío que los recorta.</summary>
        public static void AlumbrarMenu()
        {
            if (abierto != null)
                return;
            Shader.SetGlobalVector(Niebla, Vector4.zero);
            Shader.SetGlobalVector(NieblaSol, Vector4.zero);
            Shader.SetGlobalVector(Sol, new Vector3(-0.55f, 0.75f, 0.6f).normalized);
            Shader.SetGlobalVector(ColorSol, new Color(1.25f, 1.12f, 0.95f));
            Shader.SetGlobalVector(Cielo, new Color(0.42f, 0.5f, 0.62f));
            Shader.SetGlobalVector(Suelo, new Color(0.24f, 0.21f, 0.18f));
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
