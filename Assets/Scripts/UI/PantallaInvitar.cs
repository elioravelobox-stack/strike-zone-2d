using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>
    /// A quién llamar a la sala: los amigos y, en los mapas, cualquiera que tenga el juego abierto. A cada invitado le sale un aviso
    /// en su pantalla. A quien no es amigo también se le puede mandar una solicitud de amistad.
    /// </summary>
    public sealed class PantallaInvitar : MonoBehaviour
    {
        const float SegundosEntreConsultas = 6f;
        static readonly Color Aviso = new(1f, 0.8f, 0.4f);

        readonly HashSet<string> invitados = new();
        BackendJuego backend;
        ControlSala sala;
        ConstructorUI ui;
        GameObject panel;
        Transform lista;
        Text aviso;
        Amistad[] amistades = Array.Empty<Amistad>();
        Jugador[] conectados = Array.Empty<Jugador>();
        string salaVista;
        float proximaConsulta;
        bool consultando;

        public void Construir(Transform lienzo, BackendJuego backend, ControlSala sala)
        {
            (this.backend, this.sala) = (backend, sala);
            panel = new GameObject("Invitar", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "sala");
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            var grupo = raiz.GetComponent<VerticalLayoutGroup>();
            (grupo.padding, grupo.spacing) = (new RectOffset(380, 380, 40, 40), 16);
            ui.Texto(raiz.transform, "Invitar jugadores", 60, Color.white, 80, FontStyle.Bold);
            aviso = ui.Texto(raiz.transform, "", 34, Aviso, 44);
            lista = ListaDesplazable(raiz.transform);
            ui.Boton(raiz.transform, "Listo", Acento, () =>
            {
                panel.SetActive(false);
                return Task.CompletedTask;
            });
            panel.SetActive(false);
            sala.AlCambiar += () =>
            {
                if (!panel.activeSelf)
                    return;
                if (sala.Sala is null or { Jugando: true })
                    panel.SetActive(false);
                else
                    Pintar();
            };
        }

        public async Task AbrirAsync()
        {
            if (salaVista != sala.Sala.id)
                invitados.Clear();
            salaVista = sala.Sala.id;
            await ConsultarAsync();
            aviso.text = "";
            Pintar();
            panel.SetActive(true);
        }

        async Task ConsultarAsync()
        {
            // Al modo real se juega con la cámara y todos en el mismo sitio: ahí solo entran amigos.
            var enMapa = sala.Sala is { EnMapa: true };
            var (suyos, otros) = (backend.Amigos.ListarAsync(), enMapa ? backend.Salas.ConectadosAsync() : Task.FromResult(Array.Empty<Jugador>()));
            await Task.WhenAll(suyos, otros);
            // Los conectados, primero.
            amistades = suyos.Result.OrderByDescending(a => a.en_linea).ThenBy(a => a.gamertag, StringComparer.OrdinalIgnoreCase).ToArray();
            conectados = otros.Result;
            proximaConsulta = Time.unscaledTime + SegundosEntreConsultas;
        }

        // Mientras la lista está abierta, entra y sale gente del juego.
        async void Update()
        {
            if (panel == null || !panel.activeSelf || consultando || Time.unscaledTime < proximaConsulta)
                return;
            consultando = true;
            try
            {
                var antes = Huella();
                await ConsultarAsync();
                if (this != null && panel.activeSelf && antes != Huella())
                    Pintar();
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Conectados: " + e.Message);
                proximaConsulta = Time.unscaledTime + SegundosEntreConsultas;
            }
            finally
            {
                consultando = false;
            }
        }

        string Huella() => string.Join(",", amistades.Select(a => a.jugador_id + a.estado + a.en_linea).Concat(conectados.Select(j => j.id)));

        void Pintar()
        {
            foreach (Transform hijo in lista)
                Destroy(hijo.gameObject);
            var amigos = Array.FindAll(amistades, a => a.Aceptada);
            Encabezado("Tus amigos");
            if (amigos.Length == 0)
                ui.Texto(lista, "Todavía no tienes amigos.", 34, Color.white, 60);
            foreach (var amigo in amigos)
                Fila(amigo.jugador_id, amigo.gamertag, amigo.en_linea ? "En línea" : "Desconectado", amigo.en_linea);

            if (!sala.Sala.EnMapa)
                return;
            Encabezado("Otros jugadores conectados");
            if (conectados.Length == 0)
                ui.Texto(lista, "Ahora mismo no hay nadie más conectado.", 34, Color.white, 60);
            foreach (var jugador in conectados)
            {
                if (Array.Exists(amistades, a => a.jugador_id == jugador.id))
                    Fila(jugador.id, jugador.gamertag, "En línea  ·  Solicitud de amistad pendiente", true);
                else
                    Fila(jugador.id, jugador.gamertag, "En línea", true, ("Hacer amigo", Secundario, () => HacerAmigoAsync(jugador)));
            }
        }

        void Encabezado(string texto) => ui.Texto(lista, texto, 40, Color.white, 80, FontStyle.Bold);

        void Fila(string id, string gamertag, string detalle, bool enLinea, params (string, Color, Func<Task>)[] otrosBotones)
        {
            if (sala.Sala.Buscar(id) != null)
                ui.Fila(lista, gamertag, "Ya está en la sala", Conectado, otrosBotones);
            else if (invitados.Contains(id))
                ui.Fila(lista, gamertag, "Invitado", Aviso, otrosBotones);
            else
                ui.Fila(lista, gamertag, detalle, enLinea ? Conectado : Apagado,
                    otrosBotones.Append(("Invitar", Acento, () => InvitarAsync(id))).ToArray());
        }

        async Task InvitarAsync(string id)
        {
            await backend.Salas.InvitarAsync(id);
            invitados.Add(id);
            if (sala.Sala != null)
                Pintar();
        }

        async Task HacerAmigoAsync(Jugador jugador)
        {
            await backend.Amigos.EnviarSolicitudAsync(jugador.id);
            aviso.text = $"Solicitud enviada a {jugador.gamertag}.";
            await ConsultarAsync();
            if (sala.Sala != null)
                Pintar();
        }
    }
}
