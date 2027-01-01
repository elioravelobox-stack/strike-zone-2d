using System;
using System.Threading.Tasks;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Partida
{
    /// <summary>
    /// Mantiene al día el estado de la sala preguntando al servidor varias veces por segundo
    /// durante la partida, y avisa a las pantallas solo cuando algo cambia.
    /// </summary>
    public sealed class ControlSala : MonoBehaviour
    {
        const float SegundosJugando = 0.6f;
        const float SegundosEsperando = 1.5f;
        const float SegundosTrasError = 2f;
        const int AvisosDeSalida = 5;

        BackendJuego backend;
        int pedido;
        int aplicado;
        string huella = "";
        float proximaConsulta;
        bool consultando;
        bool revisadaAlEntrar;
        bool insistirEnSalir;

        /// <summary>Null cuando el jugador no está en ninguna sala.</summary>
        public EstadoSala Sala { get; private set; }
        public bool SinConexion { get; private set; }
        public string YoId => backend.UsuarioId;
        public JugadorSala Yo => Sala?.Buscar(YoId);

        public event Action AlCambiar;

        /// <summary>Termina cuando el servidor sabe que el jugador salió, o cuando se deja de intentar.</summary>
        public Task AvisoDeSalida { get; private set; } = Task.CompletedTask;

        public void Iniciar(BackendJuego backend) => this.backend = backend;

        public Task CrearAsync(string color) => EntrarAsync(() => backend.Salas.CrearAsync(color));
        public Task UnirseAsync(string salaId, string color) => EntrarAsync(() => backend.Salas.UnirseAsync(salaId, color));

        public Task CrearEnMapaAsync(string mapa, bool porEscuadras) => EntrarAsync(() => backend.Salas.CrearEnMapaAsync(mapa, porEscuadras));
        public Task UnirseEnMapaAsync(string salaId) => EntrarAsync(() => backend.Salas.UnirseEnMapaAsync(salaId));

        async Task EntrarAsync(Func<Task<EstadoSala>> peticion)
        {
            // Un aviso de salida que llegara tarde lo sacaría de la sala nueva.
            insistirEnSalir = false;
            await AvisoDeSalida;
            await AplicarAsync(peticion);
        }

        /// <summary>Colores que ya eligieron en la sala de un amigo. Null si ya no se puede entrar.</summary>
        public async Task<string[]> ColoresOcupadosAsync(string salaId)
        {
            var salas = await backend.Salas.DeAmigosAsync();
            var buscada = Array.Find(salas, s => s.sala_id == salaId);
            return buscada == null ? null : buscada.colores ?? Array.Empty<string>();
        }

        public Task ElegirMapaAsync(string mapa) => AplicarAsync(() => backend.Salas.ElegirMapaAsync(mapa));
        public Task ElegirModoAsync(bool porEscuadras) => AplicarAsync(() => backend.Salas.ElegirModoAsync(porEscuadras));
        public Task CambiarEscuadraAsync() => AplicarAsync(backend.Salas.CambiarEscuadraAsync);
        public Task EmpezarAsync() => AplicarAsync(backend.Salas.EmpezarAsync);
        public Task RegistrarRopaAsync(string jugadorId, string ropa) =>
            AplicarAsync(() => backend.Salas.RegistrarRopaAsync(jugadorId, ropa));
        public Task RevanchaAsync() => AplicarAsync(backend.Salas.RevanchaAsync);
        public Task ImpactarAsync(string victimaId, int impactos) =>
            AplicarAsync(() => backend.Salas.ImpactarAsync(victimaId, impactos));
        public Task ImpactarConAsync(string victimaId, int impactos, bool segunda, float[] lugar, bool suSegunda) =>
            AplicarAsync(() => backend.Salas.ImpactarConAsync(victimaId, impactos, segunda, lugar, suSegunda));
        public Task EstallarGranadaAsync(string[] victimas, float[] lugares, string[] conSegunda) =>
            AplicarAsync(() => backend.Salas.EstallarGranadaAsync(victimas, lugares, conSegunda));
        public Task RecogerArmaAsync(long suelta) => AplicarAsync(() => backend.Salas.RecogerArmaAsync(suelta));

        /// <summary>Sale en el acto, con o sin conexión: al servidor se le avisa por detrás.</summary>
        public Task SalirAsync()
        {
            // Lo que ya estuviera pedido habla de la sala que se deja.
            aplicado = ++pedido;
            AvisoDeSalida = AvisarSalidaAsync();
            Cambiar(null);
            return Task.CompletedTask;
        }

        async Task AvisarSalidaAsync()
        {
            insistirEnSalir = true;
            for (var i = 0; i < AvisosDeSalida && insistirEnSalir && backend.HaySesion; i++)
            {
                try
                {
                    await backend.Salas.SalirAsync();
                    return;
                }
                catch (SupabaseError e)
                {
                    // Si no se entera, el servidor lo saca solo cuando deje de dar señales.
                    Debug.LogWarning("Aviso de salida: " + e.Message);
                    await Task.Delay(TimeSpan.FromSeconds(SegundosTrasError));
                }
            }
        }

        void Update()
        {
            if (backend == null || consultando || Time.unscaledTime < proximaConsulta)
                return;

            if (!backend.HaySesion)
            {
                revisadaAlEntrar = false;
                Cambiar(null);
                return;
            }

            // Sin sala solo se pregunta una vez al entrar, por si la app se cerró en plena partida.
            if (Sala != null || !revisadaAlEntrar)
                Consultar();
        }

        async void Consultar()
        {
            consultando = true;
            var espera = SegundosTrasError;
            try
            {
                await AplicarAsync(backend.Salas.LatidoAsync);
                revisadaAlEntrar = true;
                MarcarConexion(sinConexion: false);
                espera = Sala is { Jugando: true } ? SegundosJugando : SegundosEsperando;
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Sala: " + e.Message);
                MarcarConexion(sinConexion: true);
                // Si falta 02_salas.sql, el resto de la app debe seguir funcionando.
                revisadaAlEntrar = revisadaAlEntrar || e.Codigo == SupabaseError.FuncionInexistente;
            }
            finally
            {
                consultando = false;
                proximaConsulta = Time.unscaledTime + espera;
            }
        }

        void MarcarConexion(bool sinConexion)
        {
            if (SinConexion == sinConexion)
                return;
            SinConexion = sinConexion;
            Avisar();
        }

        // Si una pantalla falla, las demás deben enterarse igual: si no, el jugador se queda encerrado en la partida.
        void Avisar()
        {
            if (AlCambiar == null)
                return;
            foreach (var pantalla in AlCambiar.GetInvocationList())
            {
                try
                {
                    ((Action)pantalla)();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        // Las respuestas pueden llegar desordenadas: una vieja no debe pisar a una más nueva.
        async Task AplicarAsync(Func<Task<EstadoSala>> peticion)
        {
            var numero = ++pedido;
            var estado = await peticion();
            if (this == null || numero < aplicado)
                return;
            aplicado = numero;
            Cambiar(estado);
        }

        void Cambiar(EstadoSala estado)
        {
            var nueva = estado == null ? "" : JsonUtility.ToJson(estado);
            if (nueva == huella)
                return;
            huella = nueva;
            Sala = estado;
            Avisar();
        }
    }
}
