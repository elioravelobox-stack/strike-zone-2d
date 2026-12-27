using System;
using System.Threading.Tasks;
using UnityEngine;

namespace LightWars.Backend
{
    /// <summary>Estado completo de una sala. Los nombres coinciden con el JSON de 04_personajes.sql.</summary>
    [Serializable]
    public sealed class EstadoSala
    {
        public string id;
        public string estado;
        public int ronda;
        public string anfitrion_id;
        public string ganador_id;
        public JugadorSala[] jugadores;
        public BajaSala[] bajas;

        public bool Jugando => estado == "jugando";
        public bool Terminada => estado == "terminada";
        public int Vivos => Array.FindAll(jugadores, j => j.Vivo).Length;

        public JugadorSala Buscar(string jugadorId) => Array.Find(jugadores, j => j.id == jugadorId);

        /// <summary>Gamertag de quien eliminó a ese jugador en esta ronda. Null o "" si nadie.</summary>
        public string QuienElimino(JugadorSala jugador) =>
            Array.Find(bajas, b => b.victima == jugador.gamertag)?.asesino;
    }

    [Serializable]
    public sealed class JugadorSala
    {
        public string id;
        public string gamertag;
        public string color;
        public string arma;
        public string personaje;
        public int vida;
        public int bajas;
        public bool revancha;

        public bool Vivo => vida > 0;
    }

    /// <summary>Aviso de eliminación. Sin asesino significa que el jugador abandonó.</summary>
    [Serializable]
    public sealed class BajaSala
    {
        public long id;
        public string asesino;
        public string victima;
    }

    [Serializable]
    public sealed class SalaAmigo
    {
        public string amigo_id;
        public string sala_id;
        public string[] colores;
    }

    /// <summary>Salas "último en pie". El servidor lleva las vidas y decide quién gana.</summary>
    public sealed class ServicioSala
    {
        readonly SupabaseCliente cliente;

        public ServicioSala(SupabaseCliente cliente) => this.cliente = cliente;

        public Task<EstadoSala> CrearAsync(string color) =>
            PedirAsync("crear_sala", JsonUtility.ToJson(new CrearJson { color_ropa = color }));

        public Task<EstadoSala> UnirseAsync(string salaId, string color) =>
            PedirAsync("unirse_sala", JsonUtility.ToJson(new UnirseJson { sala = salaId, color_ropa = color }));

        public Task<EstadoSala> EmpezarAsync() => PedirAsync("empezar_partida");

        public Task<EstadoSala> ImpactarAsync(string victimaId, int impactos) =>
            PedirAsync("impactar", JsonUtility.ToJson(new ImpactoJson { victima = victimaId, impactos = impactos }));

        public Task<EstadoSala> RevanchaAsync() => PedirAsync("pedir_revancha");

        /// <summary>Avisa que el jugador sigue ahí y trae el estado al día. Null si no está en una sala.</summary>
        public Task<EstadoSala> LatidoAsync() => PedirAsync("latido_sala");

        public Task SalirAsync() => cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/salir_sala", "{}");

        public async Task<SalaAmigo[]> DeAmigosAsync() =>
            JsonLista.Leer<SalaAmigo>(await cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/salas_de_amigos", "{}"));

        async Task<EstadoSala> PedirAsync(string funcion, string json = "{}")
        {
            var respuesta = await cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/" + funcion, json);
            return respuesta.Trim() == "null" ? null : JsonUtility.FromJson<EstadoSala>(respuesta);
        }

        [Serializable]
        class CrearJson
        {
            public string color_ropa;
        }

        [Serializable]
        class UnirseJson
        {
            public string sala;
            public string color_ropa;
        }

        [Serializable]
        class ImpactoJson
        {
            public string victima;
            public int impactos;
        }
    }
}
