using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.AR;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Mapas;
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
        const float AnchoPuesto = 360f;
        static readonly Color Alerta = new(1f, 0.4f, 0.35f);
        static readonly Color Aviso = new(1f, 0.8f, 0.4f);
        static readonly Color Claro = new(0.86f, 0.87f, 0.84f);
        static readonly Color Destacada = new(0.42f, 0.31f, 0.06f, 0.88f);

        ControlSala sala;
        ConstructorUI ui;
        GameObject panel;
        Transform puestos;
        Transform pie;
        Text titulo;
        Text aviso;
        string tituloColor;
        Func<string, Task> alElegirColor;
        Func<Task> abrirPersonajes;
        Func<Task> abrirArmas;
        Func<Task> invitar;
        Func<Task> cambiarMapa;
        ControlProgreso progreso;
        string salaElegida;
        string[] coloresOcupados;
        float proximaConsulta;
        bool consultando;

        public void Construir(Transform lienzo, ControlSala sala, VistaAR vista, ControlProgreso progreso,
            Func<Task> abrirPersonajes, Func<Task> abrirArmas, Func<Task> invitar, Func<Task> cambiarMapa, Func<Task> abrirAjustes)
        {
            this.invitar = invitar;
            this.cambiarMapa = cambiarMapa;
            this.sala = sala;
            this.progreso = progreso;
            this.abrirPersonajes = abrirPersonajes;
            this.abrirArmas = abrirArmas;

            panel = new GameObject("Sala", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "sala");
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), Avisar));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            var margen = raiz.GetComponent<VerticalLayoutGroup>();
            margen.padding = new RectOffset(50, 50, 36, 36);
            margen.spacing = 14;

            var barra = Contenedor(raiz.transform, "Barra", vertical: false, alto: 90);
            titulo = ui.Texto(barra.transform, "", 60, Color.white, 90, FontStyle.Bold);
            titulo.GetComponent<LayoutElement>().flexibleWidth = 1;
            Encoger(titulo, 34);
            ui.Boton(barra.transform, "Ajustes", Secundario, abrirAjustes, ancho: 250, alto: 90);
            aviso = ui.Texto(raiz.transform, "", 38, Color.white, 50, FontStyle.Bold);

            var fila = Contenedor(raiz.transform, "Jugadores", vertical: false);
            fila.GetComponent<LayoutElement>().flexibleHeight = 1;
            var grupo = fila.GetComponent<HorizontalLayoutGroup>();
            grupo.spacing = 12;
            grupo.childForceExpandHeight = true;
            grupo.childAlignment = TextAnchor.MiddleCenter;
            puestos = fila.transform;
            pie = Contenedor(raiz.transform, "Pie", vertical: false, alto: 116).transform;
            panel.SetActive(false);

            sala.AlCambiar += Pintar;
            gameObject.AddComponent<Enfrentamiento>().Iniciar(sala, vista, () => new DetectorPersonas());
            gameObject.AddComponent<PartidaMapa>().Iniciar(sala);
        }

        void Avisar(string mensaje) => Decir(mensaje, Aviso);

        void Decir(string mensaje, Color color)
        {
            aviso.text = mensaje;
            aviso.color = color;
        }

        /// <summary>Pregunta de qué color es la camiseta para una sala nueva, donde todos están libres.</summary>
        public void ElegirColorParaCrear()
        {
            salaElegida = null;
            coloresOcupados = Array.Empty<string>();
            ElegirColor("Crear una sala", sala.CrearAsync);
        }

        /// <summary>Pregunta el color para entrar en la sala de un amigo, sin ofrecer los que ya tienen otros.</summary>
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
                    Avisar("A esa sala ya no se puede entrar.");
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
            foreach (Transform hijo in puestos)
                Destroy(hijo.gameObject);
            foreach (Transform hijo in pie)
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
            // Quien elige un color que no lleva puesto se confunde con el dueño de ese color, y los disparos le llegan al otro.
            Decir(coloresOcupados.Length >= ColorRopa.Todos.Length ? "La sala está llena."
                : coloresOcupados.Length > 0 ? "Elige el color que llevas puesto. Si está ocupado, cámbiate de camiseta o no podrán darte."
                : "Elige el color de la camiseta que llevas puesta: así te reconocen al apuntarte.", Color.white);
            foreach (var color in ColorRopa.Todos)
            {
                var placa = Puesto(false, out var figura);
                if (Array.IndexOf(coloresOcupados, color.Clave) >= 0)
                {
                    figura.HacerEstatua();
                    Rotulo(placa, color.Nombre, color, "Ocupado", Apagado);
                    continue;
                }
                figura.Vestir(progreso.Personaje, progreso.Arma, progreso.Camuflaje, color.Muestra);
                Rotulo(placa, color.Nombre, color, "", Apagado);
                ui.Boton(placa, "Elegir", Acento, () => alElegirColor(color.Clave), alto: 80);
            }
            ui.Boton(pie, "Cancelar", Secundario, () =>
            {
                alElegirColor = null;
                Pintar();
                return Task.CompletedTask;
            }, ancho: 420);
        }

        void PintarEspera(EstadoSala estado)
        {
            var anfitrion = estado.Buscar(estado.anfitrion_id);
            titulo.text = "Sala de " + anfitrion?.gamertag + "  ·  " + CatalogoMapas.NombreDeSala(estado.mapa);
            // Los sitios libres se ven como estatuas, que cobran vida cuando entra un amigo.
            var jugadores = new List<JugadorSala>(PrimeroYo(estado));
            while (jugadores.Count < ColorRopa.Todos.Length)
                jugadores.Add(null);
            foreach (var jugador in Centrar(jugadores))
            {
                if (jugador != null)
                    Jugador(jugador, Detalle(estado, jugador), Claro, false);
                else
                    SitioLibre();
            }

            OtrosBotones();
            if (estado.jugadores.Length < 2)
                ui.Boton(pie, "Invitar amigos", Acento, invitar, alto: 116);
            else if (estado.anfitrion_id != sala.YoId)
                Nota($"Esperando a que {anfitrion?.gamertag} empiece...");
            else
            {
                if (estado.jugadores.Length < ColorRopa.Todos.Length)
                    ui.Boton(pie, "Invitar", Secundario, invitar, ancho: 220, alto: 116);
                ui.Boton(pie, "Iniciar partida", Acento, sala.EmpezarAsync, alto: 116);
            }
        }

        // En los mapas el color de la ropa solo sirve para distinguirse, y no hay que llevarlo puesto.
        static string Detalle(EstadoSala estado, JugadorSala jugador)
        {
            var anfitrion = jugador.id == estado.anfitrion_id;
            if (estado.EnMapa)
                return anfitrion ? "Anfitrión" : "Listo";
            return ColorRopa.Buscar(jugador.color).Nombre + (anfitrion ? "  ·  Anfitrión" : "");
        }

        void PintarResultado(EstadoSala estado)
        {
            var ganador = estado.Buscar(estado.ganador_id);
            titulo.text = ganador == null ? "Partida terminada" : ganador.id == sala.YoId ? "¡Ganaste!" : $"Ganó {ganador.gamertag}";
            // En un 1 contra 1 la partida acaba al morir: es aquí donde se ve quién fue.
            if (!sala.Yo.Vivo)
                Decir("Te eliminó " + estado.QuienElimino(sala.Yo), Alerta);
            // El ganador, en el centro.
            var orden = new List<JugadorSala>(estado.jugadores);
            orden.Sort((a, b) => (b.id == estado.ganador_id).CompareTo(a.id == estado.ganador_id));
            foreach (var jugador in Centrar(orden))
                Jugador(jugador, $"Bajas: {jugador.bajas}" + (jugador.revancha ? "  ·  Listo" : ""),
                    jugador.revancha ? Conectado : Claro, jugador.revancha);

            OtrosBotones();
            var listos = Array.FindAll(estado.jugadores, j => j.revancha).Length;
            if (sala.Yo.revancha)
                Nota($"Esperando a los demás ({listos} de {estado.jugadores.Length} listos)...");
            else
                ui.Boton(pie, "Volver a jugar", Acento, sala.RevanchaAsync, alto: 116);
        }

        void OtrosBotones()
        {
            ui.Boton(pie, "Personajes", Secundario, abrirPersonajes, ancho: 270, alto: 116);
            ui.Boton(pie, "Armas", Secundario, abrirArmas, ancho: 200, alto: 116);
            if (sala.Sala.EnMapa && sala.Sala.anfitrion_id == sala.YoId)
                ui.Boton(pie, "Cambiar mapa", Secundario, cambiarMapa, ancho: 300, alto: 116);
            ui.Boton(pie, "Salir de la sala", Secundario, sala.SalirAsync, ancho: 350, alto: 116);
        }

        void Nota(string texto)
        {
            var fondo = Contenedor(pie, "Nota", vertical: false, alto: 116);
            fondo.GetComponent<LayoutElement>().flexibleWidth = 1;
            var nota = ui.Texto(fondo.transform, texto, 34, Color.white, 116);
            nota.alignment = TextAnchor.MiddleCenter;
            nota.GetComponent<LayoutElement>().flexibleWidth = 1;
            Encoger(nota, 24);
        }

        // --- Jugadores de pie ---------------------------------------------------

        IEnumerable<JugadorSala> PrimeroYo(EstadoSala estado)
        {
            yield return sala.Yo;
            foreach (var jugador in estado.jugadores)
            {
                if (jugador.id != sala.YoId)
                    yield return jugador;
            }
        }

        // El primero queda en el centro y los demás se reparten a los lados.
        static T[] Centrar<T>(List<T> lista)
        {
            var orden = new T[lista.Count];
            for (var i = 0; i < orden.Length; i++)
                orden[orden.Length / 2 + (i % 2 == 0 ? i / 2 : -(i + 1) / 2)] = lista[i];
            return orden;
        }

        void Jugador(JugadorSala jugador, string detalle, Color colorDetalle, bool listo)
        {
            var soyYo = jugador.id == sala.YoId;
            var placa = Puesto(soyYo, out var figura);
            var color = ColorRopa.Buscar(jugador.color);
            figura.Vestir(CatalogoPersonajes.Buscar(jugador.personaje), CatalogoArmas.Buscar(jugador.arma), CatalogoCamuflajes.Buscar(jugador.camuflaje),
                color.Muestra, !sala.Sala.Terminada || jugador.Vivo);
            Rotulo(placa, jugador.gamertag + (soyYo ? " (tú)" : ""), color, detalle, colorDetalle);
            if (listo)
                Marca(placa, 64f);
        }

        void SitioLibre()
        {
            var placa = Puesto(false, out var figura);
            figura.HacerEstatua();
            var texto = ui.Texto(placa, "Libre", 28, Apagado, 84);
            texto.alignment = TextAnchor.MiddleCenter;
        }

        /// <summary>Un sitio de la fila. Devuelve la placa que va a los pies del soldado.</summary>
        Transform Puesto(bool destacado, out FiguraSoldado figura)
        {
            var puesto = Contenedor(puestos, "Puesto", vertical: true);
            FijarAncho(puesto, AnchoPuesto);
            puesto.GetComponent<VerticalLayoutGroup>().spacing = 0;
            var suelo = new GameObject("Suelo", typeof(RectTransform), typeof(LayoutElement));
            suelo.transform.SetParent(puesto.transform, false);
            suelo.GetComponent<LayoutElement>().flexibleHeight = 1;
            // Un poco por debajo, para que la placa quede delante de las botas.
            figura = FiguraSoldado.Crear(suelo.transform, destacado ? 620f : 550f, new Vector2(0f, -36f));

            var placa = Contenedor(puesto.transform, "Placa", vertical: true);
            var fondo = placa.AddComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = destacado ? Destacada : Tarjeta;
            var grupo = placa.GetComponent<VerticalLayoutGroup>();
            grupo.padding = new RectOffset(16, 16, 10, 12);
            grupo.spacing = 2;
            return placa.transform;
        }

        void Rotulo(Transform placa, string nombre, ColorRopa color, string detalle, Color colorDetalle)
        {
            var franja = new GameObject("Color", typeof(Image), typeof(LayoutElement));
            franja.transform.SetParent(placa, false);
            franja.GetComponent<Image>().color = color.Muestra;
            franja.GetComponent<LayoutElement>().preferredHeight = 8;
            Centrado(ui.Texto(placa, nombre, 32, Color.white, 44, FontStyle.Bold));
            if (detalle != "")
                Centrado(ui.Texto(placa, detalle, 26, colorDetalle, 34));
        }

        static void Centrado(Text texto)
        {
            texto.alignment = TextAnchor.MiddleCenter;
            Encoger(texto, 18);
        }

        // Los textos largos se achican para caber en su sitio.
        static void Encoger(Text texto, int minimo)
        {
            texto.resizeTextMaxSize = texto.fontSize;
            texto.resizeTextMinSize = minimo;
            texto.resizeTextForBestFit = true;
        }
    }
}
