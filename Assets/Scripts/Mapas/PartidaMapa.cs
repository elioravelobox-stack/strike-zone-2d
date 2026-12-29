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

        readonly Dictionary<string, int> impactosPorEnviar = new();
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
                RevisarVidas();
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
            jugador.AlImpactar += rival => impactosPorEnviar[rival.Id] = impactosPorEnviar.GetValueOrDefault(rival.Id) + 1;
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
            RevisarVidas();
        }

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
            jugador.Hud.MostrarRival(datos == null ? null : enMira.Protegido ? $"{datos.gamertag} · protegido" : $"{datos.gamertag} · {datos.vida} de vida");
            jugador.Hud.MostrarAyuda(Time.unscaledTime - ultimaConexion > PacienciaConLaRed ? "Conectando con los demás jugadores..." : "");
            jugador.Hud.Mostrar(jugador.Arma.Balas, jugador.Arma.Datos.Cargador, jugador.Arma.Recargando, $"Bajas: {sala.Yo.bajas}");

            if (!enviando && impactosPorEnviar.Count > 0 && Time.unscaledTime >= proximoImpacto)
                EnviarImpactos();
        }

        async void EnviarImpactos()
        {
            enviando = true;
            proximoImpacto = Time.unscaledTime + SegundosEntreImpactos;
            var (rivalId, impactos) = impactosPorEnviar.First();
            impactosPorEnviar.Remove(rivalId);
            try
            {
                await sala.ImpactarAsync(rivalId, impactos);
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
