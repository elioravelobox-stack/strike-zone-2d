using System;
using System.Threading.Tasks;
using LightWars.AR;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Mapas;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>
    /// Pantalla de registro, login y amigos, con paso a las salas y a la práctica. Se construye sola por código:
    /// el menú LightWars > Preparar escena la añade a la escena abierta.
    /// </summary>
    public sealed class PantallaCuentas : MonoBehaviour
    {
        const float SegundosEntreRefrescos = 5f;
        const float SegundosParaAvisar = 3f;
        const float AnchoIzquierda = 860f;
        const float AnchoDerecha = 460f;
        const float AnchoAmigos = 960f;
        // Lo que ocupa la pestaña de amigos en el borde.
        const float AnchoPestana = 230f;

        BackendJuego backend;
        VistaAR camaraAR;
        ControlSala sala;
        PantallaSala pantallaSala;
        ControlProgreso progreso;
        PantallaArmas pantallaArmas;
        PantallaPersonajes pantallaPersonajes;
        PantallaChalecos pantallaChalecos;
        PantallaCamuflajes pantallaCamuflajes;
        PantallaModo pantallaModo;
        PantallaInvitar pantallaInvitar;
        PantallaAjustes pantallaAjustes;
        AvisoInvitacion invitacion;
        PracticaMapa practica;
        EjecutorUI ejecutor;
        ConstructorUI ui;
        GameObject menu;
        GameObject vistaAR;
        GameObject panelAcceso;
        GameObject panelSocial;
        GameObject panelJugar;
        Cajon amigosAbiertos;
        PestanaAmigos pestana;
        FiguraSoldado figura;
        InputField correo;
        InputField contrasena;
        InputField gamertag;
        InputField busqueda;
        Text titulo;
        Text aviso;
        Text avisoAmigos;
        Transform lista;
        Jugador[] resultados = Array.Empty<Jugador>();
        SalaAmigo[] salas = Array.Empty<SalaAmigo>();
        float proximoRefresco;
        bool refrescando;
        bool jugaba;

        void Awake()
        {
            backend = FindAnyObjectByType<BackendJuego>();
            if (backend == null)
                backend = new GameObject("BackendJuego").AddComponent<BackendJuego>();

            camaraAR = FindAnyObjectByType<VistaAR>();
            sala = gameObject.AddComponent<ControlSala>();
            sala.Iniciar(backend);
            gameObject.AddComponent<Voz.ControlVoz>().Iniciar(sala);
            progreso = gameObject.AddComponent<ControlProgreso>();
            progreso.Iniciar(backend);
            gameObject.AddComponent<MusicaLobby>().Iniciar(EnLobby);
            ConstruirInterfaz();
            gameObject.AddComponent<BotonActualizar>().Iniciar(ui, EnLobby);
            MostrarPanel(false);
            sala.AlCambiar += AlCambiarSala;
            progreso.AlCambiar += VestirSoldado;
            VestirSoldado();
        }

        void VestirSoldado() => figura.Vestir(progreso.Personaje, progreso.Arma, progreso.Camuflaje, null);

        // Si se ven los menús, y no la cámara.
        bool EnLobby() => !vistaAR.activeSelf && practica == null && sala.Sala is not { Jugando: true };

        void AlCambiarSala()
        {
            menu.SetActive(sala.Sala == null && practica == null);
            // Al volver de la sala, que se vea primero el menú.
            if (sala.Sala != null)
                amigosAbiertos.Cerrar();
            var jugando = sala.Sala is { Jugando: true };
            // Al acabar una partida puede haber algo ganado.
            if (jugaba && !jugando && backend.HaySesion)
                progreso.CargarEnSegundoPlano();
            jugaba = jugando;
        }

        void Start() => ejecutor.Ejecutar(async () =>
        {
            if (backend.HaySesion || await backend.Cuenta.RestaurarSesionAsync())
                await EntrarAsync();
        });

        void Update()
        {
            if (ejecutor.Ocupado || refrescando || !panelSocial.activeInHierarchy || Time.unscaledTime < proximoRefresco)
                return;
            RefrescarEnSegundoPlano();
        }

        // --- Acciones ---------------------------------------------------------

        async Task RegistrarAsync()
        {
            var resultado = await backend.Cuenta.RegistrarAsync(correo.text, contrasena.text, gamertag.text);
            if (resultado == ResultadoRegistro.FaltaConfirmarCorreo)
                Decir("Cuenta creada. Confirma tu correo y luego pulsa Entrar.");
            else
                await EntrarAsync();
        }

        async Task IniciarSesionAsync()
        {
            await backend.Cuenta.IniciarSesionAsync(correo.text, contrasena.text);
            await EntrarAsync();
        }

        async Task EntrarAsync()
        {
            contrasena.text = "";
            titulo.text = backend.Cuenta.Gamertag;
            MostrarPanel(true);
            await RefrescarAsync();
            await progreso.CargarAsync();
        }

        async Task SalirAsync()
        {
            if (sala.Sala != null)
                await sala.SalirAsync();
            // Sin sesión ya no se podría avisar, pero tampoco se espera para siempre.
            await Task.WhenAny(sala.AvisoDeSalida, Task.Delay(TimeSpan.FromSeconds(SegundosParaAvisar)));
            await backend.Cuenta.CerrarSesionAsync();
            progreso.Olvidar();
            VestirSoldado();
            resultados = Array.Empty<Jugador>();
            busqueda.text = "";
            MostrarPanel(false);
        }

        async Task BuscarAsync()
        {
            resultados = await backend.Amigos.BuscarAsync(busqueda.text);
            if (resultados.Length == 0)
                Decir("No hay jugadores con ese nombre.");
            await RefrescarAsync();
        }

        async Task InvitarAsync(string jugadorId)
        {
            await backend.Amigos.EnviarSolicitudAsync(jugadorId);
            resultados = Array.Empty<Jugador>();
            busqueda.text = "";
            Decir("Solicitud enviada.");
            await RefrescarAsync();
        }

        async Task AceptarAsync(string amistadId)
        {
            await backend.Amigos.AceptarAsync(amistadId);
            await RefrescarAsync();
        }

        async Task EliminarAsync(string amistadId)
        {
            await backend.Amigos.EliminarAsync(amistadId);
            await RefrescarAsync();
        }

        async Task RefrescarAsync()
        {
            proximoRefresco = Time.unscaledTime + SegundosEntreRefrescos;
            var amistades = await backend.Amigos.ListarAsync();
            salas = await ListarSalasAsync();
            if (this == null)
                return;
            PintarLista(amistades);
            invitacion.Revisar(salas, amistades);
        }

        async Task<SalaAmigo[]> ListarSalasAsync()
        {
            try
            {
                return await backend.Salas.DeAmigosAsync();
            }
            catch (SupabaseError e) when (e.Codigo == SupabaseError.FuncionInexistente)
            {
                // Sin 07_escuadras.sql los amigos deben seguir viéndose.
                return Array.Empty<SalaAmigo>();
            }
        }

        // No usa Ejecutar: así un toque del jugador no se pierde mientras la lista se actualiza sola.
        async void RefrescarEnSegundoPlano()
        {
            refrescando = true;
            try
            {
                await RefrescarAsync();
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning(e.Message);
                if (this != null && !backend.HaySesion && panelSocial.activeSelf)
                {
                    Decir(e.MensajeJugador);
                    MostrarPanel(false);
                }
            }
            finally
            {
                refrescando = false;
            }
        }

        async Task AbrirARAsync()
        {
            var problema = camaraAR == null
                ? "Falta usar el menú LightWars > Preparar escena."
                : await camaraAR.AbrirAsync(progreso.Arma, progreso.Camuflaje, progreso.Personaje, progreso.SumarDron);
            if (problema == null)
                MostrarAR(true);
            else
                Decir(problema);
        }

        Task CerrarARAsync()
        {
            // El menú vuelve antes que nada, por si la cámara tarda en cerrarse o falla.
            MostrarAR(false);
            camaraAR.Cerrar();
            return Task.CompletedTask;
        }

        void MostrarAR(bool visible)
        {
            menu.SetActive(!visible);
            vistaAR.SetActive(visible);
        }

        // Con los amigos abiertos, el del menú queda tapado.
        void Decir(string mensaje) => aviso.text = avisoAmigos.text = mensaje;

        Task AbrirAmigosAsync()
        {
            amigosAbiertos.Abrir();
            return RefrescarAsync();
        }

        void Avisar(string mensaje)
        {
            Decir(mensaje);
            if (!backend.HaySesion)
                MostrarPanel(false);
        }

        void BotonDeModo(string nombre, string detalle, Func<Task> crear)
        {
            var texto = ui.Boton(panelJugar.transform, nombre, Acento, crear, alto: 150);
            texto.supportRichText = true;
            texto.text = $"<size=48>{nombre}</size>\n<size=25>{detalle}</size>";
        }

        async Task CrearSalaRealAsync()
        {
            if (await HayCamaraAsync())
                pantallaSala.ElegirColorParaCrear();
        }

        // Se pide aquí y no al empezar: en plena partida, los demás ya estarían disparando.
        async Task<bool> HayCamaraAsync()
        {
            if (await PermisoCamara.PedirAsync())
                return true;
            Decir(PermisoCamara.Aviso);
            return false;
        }

        Task CrearSalaEnMapaAsync() => pantallaModo.AbrirAsync("¿En qué mapa van a jugar?",
            mapa => sala.CrearEnMapaAsync(mapa.Clave, pantallaModo.PorEscuadras), conModo: true);

        Task CambiarMapaAsync() => pantallaModo.AbrirAsync("¿A qué mapa cambian?", mapa => sala.ElegirMapaAsync(mapa.Clave));

        async Task UnirseAsync(string amigo, SalaAmigo destino)
        {
            if (!destino.EnMapa)
            {
                if (await HayCamaraAsync())
                    pantallaSala.ElegirColorParaUnirse(amigo, destino);
            }
            else if (CatalogoMapas.Buscar(destino.mapa) == null)
                Decir("Actualiza el juego para entrar en ese mapa.");
            else
                await sala.UnirseEnMapaAsync(destino.sala_id);
        }

        Task PracticarAsync() => pantallaModo.AbrirAsync("¿Dónde quieres practicar?", PracticarEnMapaAsync,
            "Derriba drones que vuelan a tu alrededor, vistos con la cámara.", AbrirARAsync);

        async Task PracticarEnMapaAsync(DatosMapa mapa)
        {
            var arma = mapa.ArmaPara(progreso.Arma);
            practica = gameObject.AddComponent<PracticaMapa>();
            menu.SetActive(false);
            try
            {
                await practica.AbrirAsync(mapa, progreso.Personaje, arma, progreso.CamuflajeDe(arma), new Color(0.85f, 0.15f, 0.15f), () =>
                {
                    CerrarPractica();
                    return Task.CompletedTask;
                }, progreso.Chaleco);
            }
            catch
            {
                CerrarPractica();
                throw;
            }
        }

        void CerrarPractica()
        {
            menu.SetActive(true);
            practica.Cerrar();
            Destroy(practica);
            practica = null;
        }

        // --- Lista ------------------------------------------------------------

        void PintarLista(Amistad[] amistades)
        {
            foreach (Transform hijo in lista)
                Destroy(hijo.gameObject);

            if (resultados.Length > 0)
            {
                Encabezado("Resultados");
                foreach (var j in resultados)
                {
                    if (Array.Exists(amistades, a => a.jugador_id == j.id))
                        Fila(j.gamertag, "Ya en tu lista", Apagado);
                    else
                        Fila(j.gamertag, "", Apagado, ("Agregar", Acento, () => InvitarAsync(j.id)));
                }
            }

            pestana.Contar(Array.FindAll(amistades, a => !a.Aceptada && a.recibida).Length,
                Array.FindAll(amistades, a => a.Aceptada && a.en_linea).Length, salas.Length);
            var pendientes = Array.FindAll(amistades, a => !a.Aceptada);
            if (pendientes.Length > 0)
            {
                Encabezado("Solicitudes");
                foreach (var a in pendientes)
                {
                    if (a.recibida)
                        Fila(a.gamertag, "Quiere ser tu amigo", Apagado,
                            ("Aceptar", Acento, () => AceptarAsync(a.amistad_id)),
                            ("Rechazar", Secundario, () => EliminarAsync(a.amistad_id)));
                    else
                        Fila(a.gamertag, "Esperando respuesta", Apagado,
                            ("Cancelar", Secundario, () => EliminarAsync(a.amistad_id)));
                }
            }

            Encabezado("Amigos");
            var amigos = Array.FindAll(amistades, a => a.Aceptada);
            if (amigos.Length == 0)
                ui.Texto(lista, "Busca un gamertag para agregar a tu primer amigo.", 34, Color.white, 60);
            foreach (var a in amigos)
            {
                var salaAmigo = Array.Find(salas, x => x.amigo_id == a.jugador_id);
                if (salaAmigo != null)
                    Fila(a.gamertag, "Te espera: " + CatalogoMapas.NombreDeSala(salaAmigo.mapa, salaAmigo.modo), Conectado,
                        ("Unirse", Acento, () => UnirseAsync(a.gamertag, salaAmigo)));
                else
                    Fila(a.gamertag, a.en_linea ? "En línea" : "Desconectado", a.en_linea ? Conectado : Apagado,
                        ("Eliminar", Secundario, () => EliminarAsync(a.amistad_id)));
            }
        }

        void Encabezado(string texto) => ui.Texto(lista, texto, 40, Color.white, 80, FontStyle.Bold);

        void Fila(string nombre, string detalle, Color colorDetalle,
            params (string texto, Color color, Func<Task> accion)[] botones) =>
            ui.Fila(lista, nombre, detalle, colorDetalle, botones);

        // --- Construcción de la interfaz --------------------------------------

        void ConstruirInterfaz()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var eventos = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                eventos.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                eventos.AddComponent<StandaloneInputModule>();
#endif
            }

            var lienzo = new GameObject("Lienzo", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            lienzo.transform.SetParent(transform, false);
            lienzo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.AddComponent<EscalaLienzo>();
            ejecutor = new EjecutorUI(lienzo.AddComponent<CanvasGroup>(), Avisar);
            ui = new ConstructorUI(ejecutor);

            menu = new GameObject("Menu", typeof(Image));
            menu.GetComponent<Image>().color = Fondo;
            Estirar(menu, lienzo.transform);
            Escenario.Crear(menu.transform, "lobby");
            // De rodillas para arriba. MostrarPanel lo pone en el hueco que quede libre.
            figura = FiguraSoldado.Crear(menu.transform, 1340f, new Vector2(0f, -420f));
            figura.Rotular(36f);

            var raiz = Contenedor(menu.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, menu.transform));
            var margen = raiz.GetComponent<VerticalLayoutGroup>();
            margen.padding = new RectOffset(50, 50, 40, 40);
            margen.spacing = 16;

            var cabecera = Contenedor(raiz.transform, "Cabecera", vertical: false, alto: 90);
            titulo = ui.Texto(cabecera.transform, "", 60, Color.white, 90, FontStyle.Bold);
            titulo.GetComponent<LayoutElement>().flexibleWidth = 1;
            ui.Boton(cabecera.transform, "Ajustes", Secundario, () => pantallaAjustes.AbrirAsync(), ancho: 290, alto: 90);

            // A la izquierda, la cuenta o la pestaña de los amigos; a la derecha, a qué jugar; en medio se ve el soldado.
            var cuerpo = Contenedor(raiz.transform, "Cuerpo", vertical: false);
            cuerpo.GetComponent<LayoutElement>().flexibleHeight = 1;
            cuerpo.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            var izquierda = Contenedor(cuerpo.transform, "Izquierda", vertical: true).transform;
            FijarAncho(izquierda.gameObject, AnchoIzquierda);
            aviso = ui.Texto(izquierda, "", 34, new Color(1f, 0.8f, 0.4f), 50, FontStyle.Bold);

            // Se puede desplazar, por si el teclado del teléfono tapa una parte.
            var acceso = ListaDesplazable(izquierda);
            panelAcceso = acceso.parent.gameObject;
            correo = ui.Campo(acceso, "Correo", InputField.ContentType.EmailAddress);
            contrasena = ui.Campo(acceso, "Contraseña", InputField.ContentType.Password);
            ui.Boton(acceso, "Entrar", Acento, IniciarSesionAsync);
            ui.Texto(acceso, "¿Primera vez? Elige también un gamertag.", 34, Color.white, 80);
            gamertag = ui.Campo(acceso, "Gamertag", InputField.ContentType.Standard);
            gamertag.characterLimit = 16;
            ui.Boton(acceso, "Crear cuenta", Secundario, RegistrarAsync);

            panelSocial = new GameObject("Social", typeof(RectTransform));
            AjustarAZonaSegura(Estirar(panelSocial, menu.transform));
            pestana = PestanaAmigos.Crear(panelSocial.transform, ui, AbrirAmigosAsync);

            amigosAbiertos = Cajon.Crear(menu.transform, "Amigos abiertos", AnchoAmigos);
            var hoja = amigosAbiertos.Contenido;
            var arriba = Contenedor(hoja, "Arriba", vertical: false, alto: 90);
            ui.Texto(arriba.transform, "Tus amigos", 56, Color.white, 90, FontStyle.Bold).GetComponent<LayoutElement>().flexibleWidth = 1;
            ui.Boton(arriba.transform, "Cerrar", Secundario, () =>
            {
                amigosAbiertos.Cerrar();
                return Task.CompletedTask;
            }, ancho: 220, alto: 90);
            var barra = Contenedor(hoja, "Barra", vertical: false, alto: 110);
            busqueda = ui.Campo(barra.transform, "Buscar gamertag", InputField.ContentType.Standard);
            busqueda.GetComponent<LayoutElement>().flexibleWidth = 1;
            ui.Boton(barra.transform, "Buscar", Acento, BuscarAsync, ancho: 220);
            avisoAmigos = ui.Texto(hoja, "", 32, new Color(1f, 0.8f, 0.4f), 42, FontStyle.Bold);
            lista = ListaDesplazable(hoja);

            var centro = Contenedor(cuerpo.transform, "Centro", vertical: true);
            centro.GetComponent<LayoutElement>().flexibleWidth = 1;
            panelJugar = Contenedor(cuerpo.transform, "Jugar", vertical: true);
            FijarAncho(panelJugar, AnchoDerecha);
            panelJugar.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.LowerRight;
            ui.Boton(panelJugar.transform, "Personajes", Secundario, () => pantallaPersonajes.AbrirAsync(), alto: 120);
            ui.Boton(panelJugar.transform, "Armas", Secundario, () => pantallaArmas.AbrirAsync(), alto: 120);
            ui.Boton(panelJugar.transform, "Chalecos", Secundario, () => pantallaChalecos.AbrirAsync(), alto: 120);
            ui.Boton(panelJugar.transform, "Practicar", Secundario, PracticarAsync, alto: 120);
            BotonDeModo(CatalogoMapas.ModoReal, "Con la cámara, todos juntos", CrearSalaRealAsync);
            BotonDeModo("Multijugador", "En un mapa, cada uno en su casa", CrearSalaEnMapaAsync);

            vistaAR = new GameObject("VistaAR", typeof(RectTransform));
            AjustarAZonaSegura(Estirar(vistaAR, lienzo.transform));
            ui.BotonDeSalida(vistaAR.transform, "Volver", CerrarARAsync);
            vistaAR.SetActive(false);

            pantallaSala = gameObject.AddComponent<PantallaSala>();
            pantallaSala.Construir(lienzo.transform, sala, camaraAR, progreso, () => pantallaPersonajes.AbrirAsync(), () => pantallaArmas.AbrirAsync(),
                () => pantallaInvitar.AbrirAsync(), CambiarMapaAsync, () => pantallaAjustes.AbrirAsync());
            pantallaModo = gameObject.AddComponent<PantallaModo>();
            pantallaModo.Construir(lienzo.transform);
            pantallaInvitar = gameObject.AddComponent<PantallaInvitar>();
            pantallaInvitar.Construir(lienzo.transform, backend, sala);
            invitacion = gameObject.AddComponent<AvisoInvitacion>();
            invitacion.Construir(menu.transform, ui, UnirseAsync);
            // Las últimas, para que queden por encima de las demás.
            pantallaArmas = gameObject.AddComponent<PantallaArmas>();
            pantallaArmas.Construir(lienzo.transform, progreso, sala, () => pantallaCamuflajes.AbrirAsync());
            pantallaCamuflajes = gameObject.AddComponent<PantallaCamuflajes>();
            pantallaCamuflajes.Construir(lienzo.transform, progreso, sala);
            pantallaPersonajes = gameObject.AddComponent<PantallaPersonajes>();
            pantallaPersonajes.Construir(lienzo.transform, progreso, sala);
            pantallaChalecos = gameObject.AddComponent<PantallaChalecos>();
            pantallaChalecos.Construir(lienzo.transform, progreso, sala);
            pantallaAjustes = gameObject.AddComponent<PantallaAjustes>();
            pantallaAjustes.Construir(lienzo.transform, backend, progreso, sala, SalirAsync);
            gameObject.AddComponent<AvisoPremio>().Construir(ui, progreso);
        }

        void MostrarPanel(bool social)
        {
            panelAcceso.SetActive(!social);
            panelSocial.SetActive(social);
            panelJugar.SetActive(social);
            figura.Mover(((social ? AnchoPestana : AnchoIzquierda) - AnchoDerecha) / 2f);
            if (!social)
                amigosAbiertos.Cerrar();
            if (!social)
                titulo.text = "LightWars AR";
        }
    }
}
