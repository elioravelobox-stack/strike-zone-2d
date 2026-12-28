using System;
using System.Threading.Tasks;
using UnityEngine;

namespace LightWars.Backend
{
    /// <summary>Lo elegido y los logros. Los nombres coinciden con el JSON de 06_camuflajes.sql.</summary>
    [Serializable]
    public sealed class Progreso
    {
        public string arma;
        public Logro[] armas;
        public string personaje;
        public Logro[] personajes;
        public Logro[] camuflajes;
    }

    /// <summary>Un arma, un personaje o un camuflaje, y lo que falta para ganarlo.</summary>
    [Serializable]
    public sealed class Logro
    {
        public string clave;
        public string logro;
        public int meta;
        public int llevas;
        public bool ganada;
        /// <summary>Solo en las armas: el que lleva puesto, o vacío.</summary>
        public string camuflaje;

        /// <summary>Qué hay que hacer para ganarlo, en palabras del jugador.</summary>
        public string Descripcion => logro switch
        {
            "drones" => $"Derriba {meta} drones",
            "partidas" => $"Juega {meta} partidas",
            "bajas" => $"Elimina a {meta} rivales",
            "victorias" => $"Gana {meta} partidas",
            _ => ""
        };
    }

    /// <summary>
    /// Armas, personajes y camuflajes que se ganan con logros. El servidor cuenta las partidas y decide cuáles están ganados.
    /// </summary>
    public sealed class ServicioProgreso
    {
        readonly SupabaseCliente cliente;

        public ServicioProgreso(SupabaseCliente cliente) => this.cliente = cliente;

        public Task<Progreso> LeerAsync() => PedirAsync("mi_progreso", "{}");

        public Task<Progreso> EquiparArmaAsync(string clave) =>
            PedirAsync("equipar_arma", JsonUtility.ToJson(new ArmaJson { clave_arma = clave }));

        public Task<Progreso> ElegirPersonajeAsync(string clave) =>
            PedirAsync("elegir_personaje", JsonUtility.ToJson(new PersonajeJson { clave_personaje = clave }));

        /// <param name="camuflaje">Vacío para volver al aspecto original.</param>
        public Task<Progreso> ElegirCamuflajeAsync(string arma, string camuflaje) =>
            PedirAsync("elegir_camuflaje", JsonUtility.ToJson(new CamuflajeJson { clave_arma = arma, clave_camuflaje = camuflaje }));

        public Task<Progreso> SumarDronesAsync(int cantidad) =>
            PedirAsync("sumar_drones", JsonUtility.ToJson(new DronesJson { cantidad = cantidad }));

        async Task<Progreso> PedirAsync(string funcion, string json) =>
            JsonUtility.FromJson<Progreso>(await cliente.EnviarConSesionAsync("POST", "/rest/v1/rpc/" + funcion, json));

        [Serializable]
        class ArmaJson
        {
            public string clave_arma;
        }

        [Serializable]
        class PersonajeJson
        {
            public string clave_personaje;
        }

        [Serializable]
        class CamuflajeJson
        {
            public string clave_arma;
            public string clave_camuflaje;
        }

        [Serializable]
        class DronesJson
        {
            public int cantidad;
        }
    }
}
