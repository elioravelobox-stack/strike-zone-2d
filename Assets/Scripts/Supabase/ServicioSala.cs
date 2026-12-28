using System;
using System.Threading.Tasks;
using UnityEngine;

namespace LightWars.Backend
{
    /// <summary>Estado completo de una sala. Los nombres coinciden con el JSON de 06_camuflajes.sql.</summary>
    [Serializable]
    public sealed class EstadoSala
    {
        public string id;
        public string estado;
        public int ronda;
        /// <summary>Clave del mapa, o vacío si se juega con la cámara.</summary>
        public string mapa;
        public string anfitrion_id;
        public string ganador_id;
        public JugadorSala[] jugadores;
        public BajaSala[] bajas;

        public bool EnMapa => !string.IsNullOrEmpty(mapa);
        public bool Jugando => estado == "jugando";
        public bool Terminada => estado == "terminada";
        public int Vivos => Array.FindAll(jugadores, j => j.Vivo).Length;

        public JugadorSala Buscar(string jugadorId) => Array.Find(jugadores, j => j.id == jugadorId);

        /// <summary>Gamertag de quien eliminó por última vez a ese jugador en esta ronda. Null o "" si nadie.</summary>
        public string QuienElimino(JugadorSala jugador) =>
            Array.FindLast(bajas, b => b.victima == jugador.gamertag)?.asesino;
    }

    [Serializable]
    public sealed class JugadorSala
    {
        public string id;
        public string gamertag;
        public string color;
        public string arma;
        /// <summary>El de esa arma, o vacío si va con su aspecto original.</summary>
        public string camuflaje;
        public string personaje;
        public int vida;
        /// <summary>En los mapas empieza con 3; con cámara, con 1.</summary>
        public int vidas;
        /// <summary>Sitio de inicio en el mapa, de 0 a 5.</summary>
        public int puesto;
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
        public string mapa;
        public bool invitado;

        public bool EnMapa => !string.IsNullOrEmpty(mapa);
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

        public Task<EstadoSala> CrearEnMapaAsync(string mapa) =>
            PedirAsync("crear_sala_mapa", JsonUtility.ToJson(new MapaJson { mapa_elegido = mapa }));

        /// <summary>En los mapas el color lo reparte el servidor.</summary>
        public Task<EstadoSala> UnirseEnMapaAsync(string salaId) =>
            PedirAsync("unirse_sala_mapa", JsonUtility.ToJson(new SalaJson { sala = salaId }));

        public Task InvitarAsync(string amigoId) =>
            cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/invitar_a_sala", JsonUtility.ToJson(new AmigoJson { amigo = amigoId }));

        /// <summary>Solo puede quien creó la sala, y mientras no se esté jugando.</summary>
        public Task<EstadoSala> ElegirMapaAsync(string mapa) =>
            PedirAsync("elegir_mapa", JsonUtility.ToJson(new MapaJson { mapa_elegido = mapa }));

        public Task<EstadoSala> EmpezarAsync() => PedirAsync("empezar_partida");

        public Task<EstadoSala> ImpactarAsync(string victimaId, int impactos) =>
            PedirAsync("impactar", JsonUtility.ToJson(new ImpactoJson { victima = victimaId, impactos = impactos }));

        public Task<EstadoSala> RevanchaAsync() => PedirAsync("pedir_revancha");

        /// <summary>Avisa que el jugador sigue ahí y trae el estado al día. Null si no está en una sala.</summary>
        public Task<EstadoSala> LatidoAsync() => PedirAsync("latido_sala");

        public Task SalirAsync() => cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/salir_sala", "{}");

        public async Task<SalaAmigo[]> DeAmigosAsync() =>
            JsonLista.Leer<SalaAmigo>(await cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/salas_abiertas", "{}"));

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
        class MapaJson
        {
            public string mapa_elegido;
        }

        [Serializable]
        class SalaJson
        {
            public string sala;
        }

        [Serializable]
        class AmigoJson
        {
            public string amigo;
        }

        [Serializable]
        class ImpactoJson
        {
            public string victima;
            public int impactos;
        }
    }
}
