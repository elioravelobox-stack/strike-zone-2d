using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace LightWars.Backend
{
    [Serializable]
    public sealed class Jugador
    {
        public string id;
        public string gamertag;
    }

    /// <summary>Fila de la función mis_amigos(). Los nombres coinciden con las columnas del SQL.</summary>
    [Serializable]
    public sealed class Amistad
    {
        public string amistad_id;
        public string estado;
        public bool recibida;
        public string jugador_id;
        public string gamertag;
        public bool en_linea;

        public bool Aceptada => estado == "aceptado";
    }

    /// <summary>Búsqueda de jugadores, solicitudes, lista de amigos y presencia.</summary>
    public sealed class ServicioAmigos
    {
        const string DevolverFila = "return=representation";

        readonly SupabaseCliente cliente;

        public ServicioAmigos(SupabaseCliente cliente) => this.cliente = cliente;

        public async Task<Jugador[]> BuscarAsync(string texto)
        {
            texto = texto.Trim();
            if (texto.Length < 2)
                throw new SupabaseError(0, SupabaseError.DatoInvalido, "Escribe al menos 2 letras.");

            // En ILIKE el guion bajo es un comodín; se escapa para buscarlo tal cual.
            var patron = UnityWebRequest.EscapeURL("*" + texto.Replace("_", "\\_") + "*");
            var json = await cliente.EnviarConSesionAsync("GET",
                $"/rest/v1/perfiles?select=id,gamertag&gamertag=ilike.{patron}&id=neq.{cliente.UsuarioId}&order=gamertag&limit=20");
            return JsonLista.Leer<Jugador>(json);
        }

        public Task EnviarSolicitudAsync(string jugadorId) =>
            cliente.EnviarConSesionAsync("POST", "/rest/v1/amigos",
                JsonUtility.ToJson(new SolicitudJson { usuario_id = cliente.UsuarioId, amigo_id = jugadorId }),
                "return=minimal");

        /// <summary>Amigos aceptados y solicitudes pendientes, enviadas y recibidas.</summary>
        public async Task<Amistad[]> ListarAsync() =>
            JsonLista.Leer<Amistad>(await cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/mis_amigos", "{}"));

        public async Task AceptarAsync(string amistadId) =>
            ExigirUnaFila(await cliente.EnviarConSesionAsync("PATCH",
                $"/rest/v1/amigos?id=eq.{amistadId}&select=id", "{\"estado\":\"aceptado\"}", DevolverFila));

        /// <summary>Rechaza una solicitud, cancela una enviada o elimina a un amigo.</summary>
        public async Task EliminarAsync(string amistadId) =>
            ExigirUnaFila(await cliente.EnviarConSesionAsync("DELETE",
                $"/rest/v1/amigos?id=eq.{amistadId}&select=id", null, DevolverFila));

        public Task LatidoAsync(bool conectado) =>
            cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/latido",
                conectado ? "{\"conectado\":true}" : "{\"conectado\":false}");

        // RLS no da error cuando la fila no es tuya o ya no existe: responde con una lista vacía.
        static void ExigirUnaFila(string json)
        {
            if (JsonLista.Leer<Jugador>(json).Length == 0)
                throw new SupabaseError(0, SupabaseError.DatoInvalido, "Esa solicitud ya no existe.");
        }

        [Serializable]
        class SolicitudJson
        {
            public string usuario_id;
            public string amigo_id;
        }
    }
}
