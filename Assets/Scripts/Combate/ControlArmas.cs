using System;
using System.Threading.Tasks;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Armas ganadas y equipada del jugador que inició sesión. Los logros los lleva el servidor;
    /// aquí se envían los drones derribados y se avisa cuando se gana un arma nueva.
    /// </summary>
    public sealed class ControlArmas : MonoBehaviour
    {
        const float SegundosEntreEnvios = 3f;

        BackendJuego backend;
        ProgresoArmas progreso;
        int dronesPorEnviar;
        float proximoEnvio;
        bool enviando;

        /// <summary>Vacío si todavía no se ejecutó 03_armas_y_logros.sql.</summary>
        public LogroArma[] Logros => progreso?.armas ?? Array.Empty<LogroArma>();
        public DatosArma Equipada => CatalogoArmas.Buscar(progreso?.arma);

        public event Action AlCambiar;
        public event Action<DatosArma> AlGanar;

        public void Iniciar(BackendJuego backend) => this.backend = backend;

        public async Task CargarAsync()
        {
            try
            {
                Aplicar(await backend.Armas.ProgresoAsync());
            }
            catch (SupabaseError e) when (e.Codigo == SupabaseError.FuncionInexistente)
            {
                // Sin 03_armas_y_logros.sql se juega con el rifle.
            }
        }

        public async Task EquiparAsync(string clave) => Aplicar(await backend.Armas.EquiparAsync(clave));

        public void SumarDron() => dronesPorEnviar++;

        /// <summary>Al cerrar sesión, para no mostrar las armas de otra cuenta.</summary>
        public void Olvidar()
        {
            progreso = null;
            dronesPorEnviar = 0;
        }

        /// <summary>Actualiza sin interrumpir al jugador, por ejemplo al acabar una partida.</summary>
        public async void CargarEnSegundoPlano()
        {
            try
            {
                await CargarAsync();
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Armas: " + e.Message);
            }
        }

        void Update()
        {
            if (dronesPorEnviar > 0 && !enviando && Time.unscaledTime >= proximoEnvio)
                EnviarDrones();
        }

        async void EnviarDrones()
        {
            enviando = true;
            proximoEnvio = Time.unscaledTime + SegundosEntreEnvios;
            var cantidad = dronesPorEnviar;
            try
            {
                var nuevo = await backend.Armas.SumarDronesAsync(cantidad);
                dronesPorEnviar = Mathf.Max(dronesPorEnviar - cantidad, 0);
                Aplicar(nuevo);
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Drones no enviados: " + e.Message);
                // Sin conexión se reintenta; sin 03_armas_y_logros.sql no serviría de nada.
                if (e.Codigo == SupabaseError.FuncionInexistente)
                    dronesPorEnviar = 0;
            }
            finally
            {
                enviando = false;
            }
        }

        void Aplicar(ProgresoArmas nuevo)
        {
            // La respuesta pudo llegar después de cerrar sesión.
            if (this == null || !backend.HaySesion)
                return;

            var anteriores = Logros;
            progreso = nuevo;
            AlCambiar?.Invoke();
            foreach (var arma in nuevo.armas)
            {
                if (arma.ganada && Array.Exists(anteriores, a => a.clave == arma.clave && !a.ganada))
                    AlGanar?.Invoke(CatalogoArmas.Buscar(arma.clave));
            }
        }
    }
}
