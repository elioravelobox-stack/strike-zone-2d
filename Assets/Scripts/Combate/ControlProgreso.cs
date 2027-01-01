using System;
using System.Threading.Tasks;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Armas, personajes, camuflajes y chalecos del jugador que inició sesión: los ganados y los que lleva puestos. Los logros los lleva el
    /// servidor; aquí se envían los drones derribados y se avisa cuando se gana algo nuevo.
    /// </summary>
    public sealed class ControlProgreso : MonoBehaviour
    {
        const float SegundosEntreEnvios = 3f;

        BackendJuego backend;
        Progreso progreso;
        int dronesPorEnviar;
        float proximoEnvio;
        bool enviando;

        /// <summary>Vacío si todavía no se ejecutó 03_armas_y_logros.sql.</summary>
        public Logro[] Armas => progreso?.armas ?? Array.Empty<Logro>();
        /// <summary>Vacío si todavía no se ejecutó 04_personajes.sql.</summary>
        public Logro[] Personajes => progreso?.personajes ?? Array.Empty<Logro>();
        /// <summary>Vacío si todavía no se ejecutó 06_camuflajes.sql.</summary>
        public Logro[] Camuflajes => progreso?.camuflajes ?? Array.Empty<Logro>();
        /// <summary>Vacío si todavía no se ejecutó 10_chalecos_granadas_y_armas.sql.</summary>
        public Logro[] Chalecos => progreso?.chalecos ?? Array.Empty<Logro>();
        public DatosArma Arma => CatalogoArmas.Buscar(progreso?.arma);
        public DatosPersonaje Personaje => CatalogoPersonajes.Buscar(progreso?.personaje);
        public DatosChaleco Chaleco => CatalogoChalecos.Buscar(progreso?.chaleco);

        /// <summary>El del arma que lleva. Null si va con su aspecto original.</summary>
        public DatosCamuflaje Camuflaje => CamuflajeDe(Arma);

        public DatosCamuflaje CamuflajeDe(DatosArma arma) => CatalogoCamuflajes.Buscar(Array.Find(Armas, a => a.clave == arma.Clave)?.camuflaje);

        public event Action AlCambiar;
        public event Action<DatosArma> AlGanarArma;
        public event Action<DatosPersonaje> AlGanarPersonaje;
        public event Action<DatosCamuflaje> AlGanarCamuflaje;
        public event Action<DatosChaleco> AlGanarChaleco;

        public void Iniciar(BackendJuego backend) => this.backend = backend;

        public async Task CargarAsync()
        {
            try
            {
                Aplicar(await backend.Progreso.LeerAsync());
            }
            catch (SupabaseError e) when (e.Codigo == SupabaseError.FuncionInexistente)
            {
                // Sin 03_armas_y_logros.sql se juega con el rifle.
            }
        }

        public async Task EquiparArmaAsync(string clave) => Aplicar(await backend.Progreso.EquiparArmaAsync(clave));

        public async Task ElegirPersonajeAsync(string clave) => Aplicar(await backend.Progreso.ElegirPersonajeAsync(clave));

        public async Task EquiparChalecoAsync(string clave) => Aplicar(await backend.Progreso.EquiparChalecoAsync(clave));

        /// <param name="camuflaje">Vacío para volver al aspecto original.</param>
        public async Task ElegirCamuflajeAsync(string arma, string camuflaje) =>
            Aplicar(await backend.Progreso.ElegirCamuflajeAsync(arma, camuflaje));

        public void SumarDron() => dronesPorEnviar++;

        /// <summary>Al cerrar sesión, para no mostrar lo de otra cuenta.</summary>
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
                Debug.LogWarning("Progreso: " + e.Message);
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
                var nuevo = await backend.Progreso.SumarDronesAsync(cantidad);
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

        void Aplicar(Progreso nuevo)
        {
            // La respuesta pudo llegar después de cerrar sesión.
            if (this == null || !backend.HaySesion)
                return;

            var (armasAntes, personajesAntes, camuflajesAntes, chalecosAntes) = (Armas, Personajes, Camuflajes, Chalecos);
            progreso = nuevo;
            // El servidor puede tener ya cosas que llegarán en otra versión del juego.
            progreso.armas = Conocidos(progreso.armas, clave => CatalogoArmas.Buscar(clave).Clave == clave);
            progreso.personajes = Conocidos(progreso.personajes, clave => CatalogoPersonajes.Buscar(clave).Clave == clave);
            progreso.camuflajes = Conocidos(progreso.camuflajes, clave => CatalogoCamuflajes.Buscar(clave) != null);
            progreso.chalecos = Conocidos(progreso.chalecos, clave => CatalogoChalecos.Buscar(clave).Clave == clave);
            AlCambiar?.Invoke();
            foreach (var logro in RecienGanados(armasAntes, Armas))
                AlGanarArma?.Invoke(CatalogoArmas.Buscar(logro.clave));
            foreach (var logro in RecienGanados(personajesAntes, Personajes))
                AlGanarPersonaje?.Invoke(CatalogoPersonajes.Buscar(logro.clave));
            foreach (var logro in RecienGanados(camuflajesAntes, Camuflajes))
                AlGanarCamuflaje?.Invoke(CatalogoCamuflajes.Buscar(logro.clave));
            foreach (var logro in RecienGanados(chalecosAntes, Chalecos))
                AlGanarChaleco?.Invoke(CatalogoChalecos.Buscar(logro.clave));
        }

        static Logro[] Conocidos(Logro[] logros, Predicate<string> existe) =>
            logros == null ? null : Array.FindAll(logros, l => existe(l.clave));

        static Logro[] RecienGanados(Logro[] antes, Logro[] ahora) =>
            Array.FindAll(ahora, a => a.ganada && Array.Exists(antes, b => b.clave == a.clave && !b.ganada));
    }
}
