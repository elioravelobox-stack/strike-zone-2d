using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Pelear en un mapa sin amigos ni conexión, todos contra todos y contra contrincantes que juegan como personas (<see cref="Bot"/>).
    /// Quien cae vuelve a aparecer lejos de los demás.
    /// </summary>
    public sealed class PracticaMapa : MonoBehaviour
    {
        const int Contrincantes = 5;
        const float SegundosEntreIdeas = 0.05f;
        const float SegundosEntreMovimientos = 0.1f;
        // Los que vuelven a aparecer son mejores si quien juega gana, y más flojos si pierde.
        const float HabilidadInicial = 0.5f;
        const float SubePorBaja = 0.05f;
        const float BajaPorCaida = 0.08f;
        // Más armas tiradas que estas no caben sin que el teléfono se resienta: se va la más vieja.
        const int SueltasComoMucho = 8;
        // Entre una granada y la siguiente de cada contrincante, y a qué distancia se anima a lanzarla.
        const float PausaDeGranadaMinima = 14f, PausaDeGranadaMaxima = 38f;
        const float CercaParaGranada = 7.5f, LejosParaGranada = 15f;

        static readonly string[] Apodos =
        {
            "Lobo_77", "ElZorro", "Kira99", "TitanMX", "NocheRoja", "Rayo_12", "Sombra", "DarkLeo", "Mamba", "Halcon7", "ZetaPro", "Coyote",
            "Vexx", "ElMudo", "Trueno22", "Pantera_", "Nico_GG", "Cobra33", "Lince", "Fantasma", "RexKiller", "Aguila_01", "Drako", "Tormenta"
        };

        sealed class Contrincante
        {
            public Bot bot;
            public Rival rival;
            public DatosCamuflaje camuflaje;
            public float proximaGranada;
        }

        readonly List<Contrincante> contrincantes = new();
        readonly List<Combatiente> todos = new();
        readonly Combatiente yo = new() { Nombre = "Tú" };
        JugadorMapa jugador;
        HudPartida hud;
        RejillaMapa rejilla;
        List<Transform> inicios;
        float habilidad = HabilidadInicial;
        float proximaIdea;
        float proximoMovimiento;
        ArmasSueltas sueltas;
        long ultimaSuelta;

        public JugadorMapa Jugador => jugador;
        /// <summary>Para las pruebas: con esto se quedan quietos y no disparan.</summary>
        public static bool Pacificos { get; set; }
        public IEnumerable<Bot> Bots => contrincantes.Select(c => c.bot);
        public int Vida => yo.Vida;
        public int Blindaje => yo.Blindaje;
        public ArmasSueltas Sueltas => sueltas;

        public async Task AbrirAsync(DatosMapa mapa, DatosPersonaje personaje, DatosArma arma, DatosCamuflaje camuflaje, Color color, System.Func<Task> salir,
            DatosChaleco chaleco = null)
        {
            jugador = await JugadorMapa.EntrarAsync(mapa, 0, personaje, arma, camuflaje, color);
            hud = HudPartida.Crear(salir, enMapa: true);
            hud.MostrarPractica();
            var plano = hud.PonerPlano(jugador, color);
            jugador.AlImpactar += Impactar;
            jugador.AlDisparar += () => yo.UltimoDisparo = Time.time;
            jugador.AlLanzar += granada =>
            {
                yo.Granadas = jugador.Granadas;
                Granada.Lanzar(granada, centro => Estallar(yo, centro));
            };
            yo.Chaleco = chaleco ?? CatalogoChalecos.Todos[0];
            jugador.PonerGranadas(yo.Granadas);
            sueltas = new GameObject("ArmasSueltas").AddComponent<ArmasSueltas>();
            rejilla = new RejillaMapa(jugador.Mapa.Medio);
            inicios = Enumerable.Range(0, jugador.Mapa.CuantosInicios).Select(i => jugador.Mapa.Inicio(i)).Distinct().ToList();
            Seguir();
            todos.Add(yo);
            var colores = Vision.ColorRopa.Todos;
            var apodos = Apodos.OrderBy(_ => Random.value).ToArray();
            var posibles = CatalogoArmas.Todas.Where(mapa.Admite).ToArray();
            for (var i = 0; i < Contrincantes; i++)
            {
                var suya = posibles[Random.Range(0, posibles.Length)];
                var inicio = jugador.Mapa.Inicio(i % (inicios.Count - 1) + 1);
                var bot = new Bot(apodos[i], suya, rejilla, Mathf.Clamp(habilidad + Random.Range(-0.15f, 0.25f), 0.15f, 0.95f));
                bot.Aparecer(inicio.position, inicio.eulerAngles.y);
                bot.Chaleco = CatalogoChalecos.Todos[0];
                var pinta = CatalogoCamuflajes.Todos[Random.Range(0, CatalogoCamuflajes.Todos.Length)];
                var rival = Rival.Crear("practica" + i, CatalogoPersonajes.Todos[Random.Range(0, CatalogoPersonajes.Todos.Length)].Modelo, suya,
                    pinta, colores[(i + 1) % colores.Length].Muestra, inicio, 0, jugador.Balas);
                if (plano != null)
                    plano.Anadir(rival);
                contrincantes.Add(new Contrincante { bot = bot, rival = rival, camuflaje = pinta, proximaGranada = Time.time + Random.Range(PausaDeGranadaMinima, PausaDeGranadaMaxima) });
                todos.Add(bot);
            }
        }

        public void Cerrar()
        {
            foreach (var otro in contrincantes)
                Destroy(otro.rival.gameObject);
            contrincantes.Clear();
            todos.Clear();
            // Si el mapa no llegó a abrirse, faltan.
            if (sueltas != null)
                Destroy(sueltas.gameObject);
            if (hud != null)
                Destroy(hud.gameObject);
            if (jugador != null)
                jugador.Salir();
            jugador = null;
        }

        void Impactar(Rival rival)
        {
            if (!rival.Protegido)
                Herir(contrincantes.Find(c => c.rival == rival).bot, yo, jugador.Arma.Datos.Dano);
        }

        // A todos los que alcance, menos a quien la lanzó.
        void Estallar(Combatiente quien, Vector3 centro)
        {
            if (jugador == null)
                return;
            foreach (var otro in todos.Where(c => c != quien && !c.Protegido && Granada.Alcanza(centro, c.Lugar, Medidas.Alto(c.Postura))).ToArray())
            {
                if (quien == yo)
                    jugador.Hud.MarcarImpacto();
                Herir(otro, quien, Granada.Dano, conGranada: true);
            }
        }

        // La lanza por encima, hacia donde está su rival, con algún error.
        void PensarEnGranada(Contrincante c)
        {
            if (Time.time < c.proximaGranada || c.bot.Granadas <= 0 || c.bot.Rival is not { Protegido: false } rival || c.bot.Recargando || c.bot.EnElAire)
                return;
            var hacia = rival.Lugar - c.bot.Lugar;
            var lejos = new Vector2(hacia.x, hacia.z).magnitude;
            if (lejos is < CercaParaGranada or > LejosParaGranada || Mathf.Abs(hacia.y) > 2f)
                return;
            c.proximaGranada = Time.time + Random.Range(PausaDeGranadaMinima, PausaDeGranadaMaxima);
            var giro = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg + Random.Range(-5f, 5f);
            var ojos = c.bot.Ojos;
            // Con una pared delante le volvería a los pies.
            if (Physics.SphereCast(ojos, 0.15f, Quaternion.Euler(0f, giro, 0f) * Vector3.forward, out _, 3.5f, Capas.Mapa))
                return;
            c.bot.Granadas--;
            c.rival.Lanzar();
            // Más cerca, más floja: el bote y lo que rueda ponen el resto.
            var sale = Granada.Preparar(ojos, Quaternion.Euler(-Mathf.Lerp(2f, 9f, Mathf.InverseLerp(CercaParaGranada, LejosParaGranada, lejos)), giro, 0f), Vector3.zero);
            sale.velocidad *= Mathf.Lerp(0.6f, 0.86f, Mathf.InverseLerp(CercaParaGranada, LejosParaGranada, lejos));
            Granada.Lanzar(sale, centro => Estallar(c.bot, centro), peligrosa: true);
        }

        // Donde cayó, un minuto. Quien pase por encima se la queda.
        void Tirar(DatosArma arma, DatosCamuflaje camuflaje, Vector3 lugar)
        {
            sueltas.Poner(++ultimaSuelta, arma, camuflaje, lugar);
            if (sueltas.Todas.Count > SueltasComoMucho)
                sueltas.Quitar(sueltas.Todas.Min(s => s.id));
        }

        void Tomar(ArmasSueltas.Suelta arma)
        {
            var antes = jugador.Segunda;
            sueltas.Quitar(arma.id);
            // La que ya había tomado se queda en su lugar.
            if (antes != null)
                sueltas.Poner(++ultimaSuelta, antes.Datos, antes.Camuflaje, arma.lugar);
            jugador.PonerSegunda(arma.arma, arma.camuflaje);
            hud.Avisar("Tomaste: " + arma.arma.Nombre);
        }

        void Herir(Combatiente victima, Combatiente quien, int dano, bool conGranada = false)
        {
            if (!victima.Herir(dano, quien, conGranada))
            {
                if (contrincantes.Find(c => c.bot == victima) is { } herido)
                    herido.rival.Herir();
                return;
            }
            var inicio = LejosDeTodos(victima);
            if (victima == yo)
            {
                habilidad = Mathf.Max(0.2f, habilidad - BajaPorCaida);
                Tirar(jugador.Arma.Datos, jugador.Arma.Camuflaje, jugador.Caminante.transform.position);
                jugador.Reaparecer(inicio);
                jugador.PonerGranadas(yo.Granadas);
                hud.AvisarCaida($"Te eliminó {quien.Nombre}", $"Bajas: {yo.Bajas}   ·   Caídas: {yo.Caidas}");
                return;
            }
            hud.Avisar(quien == yo ? $"Eliminaste a {victima.Nombre}" : $"{quien.Nombre} eliminó a {victima.Nombre}");
            var otro = contrincantes.Find(c => c.bot == victima);
            if (quien == yo)
            {
                habilidad = Mathf.Min(0.95f, habilidad + SubePorBaja);
                otro.bot.Habilidad = Mathf.Clamp(habilidad + Random.Range(-0.15f, 0.25f), 0.15f, 0.95f);
            }
            Tirar(otro.bot.Arma, otro.camuflaje, victima.Lugar);
            otro.rival.CambiarInicio(inicio);
            otro.rival.AnotarCaidas(victima.Caidas, vivo: true);
            otro.bot.Aparecer(inicio.position, inicio.eulerAngles.y);
        }

        Transform LejosDeTodos(Combatiente quien) =>
            inicios.OrderByDescending(i => todos.Where(c => c != quien).Min(c => (c.Lugar - i.position).sqrMagnitude) * Random.Range(0.7f, 1f)).First();

        // Los contrincantes ven y oyen a quien juega con los mismos datos que se mandarían por la red.
        void Seguir()
        {
            var caminante = jugador.Caminante;
            (yo.Lugar, yo.Velocidad, yo.Postura, yo.Giro) = (caminante.transform.position, caminante.Marcha, caminante.Postura, caminante.Giro);
        }

        void Update()
        {
            if (jugador == null || contrincantes.Count == 0)
                return;
            Seguir();
            var enMira = jugador.EnLaMira(out _, out _);
            var visto = enMira == null ? null : contrincantes.Find(c => c.rival == enMira);
            jugador.Hud.MostrarRival(visto == null ? null : visto.rival.Protegido ? $"{visto.bot.Nombre} · protegido" : $"{visto.bot.Nombre} · {visto.bot.Vida} de vida" + (visto.bot.Blindaje > 0 ? $" + {visto.bot.Blindaje}" : ""));
            jugador.Hud.Mostrar(jugador.Arma.Balas, jugador.Arma.Datos.Cargador, jugador.Arma.Recargando, $"Bajas: {yo.Bajas}");
            hud.MostrarVida(yo.Vida, yo.Caidas);
            hud.MostrarBlindaje(yo.Blindaje, yo.Chaleco.Blindaje);
            sueltas.Ofrecer(jugador, Tomar);

            if (Time.time >= proximaIdea)
            {
                proximaIdea = Time.time + SegundosEntreIdeas;
                foreach (var otro in contrincantes)
                {
                    if (Pacificos)
                        continue;
                    otro.bot.Pensar(SegundosEntreIdeas, todos, Tirar);
                    PensarEnGranada(otro);
                }
            }
            if (Time.time < proximoMovimiento)
                return;
            proximoMovimiento = Time.time + SegundosEntreMovimientos;
            for (var i = 0; i < contrincantes.Count; i++)
                Mover(contrincantes[i], i + 1);
        }

        // La bala le da al primero que encuentre, si no hay una pared antes.
        void Tirar(Bot quien, Vector3 desde, Vector3 hacia)
        {
            var (victima, lejos) = ((Combatiente)null, JugadorMapa.Alcance);
            foreach (var otro in todos)
            {
                if (otro != quien && otro.Alcanzado(desde, hacia) is var d && d < lejos)
                    (victima, lejos) = (otro, d);
            }
            if (victima != null && !Physics.Raycast(desde, hacia, lejos, Capas.Vista))
                Herir(victima, quien, quien.Arma.Dano);
        }

        // Se mueven con los mismos mensajes que llegarían de otro teléfono.
        static void Mover(Contrincante c, int puesto) => c.rival.Recibir(new Movimiento
        {
            puesto = (byte)puesto, posicion = c.bot.Lugar, giro = c.bot.Giro, altura = c.bot.Altura, postura = c.bot.Postura, corriendo = c.bot.Corriendo, enElAire = c.bot.EnElAire,
            apuntando = c.bot.Apuntando, recargando = c.bot.Recargando, reapariciones = (byte)c.bot.Caidas, disparos = c.bot.Disparos,
            reloj = (ushort)((long)(Time.realtimeSinceStartupAsDouble * 1000.0) & 0xFFFF)
        });
    }
}
