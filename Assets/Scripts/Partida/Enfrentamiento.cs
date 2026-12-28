using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightWars.AR;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Vision;
using UnityEngine;

namespace LightWars.Partida
{
    /// <summary>
    /// Partida en marcha: abre la cámara, dispara al rival que está en la mira y envía los impactos.
    /// Las vidas y el final los decide el servidor.
    /// </summary>
    public sealed class Enfrentamiento : MonoBehaviour
    {
        const float SegundosEntreEnvios = 0.25f;

        readonly Dictionary<string, int> impactosPorEnviar = new();
        ControlSala sala;
        VistaAR vista;
        Func<IDetectorPersonas> crearDetector;
        Arma arma;
        HudCombate hudArma;
        HudPartida hud;
        BuscadorRival buscador;
        int rondaAbierta;
        float proximoEnvio;
        bool enviando;
        int impactosEnviados;
        int impactosAceptados;

        /// <param name="crearDetector">Permite cambiar el detector de personas en las pruebas.</param>
        public void Iniciar(ControlSala sala, VistaAR vista, Func<IDetectorPersonas> crearDetector)
        {
            this.sala = sala;
            this.vista = vista;
            this.crearDetector = crearDetector;
            sala.AlCambiar += Actualizar;
        }

        void Actualizar()
        {
            // En los mapas manda PartidaMapa.
            if (sala.Sala is not { Jugando: true, EnMapa: false } || sala.Yo == null)
            {
                Cerrar();
                return;
            }

            if (rondaAbierta != sala.Sala.ronda)
            {
                Cerrar();
                Abrir(sala.Sala.ronda);
            }

            hud.Mostrar(sala.Sala, sala.Yo, sala.SinConexion);
            if (!sala.Yo.Vivo)
                SoltarArma();
        }

        async void Abrir(int ronda)
        {
            rondaAbierta = ronda;
            hud = HudPartida.Crear(sala.SalirAsync);
            hud.MostrarProblema("Abriendo la cámara...");
            try
            {
                await PrepararAsync(ronda);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this == null || rondaAbierta != ronda)
                    return;
                SoltarArma();
                hud.MostrarProblema("No se pudo abrir la cámara.\nSal y vuelve a entrar.\n\n"
                    + $"{SystemInfo.deviceModel} · {Application.version}\n{e.Message}");
            }
        }

        async Task PrepararAsync(int ronda)
        {
            // Lo justo para que se vea el mensaje, por si el teléfono se para al abrir la cámara.
            await Awaitable.WaitForSecondsAsync(0.1f);
            if (this == null || rondaAbierta != ronda)
                return;

            var problema = vista == null
                ? "Falta usar el menú LightWars > Preparar escena."
                : await vista.AbrirPartidaAsync();
            // Mientras se pedía el permiso de cámara la partida pudo terminar.
            if (this == null || rondaAbierta != ronda)
            {
                if (this != null && rondaAbierta == 0 && vista != null)
                    vista.Cerrar();
                return;
            }
            if (problema == null && sala.Yo is not { Vivo: true })
                return;
            hud.MostrarProblema(problema ?? "");
            if (problema != null)
                return;

            var camara = vista.CamaraPartida;
            arma = Arma.Crear(camara.transform, CatalogoArmas.Buscar(sala.Yo.arma), CatalogoCamuflajes.Buscar(sala.Yo.camuflaje),
                CatalogoPersonajes.Buscar(sala.Yo.personaje), ColorRopa.Buscar(sala.Yo.color).Muestra);
            hudArma = new GameObject("HudCombate").AddComponent<HudCombate>();
            hudArma.MostrarArma(arma.Datos.Nombre);
            hudArma.AlRecargar = arma.Recargar;
            hudArma.PonerBrillo(camara.NivelDeBrillo, camara.SubirBrillo);
            buscador = gameObject.AddComponent<BuscadorRival>();
            buscador.Iniciar(crearDetector(), camara.FotografiarCentro, camara.MedirMovimiento, () => sala.Sala, sala.YoId);
        }

        void SoltarArma()
        {
            impactosPorEnviar.Clear();
            if (arma != null)
                Destroy(arma.gameObject);
            if (hudArma != null)
                Destroy(hudArma.gameObject);
            if (buscador != null)
                Destroy(buscador);
            arma = null;
            hudArma = null;
            buscador = null;
        }

        void Cerrar()
        {
            if (rondaAbierta == 0)
                return;
            rondaAbierta = 0;
            SoltarArma();
            Destroy(hud.gameObject);
            if (vista != null)
                vista.Cerrar();
        }

        void Update()
        {
            if (buscador == null)
                return;

            var rivalId = buscador.RivalId;
            if (!hudArma.Disparando)
                buscador.SoltarGatillo();
            if (hudArma.Disparando && arma.IntentarDisparar())
            {
                buscador.AnotarDisparo();
                if (rivalId != null)
                {
                    impactosPorEnviar[rivalId] = impactosPorEnviar.GetValueOrDefault(rivalId) + 1;
                    hudArma.MarcarImpacto();
                }
            }

            // Con la vida al lado, el jugador ve que sus disparos cuentan.
            var rival = rivalId == null ? null : sala.Sala.Buscar(rivalId);
            hudArma.MostrarRival(rival == null ? null : $"{rival.gamertag} · {rival.vida} de vida");
            var aviso = vista.CamaraPartida.Aviso;
            hudArma.MostrarAyuda(aviso == "" && buscador.PareceEliminado
                ? "Parece eliminado. Si sigue vivo, insiste." : aviso);
            hudArma.MostrarDiagnostico($"Detector {buscador.Milisegundos} ms x{buscador.Ampliacion:0.#} · "
                + $"Impactos {impactosAceptados}/{impactosEnviados} · {vista.CamaraPartida.Descripcion}");
            hudArma.Mostrar(arma.Balas, arma.Datos.Cargador, arma.Recargando, $"Bajas: {sala.Yo.bajas}");

            if (!enviando && impactosPorEnviar.Count > 0 && Time.unscaledTime >= proximoEnvio)
                Enviar();
        }

        async void Enviar()
        {
            enviando = true;
            proximoEnvio = Time.unscaledTime + SegundosEntreEnvios;
            var (rivalId, impactos) = impactosPorEnviar.First();
            impactosPorEnviar.Remove(rivalId);
            impactosEnviados += impactos;
            try
            {
                await sala.ImpactarAsync(rivalId, impactos);
                impactosAceptados += impactos;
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
}
