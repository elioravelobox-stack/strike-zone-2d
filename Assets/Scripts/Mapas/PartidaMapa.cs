using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Partida;
using LightWars.Vision;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Partida en un mapa: une al jugador, a sus rivales y a la sala. Las vidas y el final los decide el servidor de la sala;
    /// por <see cref="CanalMovimiento"/> solo viaja dónde está cada uno.
    /// </summary>
    public sealed class PartidaMapa : MonoBehaviour
    {
        public const int VidasAlEmpezar = 3;
        const float SegundosEntreImpactos = 0.25f;
        const float SegundosEntreMovimientos = 0.1f;
        const float PacienciaConLaRed = 4f;

        const float SegundosEntreTomas = 0.7f;

        // Por rival y por el arma con la que se le dio: no todas hacen el mismo daño.
        readonly Dictionary<(string rival, bool segunda), int> impactosPorEnviar = new();
        readonly Dictionary<int, Rival> rivales = new();
        ControlSala sala;
        JugadorMapa jugador;
        HudPartida hud;
        CanalMovimiento canal;
        int rondaAbierta;
        int puesto;
        int caidas;
        float proximoImpacto;
        float proximoMovimiento;
        float ultimaConexion;
        bool enviando;
        ArmasSueltas sueltas;
        // Lanzadas que el servidor todavía no ha descontado.
        int granadasSinContar;
        byte granadasLanzadas;
        float proximaToma;
        bool tomando;

        /// <summary>El jugador dentro del mapa, o null si no hay partida o todavía se está cargando.</summary>
        public JugadorMapa Jugador => jugador;
        public IEnumerable<Rival> Rivales => rivales.Values;

        public void Iniciar(ControlSala sala)
        {
            this.sala = sala;
            sala.AlCambiar += Actualizar;
        }

        void Actualizar()
        {
            if (sala.Sala is not { Jugando: true, EnMapa: true } || sala.Yo == null)
            {
                Cerrar();
                return;
            }
            if (rondaAbierta != sala.Sala.ronda)
            {
                Cerrar();
                Abrir();
            }
            hud.Mostrar(sala.Sala, sala.Yo, sala.SinConexion);
            if (jugador != null)
                Revisar();
        }

        async void Abrir()
        {
            var ronda = rondaAbierta = sala.Sala.ronda;
            hud = HudPartida.Crear(sala.SalirAsync, enMapa: true);
            var datos = CatalogoMapas.Buscar(sala.Sala.mapa);
            if (datos == null)
            {
                hud.MostrarProblema("Tu versión del juego no tiene este mapa. Actualízala para jugar aquí.");
                return;
            }

            try
            {
                await EntrarAsync(datos, ronda);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this == null || rondaAbierta != ronda)
                    return;
                if (jugador != null)
                    jugador.Salir();
                jugador = null;
                hud.MostrarProblema("No se pudo abrir el mapa.\nSal y vuelve a entrar.\n\n"
                    + $"{SystemInfo.deviceModel} · {Application.version}\n{e.Message}");
            }
        }

        async Task EntrarAsync(DatosMapa datos, int ronda)
        {
            var yo = sala.Yo;
            var porEscuadras = sala.Sala.PorEscuadras;
            puesto = yo.puesto;
            caidas = VidasAlEmpezar - yo.vidas;
            var listo = await JugadorMapa.EntrarAsync(datos, puesto, CatalogoPersonajes.Buscar(yo.personaje), CatalogoArmas.Buscar(yo.arma),
                CatalogoCamuflajes.Buscar(yo.camuflaje), ColorRopa.Buscar(yo.color).Muestra, porEscuadras);
            // Mientras cargaba, la partida pudo terminar.
            if (this == null || rondaAbierta != ronda || sala.Yo == null)
            {
                listo.Salir();
                return;
            }

            jugador = listo;
            jugador.AlImpactar += rival =>
            {
                var cual = (rival.Id, jugador.EnSegunda);
                impactosPorEnviar[cual] = impactosPorEnviar.GetValueOrDefault(cual) + 1;
            };
            jugador.AlLanzar += Lanzar;
            sueltas = new GameObject("ArmasSueltas").AddComponent<ArmasSueltas>();
            var plano = hud.PonerPlano(jugador, ColorRopa.Buscar(yo.color).Muestra);
            NombresEscuadra nombres = null;
            if (porEscuadras)
            {
                jugador.DeEscuadra(Escuadra.Buscar(yo.equipo).Color);
                nombres = hud.PonerNombres(jugador);
            }
            foreach (var otro in sala.Sala.jugadores.Where(j => j.id != sala.YoId && j.Vivo))
            {
                var rival = rivales[otro.puesto] = Rival.Crear(otro.id, CatalogoPersonajes.Buscar(otro.personaje).Modelo, CatalogoArmas.Buscar(otro.arma),
                    CatalogoCamuflajes.Buscar(otro.camuflaje), ColorRopa.Buscar(otro.color).Muestra, jugador.Mapa.Inicio(otro.puesto, porEscuadras), VidasAlEmpezar - otro.vidas, jugador.Balas);
                if (porEscuadras)
                    rival.DeEscuadra(Escuadra.Buscar(otro.equipo).Color, otro.EsCompanero(yo));
                if (rival.Companero)
                    nombres.Anadir(rival, otro.gamertag, Escuadra.Buscar(otro.equipo).Color);
                if (plano != null)
                    plano.Anadir(rival);
            }
            canal = new CanalMovimiento(ServidorMovimiento.Direccion, sala.Sala.id, sala.YoId);
            ultimaConexion = Time.unscaledTime;
            if (!sala.Sala.ConEquipo)
                jugador.Hud.SinEquipo();
            Revisar();
        }

        void Revisar()
        {
            RevisarVidas();
            if (sala.Yo.Vivo && sala.Sala.ConEquipo)
                RevisarEquipo();
        }

        // Granadas, armas tomadas del piso y las que siguen tiradas: todo lo cuenta el servidor.
        void RevisarEquipo()
        {
            var yo = sala.Yo;
            jugador.PonerSegunda(Segunda(yo), CatalogoCamuflajes.Buscar(yo.camuflaje2));
            jugador.PonerGranadas(yo.granadas - granadasSinContar);
            foreach (var rival in rivales.Values)
            {
                if (sala.Sala.Buscar(rival.Id) is { } datos)
                    rival.PonerSegunda(Segunda(datos), CatalogoCamuflajes.Buscar(datos.camuflaje2));
            }
            var tiradas = sala.Sala.sueltas ?? Array.Empty<ArmaSuelta>();
            foreach (var una in tiradas)
                sueltas.Poner(una.id, CatalogoArmas.Buscar(una.arma), CatalogoCamuflajes.Buscar(una.camuflaje), new Vector3(una.x, una.y, una.z));
            sueltas.Dejar(id => Array.Exists(tiradas, una => una.id == id));
        }

        static DatosArma Segunda(JugadorSala jugador) => string.IsNullOrEmpty(jugador.arma2) ? null : CatalogoArmas.Buscar(jugador.arma2);

        void RevisarVidas()
        {
            foreach (var rival in rivales.Values)
            {
                // Quien abandona ya no está en la lista.
                var datos = sala.Sala.Buscar(rival.Id);
                rival.AnotarCaidas(datos == null ? VidasAlEmpezar : VidasAlEmpezar - datos.vidas, datos is { Vivo: true });
            }

            var yo = sala.Yo;
            if (!yo.Vivo)
            {
                jugador.Espectar();
                return;
            }
            if (VidasAlEmpezar - yo.vidas <= caidas)
                return;
            caidas = VidasAlEmpezar - yo.vidas;
            jugador.Reaparecer();
            hud.AvisarCaida($"Te eliminó {sala.Sala.QuienElimino(yo)}",
                yo.vidas == 1 ? "Es tu última vida" : $"Te quedan {yo.vidas} vidas");
        }

        void Cerrar()
        {
            if (rondaAbierta == 0)
                return;
            rondaAbierta = 0;
            Destroy(hud.gameObject);
            canal?.Dispose();
            canal = null;
            impactosPorEnviar.Clear();
            foreach (var rival in rivales.Values)
                Destroy(rival.gameObject);
            rivales.Clear();
            if (sueltas != null)
                Destroy(sueltas.gameObject);
            sueltas = null;
            (granadasSinContar, tomando) = (0, false);
            if (jugador != null)
                jugador.Salir();
            jugador = null;
        }

        void OnDestroy() => canal?.Dispose();

        void Update()
        {
            if (jugador == null)
                return;

            while (canal.Recibir(out var movimiento))
            {
                if (rivales.TryGetValue(movimiento.puesto, out var rival))
                    rival.Recibir(movimiento);
            }
            while (canal.RecibirGranada(out var granada))
            {
                if (!rivales.TryGetValue(granada.puesto, out var rival))
                    continue;
                rival.Lanzar();
                // A quién alcanza lo dice el teléfono de quien la lanzó.
                Granada.Lanzar(granada, null, peligrosa: !rival.Companero);
            }
            if (canal.Conectado)
                ultimaConexion = Time.unscaledTime;
            if (!sala.Yo.Vivo)
                return;

            if (Time.unscaledTime >= proximoMovimiento)
            {
                proximoMovimiento = Time.unscaledTime + SegundosEntreMovimientos;
                canal.Enviar(jugador.Estado(puesto, caidas));
            }

            var enMira = jugador.EnLaMira(out _, out _);
            var datos = enMira == null ? null : sala.Sala.Buscar(enMira.Id);
            jugador.Hud.MostrarRival(datos == null ? null : enMira.Protegido ? $"{datos.gamertag} · protegido" : $"{datos.gamertag} · {datos.vida} de vida" + (datos.blindaje > 0 ? $" + {datos.blindaje}" : ""));
            jugador.Hud.MostrarAyuda(Time.unscaledTime - ultimaConexion > PacienciaConLaRed ? "Conectando con los demás jugadores..." : "");
            jugador.Hud.Mostrar(jugador.Arma.Balas, jugador.Arma.Datos.Cargador, jugador.Arma.Recargando, $"Bajas: {sala.Yo.bajas}");

            if (!enviando && impactosPorEnviar.Count > 0 && Time.unscaledTime >= proximoImpacto)
                EnviarImpactos();
            if (sala.Sala.ConEquipo && !tomando && Time.unscaledTime >= proximaToma)
                sueltas.Ofrecer(jugador, Tomar);
        }

        // --- Granadas y armas del piso --------------------------------------------

        void Lanzar(Lanzamiento granada)
        {
            (granada.puesto, granada.numero) = ((byte)puesto, ++granadasLanzadas);
            granadasSinContar++;
            canal.Enviar(granada);
            Granada.Lanzar(granada, Estallar);
        }

        async void Estallar(Vector3 centro)
        {
            // La partida pudo terminar con la granada en el aire.
            if (jugador == null || !sala.Yo.Vivo)
            {
                granadasSinContar = Mathf.Max(0, granadasSinContar - 1);
                return;
            }
            var ronda = rondaAbierta;
            var heridos = rivales.Values.Where(r => r.Vivo && !r.Protegido && !r.Companero && Granada.Alcanza(centro, r.transform.position, Medidas.Alto(r.Postura))).ToArray();
            foreach (var rival in heridos)
                rival.Herir();
            if (heridos.Length > 0)
                jugador.Hud.MarcarImpacto();
            try
            {
                await sala.EstallarGranadaAsync(Array.ConvertAll(heridos, r => r.Id), heridos.SelectMany(r => Numeros(r.transform.position)).ToArray(),
                    heridos.Where(r => r.EnSegunda).Select(r => r.Id).ToArray());
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Granada no enviada: " + e.Message);
            }
            if (this == null || rondaAbierta != ronda)
                return;
            granadasSinContar = Mathf.Max(0, granadasSinContar - 1);
            if (jugador != null && sala.Yo is { Vivo: true })
                jugador.PonerGranadas(sala.Yo.granadas - granadasSinContar);
        }

        async void Tomar(ArmasSueltas.Suelta arma)
        {
            if (tomando)
                return;
            (tomando, proximaToma) = (true, Time.unscaledTime + SegundosEntreTomas);
            try
            {
                await sala.RecogerArmaAsync(arma.id);
                if (this != null && jugador != null && jugador.Segunda != null && jugador.Segunda.Datos == arma.arma)
                    hud.Avisar("Tomaste: " + arma.arma.Nombre);
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Arma no tomada: " + e.Message);
            }
            finally
            {
                tomando = false;
            }
        }

        static float[] Numeros(Vector3 lugar) => new[] { lugar.x, lugar.y, lugar.z };

        async void EnviarImpactos()
        {
            enviando = true;
            proximoImpacto = Time.unscaledTime + SegundosEntreImpactos;
            var (cual, impactos) = impactosPorEnviar.First();
            impactosPorEnviar.Remove(cual);
            var rival = rivales.Values.FirstOrDefault(r => r.Id == cual.rival);
            try
            {
                // Si cae, su arma queda en el piso donde estaba.
                if (sala.Sala.ConEquipo && rival != null)
                    await sala.ImpactarConAsync(cual.rival, impactos, cual.segunda, Numeros(rival.transform.position), rival.EnSegunda);
                else
                    await sala.ImpactarAsync(cual.rival, impactos);
            }
            catch (SupabaseError e)
            {
                // Esos impactos se pierden, como en cualquier juego con mala conexión.
                Debug.LogWarning("Impacto no enviado: " + e.Message);
            }
            finally
            {
                enviando = false;
            }
        }
    }

    /// <summary>Dónde está el repetidor de movimiento (carpeta servidor/movimiento).</summary>
    public static class ServidorMovimiento
    {
        /// <summary>Se puede cambiar para probar en el PC.</summary>
        public static string Direccion { get; set; } = "wss://juegoar-movimiento.lightwars-ar.workers.dev";
    }
}
