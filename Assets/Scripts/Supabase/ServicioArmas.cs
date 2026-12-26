using System;
using System.Threading.Tasks;
using UnityEngine;

namespace LightWars.Backend
{
    /// <summary>Arma equipada y logros. Los nombres coinciden con el JSON de 03_armas_y_logros.sql.</summary>
    [Serializable]
    public sealed class ProgresoArmas
    {
        public string arma;
        public LogroArma[] armas;
    }

    [Serializable]
    public sealed class LogroArma
    {
        public string clave;
        public string logro;
        public int meta;
        public int llevas;
        public bool ganada;

        /// <summary>Qué hay que hacer para ganarla, en palabras del jugador.</summary>
        public string Descripcion => logro switch
        {
            "drones" => $"Derriba {meta} drones",
            "partidas" => $"Juega {meta} partidas",
            "bajas" => $"Elimina a {meta} rivales",
            "victorias" => $"Gana {meta} partidas",
            _ => ""
        };
    }

    /// <summary>Armas que se ganan con logros. El servidor cuenta las partidas y decide cuáles están ganadas.</summary>
    public sealed class ServicioArmas
    {
        readonly SupabaseCliente cliente;

        public ServicioArmas(SupabaseCliente cliente) => this.cliente = cliente;

        public Task<ProgresoArmas> ProgresoAsync() => PedirAsync("mi_progreso", "{}");

        public Task<ProgresoArmas> EquiparAsync(string clave) =>
            PedirAsync("equipar_arma", JsonUtility.ToJson(new EquiparJson { clave_arma = clave }));

        public Task<ProgresoArmas> SumarDronesAsync(int cantidad) =>
            PedirAsync("sumar_drones", JsonUtility.ToJson(new DronesJson { cantidad = cantidad }));

        async Task<ProgresoArmas> PedirAsync(string funcion, string json) =>
            JsonUtility.FromJson<ProgresoArmas>(await cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/" + funcion, json));

        [Serializable]
        class EquiparJson
        {
            public string clave_arma;
        }

        [Serializable]
        class DronesJson
        {
            public int cantidad;
        }
    }
}
