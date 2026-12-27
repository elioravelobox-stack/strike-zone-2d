using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Lista de amigos para llamarlos a la sala. A cada invitado le sale un aviso en su pantalla.</summary>
    public sealed class PantallaInvitar : MonoBehaviour
    {
        readonly HashSet<string> invitados = new();
        BackendJuego backend;
        ControlSala sala;
        ConstructorUI ui;
        GameObject panel;
        Transform lista;
        Text aviso;
        Amistad[] amigos = Array.Empty<Amistad>();
        string salaVista;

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
            ui.Texto(raiz.transform, "Invitar amigos", 60, Color.white, 80, FontStyle.Bold);
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 44);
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
            amigos = Array.FindAll(await backend.Amigos.ListarAsync(), a => a.Aceptada);
            // Los conectados, primero.
            Array.Sort(amigos, (a, b) => a.en_linea != b.en_linea ? b.en_linea.CompareTo(a.en_linea) : string.CompareOrdinal(a.gamertag, b.gamertag));
            aviso.text = "";
            Pintar();
            panel.SetActive(true);
        }

        void Pintar()
        {
            foreach (Transform hijo in lista)
                Destroy(hijo.gameObject);
            if (amigos.Length == 0)
                ui.Texto(lista, "Todavía no tienes amigos. Búscalos por su gamertag en la pantalla principal.", 34, Color.white, 60);
            foreach (var amigo in amigos)
            {
                if (sala.Sala.Buscar(amigo.jugador_id) != null)
                    ui.Fila(lista, amigo.gamertag, "Ya está en la sala", Conectado);
                else if (invitados.Contains(amigo.jugador_id))
                    ui.Fila(lista, amigo.gamertag, "Invitado", new Color(1f, 0.8f, 0.4f));
                else
                    ui.Fila(lista, amigo.gamertag, amigo.en_linea ? "En línea" : "Desconectado", amigo.en_linea ? Conectado : Apagado,
                        ("Invitar", Acento, () => InvitarAsync(amigo)));
            }
        }

        async Task InvitarAsync(Amistad amigo)
        {
            await backend.Salas.InvitarAsync(amigo.jugador_id);
            invitados.Add(amigo.jugador_id);
            if (sala.Sala != null)
                Pintar();
        }
    }
}
