using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Mapas;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Tarjeta que baja cuando alguien te invita a su sala, con los botones para entrar o dejarlo pasar.</summary>
    public sealed class AvisoInvitacion : MonoBehaviour
    {
        // Las que ya se contestaron no vuelven a salir.
        readonly HashSet<string> contestadas = new();
        ConstructorUI ui;
        Transform marco;
        Func<string, SalaAmigo, Task> entrar;
        string vista;

        /// <param name="entrar">Recibe el nombre de quien invita y su sala.</param>
        public void Construir(Transform padre, ConstructorUI ui, Func<string, SalaAmigo, Task> entrar)
        {
            (this.ui, this.entrar) = (ui, entrar);
            var objeto = Contenedor(padre, "Invitacion", vertical: true);
            var rect = (RectTransform)objeto.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -150f);
            rect.sizeDelta = new Vector2(1320f, 130f);
            marco = objeto.transform;
            objeto.SetActive(false);
        }

        /// <summary>Enseña la primera invitación sin contestar, o quita el aviso si ya no hay ninguna.</summary>
        public void Revisar(SalaAmigo[] salas, Amistad[] amistades)
        {
            var invitacion = Array.Find(salas, s => s.invitado && !contestadas.Contains(s.sala_id));
            if (invitacion?.sala_id == vista)
                return;
            vista = invitacion?.sala_id;
            foreach (Transform hijo in marco)
                Destroy(hijo.gameObject);
            marco.gameObject.SetActive(invitacion != null);
            if (invitacion == null)
                return;

            var quien = invitacion.gamertag;
            var esAmigo = Array.Exists(amistades, a => a.Aceptada && a.jugador_id == invitacion.amigo_id);
            var fondo = ui.Fila(marco, $"{quien} te invita a jugar",
                CatalogoMapas.NombreDeSala(invitacion.mapa, invitacion.modo) + (esAmigo ? "" : "  ·  No está en tus amigos"), Conectado,
                ("Entrar", Acento, () =>
                {
                    Contestar(invitacion);
                    return entrar(quien, invitacion);
                }),
                ("Ahora no", Secundario, () =>
                {
                    Contestar(invitacion);
                    return Task.CompletedTask;
                }));
            fondo.color = new Color(0.05f, 0.09f, 0.07f, 0.97f);
        }

        void Contestar(SalaAmigo invitacion)
        {
            contestadas.Add(invitacion.sala_id);
            vista = null;
            marco.gameObject.SetActive(false);
        }
    }
}
