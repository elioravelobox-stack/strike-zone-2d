using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.AR;
using LightWars.Backend;
using LightWars.UI;
using LightWars.Vision;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.Partida
{
    /// <summary>Elección de color, sala de espera y resultado con la opción de volver a jugar.</summary>
    public sealed class PantallaSala : MonoBehaviour
    {
        const float SegundosEntreConsultas = 1.5f;
        static readonly Color Alerta = new(1f, 0.4f, 0.35f);

        ControlSala sala;
        ConstructorUI ui;
        GameObject panel;
        Transform contenido;
        Transform accion;
        Text titulo;
        Text aviso;
        string tituloColor;
        Func<string, Task> alElegirColor;
        Func<Task> abrirArmas;
        string salaElegida;
        string[] coloresOcupados;
        float proximaConsulta;
        bool consultando;

        public void Construir(Transform lienzo, ControlSala sala, VistaAR vista, MusicaLobby musica, Func<Task> abrirArmas)
        {
            this.sala = sala;
            this.abrirArmas = abrirArmas;

            panel = new GameObject("Sala", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            raiz.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(50, 50, 60, 40);
            var barra = Contenedor(raiz.transform, "Barra", vertical: false, alto: 90);
            titulo = ui.Texto(barra.transform, "", 60, Color.white, 90, FontStyle.Bold);
            titulo.GetComponent<LayoutElement>().flexibleWidth = 1;
            // Los nombres largos se achican para caber junto al botón.
            titulo.resizeTextForBestFit = true;
            titulo.resizeTextMinSize = 34;
            titulo.resizeTextMaxSize = 60;
            musica.CrearBoton(ui, barra.transform);
            contenido = ListaDesplazable(raiz.transform);
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 60);
            // Fuera de la lista, para que se vea siempre sin tener que desplazarla.
            accion = Contenedor(raiz.transform, "Accion", vertical: false, alto: 110).transform;
            panel.SetActive(false);

            sala.AlCambiar += Pintar;
            gameObject.AddComponent<Enfrentamiento>().Iniciar(sala, vista, () => new DetectorPersonas());
        }

        /// <summary>Pregunta de qué color es la camiseta para una sala nueva, donde todos están libres.</summary>
        public void ElegirColorParaCrear()
        {
            salaElegida = null;
            coloresOcupados = Array.Empty<string>();
            ElegirColor("Crear una sala", sala.CrearAsync);
        }

        /// <summary>Pregunta el color para entrar en la sala de un amigo, sin mostrar los que ya tienen otros.</summary>
        public void ElegirColorParaUnirse(string amigo, SalaAmigo destino)
        {
            salaElegida = destino.sala_id;
            coloresOcupados = destino.colores ?? Array.Empty<string>();
            proximaConsulta = 0f;
            ElegirColor("Entrar en la sala de " + amigo, color => sala.UnirseAsync(destino.sala_id, color));
        }

        void ElegirColor(string titulo, Func<string, Task> alElegir)
        {
            tituloColor = titulo;
            alElegirColor = alElegir;
            Pintar();
        }

        // Otro amigo puede elegir un color mientras esta lista está abierta.
        void Update()
        {
            if (alElegirColor != null && salaElegida != null && !consultando && Time.unscaledTime >= proximaConsulta)
                ActualizarColores(salaElegida);
        }

        async void ActualizarColores(string salaId)
        {
            consultando = true;
            try
            {
                var ocupados = await sala.ColoresOcupadosAsync(salaId);
                if (this == null || alElegirColor == null || salaElegida != salaId)
                    return;
                if (ocupados == null)
                    aviso.text = "A esa sala ya no se puede entrar.";
                else if (!new HashSet<string>(ocupados).SetEquals(coloresOcupados))
                {
                    coloresOcupados = ocupados;
                    Pintar();
                }
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Colores: " + e.Message);
            }
            finally
            {
                consultando = false;
                proximaConsulta = Time.unscaledTime + SegundosEntreConsultas;
            }
        }

        void Pintar()
        {
            foreach (Transform hijo in contenido)
                Destroy(hijo.gameObject);
            foreach (Transform hijo in accion)
                Destroy(hijo.gameObject);
            aviso.text = "";

            var estado = sala.Sala;
            if (estado != null)
                alElegirColor = null;
            // Durante la partida manda HudPartida.
            panel.SetActive(estado == null ? alElegirColor != null : !estado.Jugando);
            if (!panel.activeSelf)
                return;

            if (estado == null)
                PintarColores();
            else if (estado.Terminada)
                PintarResultado(estado);
            else
                PintarEspera(estado);
        }

        void PintarColores()
        {
            titulo.text = tituloColor;
            ui.Texto(contenido, "¿De qué color es tu camiseta? Así te reconocerán.", 34, Apagado, 70);
            foreach (var color in ColorRopa.Todos)
            {
                if (Array.IndexOf(coloresOcupados, color.Clave) < 0)
                    BotonColor(color);
            }
            if (coloresOcupados.Length >= ColorRopa.Todos.Length)
                Nota("La sala está llena.");
            ui.Boton(accion, "Cancelar", Secundario, () =>
            {
                alElegirColor = null;
                Pintar();
                return Task.CompletedTask;
            });
        }

        void BotonColor(ColorRopa color)
        {
            var fila = ui.Fila(contenido, color.Nombre, "", Apagado,
                ("Elegir", Acento, () => alElegirColor(color.Clave)));
            Muestra(fila.transform, color);
        }

        void PintarEspera(EstadoSala estado)
        {
            var anfitrion = estado.Buscar(estado.anfitrion_id);
            titulo.text = "Sala de " + anfitrion?.gamertag;
            foreach (var jugador in estado.jugadores)
                Jugador(jugador, ColorRopa.Buscar(jugador.color).Nombre, Apagado);

            if (estado.jugadores.Length < 2)
                Nota("Tus amigos verán el botón «Unirse» junto a tu nombre en su lista.");
            else if (estado.anfitrion_id != sala.YoId)
                Nota($"Esperando a que {anfitrion?.gamertag} empiece...");
            else
                ui.Boton(accion, "Empezar partida", Acento, sala.EmpezarAsync);
            OtrosBotones();
        }

        void PintarResultado(EstadoSala estado)
        {
            var ganador = estado.Buscar(estado.ganador_id);
            titulo.text = ganador == null ? "Partida terminada" : ganador.id == sala.YoId ? "¡Ganaste!" : $"Ganó {ganador.gamertag}";
            // En un 1 contra 1 la partida acaba al morir: es aquí donde se ve quién fue.
            if (!sala.Yo.Vivo)
                ui.Texto(contenido, "Te eliminó " + estado.QuienElimino(sala.Yo), 46, Alerta, 70, FontStyle.Bold);
            foreach (var jugador in estado.jugadores)
                Jugador(jugador, $"Bajas: {jugador.bajas}" + (jugador.revancha ? "  ·  Listo" : ""),
                    jugador.revancha ? Conectado : Apagado);

            var listos = Array.FindAll(estado.jugadores, j => j.revancha).Length;
            if (sala.Yo.revancha)
                Nota($"Esperando a los demás ({listos} de {estado.jugadores.Length} listos)...");
            else
                ui.Boton(accion, "Volver a jugar", Acento, sala.RevanchaAsync);
            OtrosBotones();
        }

        void OtrosBotones()
        {
            var fila = Contenedor(contenido, "Otros", vertical: false, alto: 110).transform;
            ui.Boton(fila, "Cambiar de arma", Secundario, abrirArmas);
            ui.Boton(fila, "Salir de la sala", Secundario, sala.SalirAsync);
        }

        void Nota(string texto) => ui.Texto(contenido, texto, 34, Apagado, 110);

        void Jugador(JugadorSala jugador, string detalle, Color color)
        {
            var nombre = jugador.gamertag + (jugador.id == sala.YoId ? " (tú)" : "");
            Muestra(ui.Fila(contenido, nombre, detalle, color).transform, ColorRopa.Buscar(jugador.color));
        }

        static void Muestra(Transform fila, ColorRopa color)
        {
            var muestra = new GameObject("Color", typeof(Image), typeof(LayoutElement));
            muestra.transform.SetParent(fila, false);
            muestra.transform.SetAsFirstSibling();
            muestra.GetComponent<Image>().color = color.Muestra;
            var medidas = muestra.GetComponent<LayoutElement>();
            medidas.preferredWidth = medidas.minWidth = 70;
            medidas.preferredHeight = 70;
        }
    }
}
