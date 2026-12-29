using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Recorrer un mapa sin amigos ni conexión: tres personajes pasean por él, y al eliminarlos vuelven a aparecer.
    /// </summary>
    public sealed class PracticaMapa : MonoBehaviour
    {
        const int Paseantes = 3;
        const float SegundosEntrePasos = 0.1f;
        const float Velocidad = 2.6f;
        // Cada tantos pasos, un tiro.
        const int PasosEntreTiros = 3;
        const int TirosComoMucho = 4;

        sealed class Paseante
        {
            public Rival rival;
            public DatosPersonaje personaje;
            public List<Vector3> ruta = new();
            public Vector3 lugar;
            public float giro;
            public float parado;
            public bool agachado;
            public int vida = 100;
            public int caidas;
            /// <summary>Los tiros que le quedan por dar en esta parada, y los que lleva en total.</summary>
            public int rafaga;
            public byte disparos;
        }

        readonly List<Paseante> paseantes = new();
        JugadorMapa jugador;
        HudPartida hud;
        RejillaMapa rejilla;
        float proximoPaso;
        int bajas;

        public JugadorMapa Jugador => jugador;

        public async Task AbrirAsync(DatosMapa mapa, DatosPersonaje personaje, DatosArma arma, DatosCamuflaje camuflaje, Color color, System.Func<Task> salir)
        {
            jugador = await JugadorMapa.EntrarAsync(mapa, 0, personaje, arma, camuflaje, color);
            hud = HudPartida.Crear(salir, enMapa: true);
            hud.MostrarPractica();
            var plano = hud.PonerPlano(jugador, color);
            jugador.AlImpactar += Impactar;
            rejilla = new RejillaMapa();
            var colores = Vision.ColorRopa.Todos;
            for (var i = 0; i < Paseantes; i++)
            {
                var otro = CatalogoPersonajes.Todos[Random.Range(0, CatalogoPersonajes.Todos.Length)];
                var inicio = jugador.Mapa.Inicio(i + 1);
                var paseante = new Paseante { personaje = otro, lugar = inicio.position, giro = inicio.eulerAngles.y };
                paseante.rival = Rival.Crear("practica" + i, otro.Clave, CatalogoArmas.Todas[Random.Range(0, CatalogoArmas.Todas.Length)],
                    CatalogoCamuflajes.Todos[Random.Range(0, CatalogoCamuflajes.Todos.Length)], colores[(i + 1) % colores.Length].Muestra, inicio, 0, jugador.Balas);
                if (plano != null)
                    plano.Anadir(paseante.rival);
                paseantes.Add(paseante);
            }
        }

        public void Cerrar()
        {
            foreach (var paseante in paseantes)
                Destroy(paseante.rival.gameObject);
            paseantes.Clear();
            // Si el mapa no llegó a abrirse, faltan.
            if (hud != null)
                Destroy(hud.gameObject);
            if (jugador != null)
                jugador.Salir();
            jugador = null;
            bajas = 0;
        }

        void Impactar(Rival rival)
        {
            var paseante = paseantes.Find(p => p.rival == rival);
            if (rival.Protegido)
                return;
            paseante.vida -= jugador.Arma.Datos.Dano;
            if (paseante.vida > 0)
                return;
            bajas++;
            hud.Avisar($"Eliminaste a {paseante.personaje.Nombre}");
            paseante.vida = 100;
            paseante.caidas++;
            rival.AnotarCaidas(paseante.caidas, vivo: true);
            paseante.lugar = rival.transform.position;
            paseante.ruta.Clear();
            paseante.parado = 1f;
        }

        void Update()
        {
            if (jugador == null)
                return;
            var enMira = jugador.EnLaMira(out _, out _);
            var visto = enMira == null ? null : paseantes.Find(p => p.rival == enMira);
            jugador.Hud.MostrarRival(visto == null ? null : $"{visto.personaje.Nombre} · {visto.vida} de vida");
            jugador.Hud.Mostrar(jugador.Arma.Balas, jugador.Arma.Datos.Cargador, jugador.Arma.Recargando, $"Bajas: {bajas}");

            if (Time.time < proximoPaso)
                return;
            proximoPaso = Time.time + SegundosEntrePasos;
            for (var i = 0; i < paseantes.Count; i++)
                Pasear(paseantes[i], i + 1);
        }

        // Se mueven con los mismos mensajes que llegarían de otro teléfono.
        void Pasear(Paseante p, int puesto)
        {
            p.parado -= SegundosEntrePasos;
            if (p.parado <= 0f && p.ruta.Count == 0)
            {
                p.ruta = rejilla.Ruta(p.lugar, rejilla.LugarLibre());
                p.parado = Random.Range(0.5f, 2.5f);
                p.agachado = Random.value < 0.4f;
                // No hacen daño: disparan para oírlos y para que se les vea en el plano.
                p.rafaga = Random.Range(0, TirosComoMucho + 1) * PasosEntreTiros;
            }
            else if (p.parado <= 0f)
            {
                p.agachado = false;
                var falta = p.ruta[0] - p.lugar;
                p.giro = Mathf.MoveTowardsAngle(p.giro, Mathf.Atan2(falta.x, falta.z) * Mathf.Rad2Deg, 36f);
                p.lugar = Vector3.MoveTowards(p.lugar, p.ruta[0], Velocidad * SegundosEntrePasos);
                if (p.lugar == p.ruta[0])
                    p.ruta.RemoveAt(0);
            }
            if (p.parado > 0f && p.rafaga > 0 && --p.rafaga % PasosEntreTiros == 0)
                p.disparos++;
            p.rival.Recibir(new Movimiento
            {
                puesto = (byte)puesto, posicion = p.lugar, giro = p.giro, agachado = p.agachado, reapariciones = (byte)p.caidas, disparos = p.disparos,
                reloj = (ushort)((long)(Time.realtimeSinceStartupAsDouble * 1000.0) & 0xFFFF)
            });
        }
    }

    /// <summary>Por dónde se puede caminar a ras de suelo, en cuadros de un metro. Se calcula al entrar en el mapa.</summary>
    public sealed class RejillaMapa
    {
        const int Medio = 22;
        const int Lado = Medio * 2 + 1;

        readonly bool[] libre = new bool[Lado * Lado];

        public RejillaMapa()
        {
            for (var i = 0; i < libre.Length; i++)
            {
                var pie = Centro(i);
                libre[i] = !Physics.CheckCapsule(pie + Vector3.up * 0.6f, pie + Vector3.up * 1.5f, 0.45f, Capas.Mapa | Capas.Limite);
            }
        }

        static Vector3 Centro(int i) => new(i % Lado - Medio, 0f, i / Lado - Medio);

        static int Cuadro(Vector3 p) =>
            (Mathf.Clamp(Mathf.RoundToInt(p.z), -Medio, Medio) + Medio) * Lado + Mathf.Clamp(Mathf.RoundToInt(p.x), -Medio, Medio) + Medio;

        public Vector3 LugarLibre()
        {
            int i;
            do
                i = Random.Range(0, libre.Length);
            while (!libre[i]);
            return Centro(i);
        }

        /// <summary>Un sitio y los libres más cercanos a los que se llega andando desde él, sin que nadie quede encima de otro.</summary>
        public List<Vector3> Alrededor(Vector3 centro, int cuantos)
        {
            const float separacion = 1.9f;
            var lugares = new List<Vector3> { centro };
            var visto = new bool[libre.Length];
            var cola = new Queue<int>();
            cola.Enqueue(Cuadro(centro));
            visto[Cuadro(centro)] = true;
            while (cola.Count > 0 && lugares.Count < cuantos)
            {
                var i = cola.Dequeue();
                if (lugares.TrueForAll(l => (l - Centro(i)).magnitude >= separacion))
                    lugares.Add(Centro(i));
                foreach (var j in Vecinos(i))
                {
                    if (visto[j] || !libre[j])
                        continue;
                    visto[j] = true;
                    cola.Enqueue(j);
                }
            }
            return lugares;
        }

        static IEnumerable<int> Vecinos(int i)
        {
            foreach (var (x, paso) in new[] { (1, 1), (-1, -1), (0, Lado), (0, -Lado) })
            {
                if (i + paso >= 0 && i + paso < Lado * Lado && i % Lado + x is >= 0 and < Lado)
                    yield return i + paso;
            }
        }

        /// <summary>Camino más corto, o vacío si no se puede llegar.</summary>
        public List<Vector3> Ruta(Vector3 desde, Vector3 hasta)
        {
            // Se busca desde el final, para leer el camino ya en orden.
            var (inicio, fin) = (Cuadro(desde), Cuadro(hasta));
            var siguiente = new int[libre.Length];
            System.Array.Fill(siguiente, -1);
            var cola = new Queue<int>();
            siguiente[fin] = fin;
            cola.Enqueue(fin);
            while (cola.Count > 0 && siguiente[inicio] < 0)
            {
                var i = cola.Dequeue();
                foreach (var j in Vecinos(i))
                {
                    if (siguiente[j] >= 0 || !libre[j] && j != inicio)
                        continue;
                    siguiente[j] = i;
                    cola.Enqueue(j);
                }
            }

            var ruta = new List<Vector3>();
            if (siguiente[inicio] < 0)
                return ruta;
            for (var i = inicio; i != fin;)
            {
                i = siguiente[i];
                ruta.Add(Centro(i));
            }
            return ruta;
        }
    }
}
