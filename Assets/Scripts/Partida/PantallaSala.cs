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
        Transform modos;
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

            var barra = Contenedor(raiz.transform, "Barra", vertical: false, alto: 104);
            titulo = ui.Texto(barra.transform, "", 60, Color.white, 90, FontStyle.Bold);
            titulo.GetComponent<LayoutElement>().flexibleWidth = 1;
            Encoger(titulo, 34);
            modos = Contenedor(barra.transform, "Modos", vertical: false, alto: 90).transform;
            Voz.BotonesVoz.Poner(barra, BotonDeVoz(barra.transform, "HABLAR", "microfono_no"), BotonDeVoz(barra.transform, "VOCES", "altavoz"), Avisar);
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

        static Image BotonDeVoz(Transform barra, string rotulo, string icono)
        {
            const float Lado = 104f;
            var boton = BotonRedondo.Crear(barra, rotulo, icono, Lado);
            var medidas = boton.gameObject.AddComponent<LayoutElement>();
            (medidas.preferredWidth, medidas.minWidth, medidas.preferredHeight, medidas.flexibleWidth) = (Lado, Lado, Lado, 0);
            return boton;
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
            foreach (var sitio in new[] { modos, puestos, pie })
            {
                foreach (Transform hijo in sitio)
                    Destroy(hijo.gameObject);
            }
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
                var placa = Puesto(puestos, AnchoPuesto, false, out var figura);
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
            var mando = estado.anfitrion_id == sala.YoId;
            // Quien manda ya ve el modo en los botones de al lado.
            titulo.text = "Sala de " + anfitrion?.gamertag + "  ·  " + CatalogoMapas.NombreDeSala(estado.mapa, mando ? null : estado.modo);
            if (mando && estado.EnMapa)
                PantallaModo.ElegirModo(ui, modos, estado.PorEscuadras, sala.ElegirModoAsync, 430f, 90f);
            if (estado.PorEscuadras)
                PintarEscuadras(estado, jugador => (Detalle(estado, jugador), Claro));
            else
                PintarFila(estado);

            OtrosBotones();
            var hayInvitar = estado.jugadores.Length < estado.Cupo;
            var vacia = estado.PorEscuadras ? Array.Find(Escuadra.Todas, e => estado.DeEscuadra(e.Clave).Length == 0) : null;
            if (estado.jugadores.Length < 2)
                ui.Boton(pie, estado.EnMapa ? "Invitar jugadores" : "Invitar amigos", Acento, invitar, alto: 116);
            else
            {
                // En los mapas puede llamar cualquiera de la sala; con la cámara, quien la creó.
                if (hayInvitar && (mando || estado.EnMapa))
                    ui.Boton(pie, "Invitar", Secundario, invitar, ancho: 220, alto: 116);
                if (!mando)
                    Nota($"Esperando a que {anfitrion?.gamertag} empiece...");
                else if (vacia != null)
                    Nota($"Falta alguien en la escuadra {vacia.Nombre}");
                else
                    ui.Boton(pie, "Iniciar partida", Acento, sala.EmpezarAsync, alto: 116);
            }
        }

        void PintarFila(EstadoSala estado)
        {
            // Los sitios libres se ven como estatuas, que cobran vida cuando entra un amigo.
            var jugadores = new List<JugadorSala>(PrimeroYo(estado));
            while (jugadores.Count < estado.Cupo)
                jugadores.Add(null);
            foreach (var jugador in Centrar(jugadores))
            {
                if (jugador != null)
                    Jugador(puestos, AnchoPuesto, jugador, Detalle(estado, jugador), Claro, false);
                else
                    SitioLibre(puestos, AnchoPuesto);
            }
        }

        // La azul a la izquierda y la roja a la derecha, en todos los teléfonos.
        void PintarEscuadras(EstadoSala estado, Func<JugadorSala, (string texto, Color color)> detalle)
        {
            foreach (var escuadra in Escuadra.Todas)
            {
                var suyos = estado.DeEscuadra(escuadra.Clave);
                var bando = Contenedor(puestos, "Escuadra " + escuadra.Nombre, vertical: true);
                FijarAncho(bando, 0f);
                bando.GetComponent<LayoutElement>().flexibleWidth = 1;
                var fondo = bando.AddComponent<Image>();
                Imagenes.DarForma(fondo);
                fondo.color = new Color(escuadra.Color.r * 0.55f, escuadra.Color.g * 0.55f, escuadra.Color.b * 0.55f, 0.42f);
                var grupo = bando.GetComponent<VerticalLayoutGroup>();
                (grupo.padding, grupo.spacing) = (new RectOffset(16, 16, 12, 14), 4);

                var cabeza = Contenedor(bando.transform, "Cabeza", vertical: false, alto: 76);
                var nombre = ui.Texto(cabeza.transform, $"Escuadra {escuadra.Nombre}  {suyos.Length} / {Escuadra.Cupo}", 42, escuadra.Color, 76, FontStyle.Bold);
                nombre.GetComponent<LayoutElement>().flexibleWidth = 1;
                if (sala.Yo.equipo != escuadra.Clave && suyos.Length < Escuadra.Cupo)
                    ui.Boton(cabeza.transform, "Pasarme aquí", Secundario, sala.CambiarEscuadraAsync, ancho: 300, alto: 76);

                var fila = Contenedor(bando.transform, "Sitios", vertical: false);
                fila.GetComponent<LayoutElement>().flexibleHeight = 1;
                var hueco = fila.GetComponent<HorizontalLayoutGroup>();
                (hueco.spacing, hueco.childForceExpandHeight, hueco.childForceExpandWidth) = (8, true, true);
                for (var i = 0; i < Escuadra.Cupo; i++)
                {
                    if (i >= suyos.Length)
                    {
                        SitioLibre(fila.transform, 0f);
                        continue;
                    }
                    var (texto, color) = detalle(suyos[i]);
                    Jugador(fila.transform, 0f, suyos[i], texto, color, suyos[i].revancha);
                }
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
            var ganadora = Escuadra.Buscar(estado.ganador_equipo);
            titulo.text = ganadora != null ? sala.Yo.equipo == ganadora.Clave ? "¡Ganó tu escuadra!" : $"Ganó la escuadra {ganadora.Nombre}"
                : ganador == null ? "Partida terminada" : ganador.id == sala.YoId ? "¡Ganaste!" : $"Ganó {ganador.gamertag}";
            // En un 1 contra 1 la partida acaba al morir: es aquí donde se ve quién fue.
            if (!sala.Yo.Vivo)
                Decir("Te eliminó " + estado.QuienElimino(sala.Yo), Alerta);
            // El ganador, en el centro.
            var orden = new List<JugadorSala>(estado.jugadores);
            orden.Sort((a, b) => (b.id == estado.ganador_id).CompareTo(a.id == estado.ganador_id));
            (string, Color) Detalle(JugadorSala jugador) =>
                ($"Bajas: {jugador.bajas}" + (jugador.revancha ? "  ·  Listo" : ""), jugador.revancha ? Conectado : Claro);
            if (estado.PorEscuadras)
                PintarEscuadras(estado, Detalle);
            else
            {
                foreach (var jugador in Centrar(orden))
                {
                    var (texto, color) = Detalle(jugador);
                    Jugador(puestos, AnchoPuesto, jugador, texto, color, jugador.revancha);
                }
            }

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

        void Jugador(Transform fila, float ancho, JugadorSala jugador, string detalle, Color colorDetalle, bool listo)
        {
            var soyYo = jugador.id == sala.YoId;
            var placa = Puesto(fila, ancho, soyYo, out var figura);
            var color = ColorRopa.Buscar(jugador.color);
            figura.Vestir(CatalogoPersonajes.Buscar(jugador.personaje), CatalogoArmas.Buscar(jugador.arma), CatalogoCamuflajes.Buscar(jugador.camuflaje),
                color.Muestra, !sala.Sala.Terminada || jugador.Vivo);
            Rotulo(placa, jugador.gamertag + (soyYo ? " (tú)" : ""), color, detalle, colorDetalle);
            Voz.MarcaVoz.Poner(placa, jugador);
            if (listo)
                Marca(placa, 64f);
        }

        void SitioLibre(Transform fila, float ancho)
        {
            var placa = Puesto(fila, ancho, false, out var figura);
            figura.HacerEstatua();
            var texto = ui.Texto(placa, "Libre", 28, Apagado, 84);
            texto.alignment = TextAnchor.MiddleCenter;
        }

        /// <summary>Un sitio de la fila. Devuelve la placa que va a los pies del soldado.</summary>
        /// <param name="ancho">Con 0, el que le toque al repartir la fila por igual, con el soldado a juego.</param>
        Transform Puesto(Transform fila, float ancho, bool destacado, out FiguraSoldado figura)
        {
            var apretado = ancho == 0f;
            var puesto = Contenedor(fila, "Puesto", vertical: true);
            FijarAncho(puesto, ancho);
            if (apretado)
                puesto.GetComponent<LayoutElement>().flexibleWidth = 1;
            puesto.GetComponent<VerticalLayoutGroup>().spacing = 0;
            var suelo = new GameObject("Suelo", typeof(RectTransform), typeof(LayoutElement));
            suelo.transform.SetParent(puesto.transform, false);
            suelo.GetComponent<LayoutElement>().flexibleHeight = 1;
            // Un poco por debajo, para que la placa quede delante de las botas.
            figura = FiguraSoldado.Crear(suelo.transform, (destacado ? 620f : 550f) * (apretado ? 0.76f : 1f), new Vector2(0f, -36f));

            var placa = Contenedor(puesto.transform, "Placa", vertical: true);
            var fondo = placa.AddComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = destacado ? Destacada : Tarjeta;
            var grupo = placa.GetComponent<VerticalLayoutGroup>();
            grupo.padding = apretado ? new RectOffset(6, 6, 8, 10) : new RectOffset(16, 16, 10, 12);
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
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.resizeTextMaxSize = texto.fontSize;
            texto.resizeTextMinSize = minimo;
            texto.resizeTextForBestFit = true;
        }
    }
}
