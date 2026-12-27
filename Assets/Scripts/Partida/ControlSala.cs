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

        BackendJuego backend;
        int pedido;
        int aplicado;
        string huella = "";
        float proximaConsulta;
        bool consultando;
        bool revisadaAlEntrar;

        /// <summary>Null cuando el jugador no está en ninguna sala.</summary>
        public EstadoSala Sala { get; private set; }
        public bool SinConexion { get; private set; }
        public string YoId => backend.UsuarioId;
        public JugadorSala Yo => Sala?.Buscar(YoId);

        public event Action AlCambiar;

        public void Iniciar(BackendJuego backend) => this.backend = backend;

        public Task CrearAsync(string color) => AplicarAsync(() => backend.Salas.CrearAsync(color));
        public Task UnirseAsync(string salaId, string color) => AplicarAsync(() => backend.Salas.UnirseAsync(salaId, color));

        public Task CrearEnMapaAsync(string mapa) => AplicarAsync(() => backend.Salas.CrearEnMapaAsync(mapa));
        public Task UnirseEnMapaAsync(string salaId) => AplicarAsync(() => backend.Salas.UnirseEnMapaAsync(salaId));

        /// <summary>Colores que ya eligieron en la sala de un amigo. Null si ya no se puede entrar.</summary>
        public async Task<string[]> ColoresOcupadosAsync(string salaId)
        {
            var salas = await backend.Salas.DeAmigosAsync();
            var buscada = Array.Find(salas, s => s.sala_id == salaId);
            return buscada == null ? null : buscada.colores ?? Array.Empty<string>();
        }

        public Task EmpezarAsync() => AplicarAsync(backend.Salas.EmpezarAsync);
        public Task RevanchaAsync() => AplicarAsync(backend.Salas.RevanchaAsync);
        public Task ImpactarAsync(string victimaId, int impactos) =>
            AplicarAsync(() => backend.Salas.ImpactarAsync(victimaId, impactos));

        public Task SalirAsync() => AplicarAsync(async () =>
        {
            await backend.Salas.SalirAsync();
            return null;
        });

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
            AlCambiar?.Invoke();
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
            AlCambiar?.Invoke();
        }
    }
}
