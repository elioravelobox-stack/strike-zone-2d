using System;
using System.Threading.Tasks;
using LightWars.AR;
using LightWars.Backend;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>
    /// Pantalla de registro, login y amigos, con paso a la vista AR. Se construye sola por código:
    /// el menú LightWars > Preparar escena la añade a la escena abierta.
    /// </summary>
    public sealed class PantallaCuentas : MonoBehaviour
    {
        const float SegundosEntreRefrescos = 20f;

        static readonly Color Fondo = new(0.05f, 0.07f, 0.11f);
        static readonly Color Tarjeta = new(0.11f, 0.14f, 0.21f);
        static readonly Color Acento = new(0.05f, 0.45f, 0.75f);
        static readonly Color Secundario = new(0.24f, 0.28f, 0.37f);
        static readonly Color Apagado = new(0.62f, 0.67f, 0.76f);
        static readonly Color Conectado = new(0.35f, 0.85f, 0.5f);

        BackendJuego backend;
        VistaAR camaraAR;
        Font fuente;
        CanvasGroup grupo;
        GameObject menu;
        GameObject vistaAR;
        GameObject panelAcceso;
        GameObject panelSocial;
        InputField correo;
        InputField contrasena;
        InputField gamertag;
        InputField busqueda;
        Text titulo;
        Text aviso;
        Transform lista;
        Jugador[] resultados = Array.Empty<Jugador>();
        float proximoRefresco;
        bool ocupado;
        bool refrescando;

        void Awake()
        {
            backend = FindAnyObjectByType<BackendJuego>();
            if (backend == null)
                backend = new GameObject("BackendJuego").AddComponent<BackendJuego>();

            camaraAR = FindAnyObjectByType<VistaAR>();
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ConstruirInterfaz();
            MostrarPanel(false);
        }

        void Start() => Ejecutar(async () =>
        {
            if (backend.HaySesion || await backend.Cuenta.RestaurarSesionAsync())
                await EntrarAsync();
        });

        void Update()
        {
            if (ocupado || refrescando || !panelSocial.activeInHierarchy || Time.unscaledTime < proximoRefresco)
                return;
            RefrescarEnSegundoPlano();
        }

        // --- Acciones ---------------------------------------------------------

        async Task RegistrarAsync()
        {
            var resultado = await backend.Cuenta.RegistrarAsync(correo.text, contrasena.text, gamertag.text);
            if (resultado == ResultadoRegistro.FaltaConfirmarCorreo)
                aviso.text = "Cuenta creada. Confirma tu correo y luego pulsa Entrar.";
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
        }

        async Task SalirAsync()
        {
            await backend.Cuenta.CerrarSesionAsync();
            resultados = Array.Empty<Jugador>();
            busqueda.text = "";
            MostrarPanel(false);
        }

        async Task BuscarAsync()
        {
            resultados = await backend.Amigos.BuscarAsync(busqueda.text);
            if (resultados.Length == 0)
                aviso.text = "No hay jugadores con ese nombre.";
            await RefrescarAsync();
        }

        async Task InvitarAsync(string jugadorId)
        {
            await backend.Amigos.EnviarSolicitudAsync(jugadorId);
            resultados = Array.Empty<Jugador>();
            busqueda.text = "";
            aviso.text = "Solicitud enviada.";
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
            if (this == null)
                return;
            PintarLista(amistades);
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
                    aviso.text = e.MensajeJugador;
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
                : await camaraAR.AbrirAsync();
            if (problema == null)
                MostrarAR(true);
            else
                aviso.text = problema;
        }

        Task CerrarARAsync()
        {
            camaraAR.Cerrar();
            MostrarAR(false);
            return Task.CompletedTask;
        }

        void MostrarAR(bool visible)
        {
            menu.SetActive(!visible);
            vistaAR.SetActive(visible);
        }

        /// <summary>Ejecuta una acción de red, evita toques dobles y muestra el error si lo hay.</summary>
        async void Ejecutar(Func<Task> accion)
        {
            if (ocupado)
                return;
            ocupado = true;
            grupo.interactable = false;
            aviso.text = "";

            try
            {
                await accion();
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning(e.Message);
                if (this != null)
                {
                    aviso.text = e.MensajeJugador;
                    if (!backend.HaySesion)
                        MostrarPanel(false);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                ocupado = false;
                if (this != null)
                    grupo.interactable = true;
            }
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
                Texto(lista, "Busca un gamertag para agregar a tu primer amigo.", 34, Apagado, 60);
            foreach (var a in amigos)
                Fila(a.gamertag, a.en_linea ? "En línea" : "Desconectado", a.en_linea ? Conectado : Apagado,
                    ("Eliminar", Secundario, () => EliminarAsync(a.amistad_id)));
        }

        void Encabezado(string texto) => Texto(lista, texto, 40, Color.white, 80, FontStyle.Bold);

        void Fila(string nombre, string detalle, Color colorDetalle,
            params (string texto, Color color, Func<Task> accion)[] botones)
        {
            var fila = Contenedor(lista, "Fila", vertical: false, alto: 130);
            fila.AddComponent<Image>().color = Tarjeta;
            fila.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(28, 20, 15, 15);

            var textos = Contenedor(fila.transform, "Textos", vertical: true, alto: 100);
            textos.GetComponent<LayoutElement>().flexibleWidth = 1;
            var columna = textos.GetComponent<VerticalLayoutGroup>();
            columna.spacing = 0;
            columna.childAlignment = TextAnchor.MiddleLeft;
            Texto(textos.transform, nombre, 38, Color.white, 52);
            if (detalle != "")
                Texto(textos.transform, detalle, 28, colorDetalle, 40);

            foreach (var (texto, color, accion) in botones)
                Boton(fila.transform, texto, color, accion, ancho: 210, alto: 100);
        }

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
            var escala = lienzo.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1080, 1920);
            grupo = lienzo.AddComponent<CanvasGroup>();

            menu = new GameObject("Menu", typeof(Image));
            menu.GetComponent<Image>().color = Fondo;
            Estirar(menu, lienzo.transform);

            var raiz = Contenedor(menu.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, menu.transform));
            var margen = raiz.GetComponent<VerticalLayoutGroup>();
            margen.padding = new RectOffset(50, 50, 60, 40);
            margen.spacing = 24;

            titulo = Texto(raiz.transform, "", 60, Color.white, 90, FontStyle.Bold);
            aviso = Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 90);

            panelAcceso = Contenedor(raiz.transform, "Acceso", vertical: true);
            correo = Campo(panelAcceso.transform, "Correo", InputField.ContentType.EmailAddress);
            contrasena = Campo(panelAcceso.transform, "Contraseña", InputField.ContentType.Password);
            Boton(panelAcceso.transform, "Entrar", Acento, IniciarSesionAsync);
            Texto(panelAcceso.transform, "¿Primera vez? Elige también un gamertag.", 34, Apagado, 80);
            gamertag = Campo(panelAcceso.transform, "Gamertag", InputField.ContentType.Standard);
            gamertag.characterLimit = 16;
            Boton(panelAcceso.transform, "Crear cuenta", Secundario, RegistrarAsync);

            panelSocial = Contenedor(raiz.transform, "Social", vertical: true);
            panelSocial.GetComponent<LayoutElement>().flexibleHeight = 1;
            var barra = Contenedor(panelSocial.transform, "Barra", vertical: false, alto: 110);
            busqueda = Campo(barra.transform, "Buscar gamertag", InputField.ContentType.Standard);
            busqueda.GetComponent<LayoutElement>().flexibleWidth = 1;
            Boton(barra.transform, "Buscar", Acento, BuscarAsync, ancho: 220);
            lista = ListaDesplazable(panelSocial.transform);
            Boton(panelSocial.transform, "Entrar a AR", Acento, AbrirARAsync);
            Boton(panelSocial.transform, "Cerrar sesión", Secundario, SalirAsync);

            vistaAR = Contenedor(lienzo.transform, "VistaAR", vertical: false);
            AjustarAZonaSegura(Estirar(vistaAR, lienzo.transform));
            var bordes = vistaAR.GetComponent<HorizontalLayoutGroup>();
            bordes.padding = new RectOffset(40, 40, 40, 40);
            bordes.childAlignment = TextAnchor.UpperLeft;
            Boton(vistaAR.transform, "Volver", Secundario, CerrarARAsync, ancho: 220);
            vistaAR.SetActive(false);
        }

        void MostrarPanel(bool social)
        {
            panelAcceso.SetActive(!social);
            panelSocial.SetActive(social);
            if (!social)
                titulo.text = "LightWars AR";
        }

        // Deja libres la cámara frontal y la barra de gestos.
        static void AjustarAZonaSegura(RectTransform rect)
        {
            var segura = Screen.safeArea;
            rect.anchorMin = new Vector2(segura.xMin / Screen.width, segura.yMin / Screen.height);
            rect.anchorMax = new Vector2(segura.xMax / Screen.width, segura.yMax / Screen.height);
        }

        static RectTransform Estirar(GameObject objeto, Transform padre)
        {
            objeto.transform.SetParent(padre, false);
            var rect = (RectTransform)objeto.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static GameObject Contenedor(Transform padre, string nombre, bool vertical, float alto = -1)
        {
            var objeto = new GameObject(nombre, typeof(RectTransform), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<LayoutElement>().preferredHeight = alto;

            HorizontalOrVerticalLayoutGroup grupo = vertical
                ? objeto.AddComponent<VerticalLayoutGroup>()
                : objeto.AddComponent<HorizontalLayoutGroup>();
            grupo.spacing = 20;
            grupo.childControlWidth = grupo.childControlHeight = true;
            grupo.childForceExpandWidth = vertical;
            grupo.childForceExpandHeight = false;
            grupo.childAlignment = vertical ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            return objeto;
        }

        Transform ListaDesplazable(Transform padre)
        {
            var marco = new GameObject("Lista", typeof(RectTransform), typeof(Image), typeof(RectMask2D),
                typeof(ScrollRect), typeof(LayoutElement));
            marco.transform.SetParent(padre, false);
            marco.GetComponent<Image>().color = Color.clear;
            marco.GetComponent<LayoutElement>().flexibleHeight = 1;

            var contenido = Contenedor(marco.transform, "Contenido", vertical: true);
            contenido.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = (RectTransform)contenido.transform;
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = Vector2.zero;

            var scroll = marco.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.content = rect;
            return contenido.transform;
        }

        Text Texto(Transform padre, string contenido, int tamano, Color color, float alto,
            FontStyle estilo = FontStyle.Normal)
        {
            var objeto = new GameObject("Texto", typeof(Text), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<LayoutElement>().preferredHeight = alto;
            var texto = objeto.GetComponent<Text>();
            texto.font = fuente;
            texto.text = contenido;
            texto.fontSize = tamano;
            texto.fontStyle = estilo;
            texto.color = color;
            texto.alignment = TextAnchor.MiddleLeft;
            texto.supportRichText = false;
            texto.raycastTarget = false;
            return texto;
        }

        InputField Campo(Transform padre, string pista, InputField.ContentType tipo)
        {
            var objeto = new GameObject(pista, typeof(Image), typeof(InputField), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<Image>().color = Tarjeta;
            objeto.GetComponent<LayoutElement>().preferredHeight = 110;

            var texto = Texto(objeto.transform, "", 40, Color.white, 110);
            var ejemplo = Texto(objeto.transform, pista, 40, Apagado, 110);
            foreach (var t in new[] { texto, ejemplo })
            {
                var rect = Estirar(t.gameObject, objeto.transform);
                rect.offsetMin = new Vector2(28, 0);
                rect.offsetMax = new Vector2(-28, 0);
            }

            var campo = objeto.GetComponent<InputField>();
            campo.textComponent = texto;
            campo.placeholder = ejemplo;
            campo.contentType = tipo;
            return campo;
        }

        void Boton(Transform padre, string etiqueta, Color color, Func<Task> accion, float ancho = -1, float alto = 110)
        {
            var objeto = new GameObject(etiqueta, typeof(Image), typeof(Button), typeof(LayoutElement));
            objeto.transform.SetParent(padre, false);
            objeto.GetComponent<Image>().color = color;
            var medidas = objeto.GetComponent<LayoutElement>();
            medidas.preferredHeight = alto;
            medidas.preferredWidth = ancho;

            var texto = Texto(objeto.transform, etiqueta, 36, Color.white, alto, FontStyle.Bold);
            texto.alignment = TextAnchor.MiddleCenter;
            Estirar(texto.gameObject, objeto.transform);

            objeto.GetComponent<Button>().onClick.AddListener(() => Ejecutar(accion));
        }
    }
}
