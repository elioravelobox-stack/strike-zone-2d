using System;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Mapas;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Ajustes: el perfil con sus logros, el sonido y los gráficos, y la entrada a mover los botones.</summary>
    public sealed class PantallaAjustes : MonoBehaviour
    {
        const float AnchoMenu = 520f;
        const float AltoMenu = 112f;
        const float AnchoOpcion = 270f;

        BackendJuego backend;
        ControlProgreso progreso;
        Func<Task> cerrarSesion;
        PantallaMandos mandos;
        ConstructorUI ui;
        GameObject panel;
        Transform contenido;
        ScrollRect rollo;
        Text aviso;
        Image[] pestanas;

        /// <param name="cerrarSesion">Lo que hace el botón del perfil.</param>
        public void Construir(Transform lienzo, BackendJuego backend, ControlProgreso progreso, ControlSala sala, Func<Task> cerrarSesion)
        {
            (this.backend, this.progreso, this.cerrarSesion) = (backend, progreso, cerrarSesion);
            panel = new GameObject("Ajustes", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "lobby");
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            var margen = raiz.GetComponent<VerticalLayoutGroup>();
            (margen.padding, margen.spacing) = (new RectOffset(50, 50, 40, 40), 16);
            ui.Texto(raiz.transform, "Ajustes", 60, Color.white, 90, FontStyle.Bold);

            var cuerpo = Contenedor(raiz.transform, "Cuerpo", vertical: false);
            cuerpo.GetComponent<LayoutElement>().flexibleHeight = 1;
            var columnas = cuerpo.GetComponent<HorizontalLayoutGroup>();
            (columnas.childForceExpandHeight, columnas.spacing) = (true, 50);
            var menu = Contenedor(cuerpo.transform, "Opciones", vertical: true);
            FijarAncho(menu, AnchoMenu);
            var perfil = ui.Boton(menu.transform, "Perfil", Secundario, () => Mostrar(0), alto: AltoMenu);
            var sonido = ui.Boton(menu.transform, "Sonido", Secundario, () => Mostrar(1), alto: AltoMenu);
            var graficos = ui.Boton(menu.transform, "Gráficos", Secundario, () => Mostrar(4), alto: AltoMenu);
            var sensibilidad = ui.Boton(menu.transform, "Sensibilidad", Secundario, () => Mostrar(2), alto: AltoMenu);
            ui.Boton(menu.transform, "Controles", Secundario, () => mandos.AbrirAsync(), alto: AltoMenu);
            var creditos = ui.Boton(menu.transform, "Créditos", Secundario, () => Mostrar(3), alto: AltoMenu);
            pestanas = new[] { perfil, sonido, sensibilidad, creditos, graficos }.Select(t => t.transform.parent.GetComponent<Image>()).ToArray();
            var hueco = Contenedor(menu.transform, "Hueco", vertical: true);
            hueco.GetComponent<LayoutElement>().flexibleHeight = 1;
            ui.Boton(menu.transform, "Listo", Acento, () =>
            {
                panel.SetActive(false);
                return Task.CompletedTask;
            }, alto: 120);

            var derecha = Contenedor(cuerpo.transform, "Contenido", vertical: true);
            derecha.GetComponent<LayoutElement>().flexibleWidth = 1;
            aviso = ui.Texto(derecha.transform, "", 34, new Color(1f, 0.8f, 0.4f), 44);
            contenido = ListaDesplazable(derecha.transform);
            rollo = contenido.GetComponentInParent<ScrollRect>();
            mandos = gameObject.AddComponent<PantallaMandos>();
            mandos.Construir(lienzo);
            panel.SetActive(false);

            sala.AlCambiar += () =>
            {
                // La partida empieza aunque uno esté mirando los ajustes.
                if (sala.Sala is not { Jugando: true })
                    return;
                panel.SetActive(false);
                mandos.Cerrar();
            };
        }

        public Task AbrirAsync()
        {
            panel.SetActive(true);
            return Mostrar(0);
        }

        async Task Mostrar(int cual)
        {
            aviso.text = "";
            for (var i = 0; i < pestanas.Length; i++)
                pestanas[i].color = i == cual ? Elegida : Secundario;
            Vaciar();
            if (cual == 1)
                Sonido();
            if (cual == 2)
                Sensibilidad();
            if (cual == 3)
                Creditos();
            if (cual == 4)
                LosGraficos();
            if (cual != 0)
                return;
            Perfil();
            if (!backend.HaySesion)
                return;
            // Lo que ya se sabía se ve al momento, y lo nuevo cuando llega.
            await progreso.CargarAsync();
            Vaciar();
            Perfil();
        }

        void Vaciar()
        {
            foreach (Transform hijo in contenido)
                Destroy(hijo.gameObject);
            rollo.verticalNormalizedPosition = 1f;
        }

        void Titulo(string texto) => ui.Texto(contenido, texto, 40, Color.white, 70, FontStyle.Bold);

        // --- Perfil -------------------------------------------------------------

        void Perfil()
        {
            if (!backend.HaySesion)
            {
                Titulo("Entra con tu cuenta para ver tu perfil.");
                return;
            }
            ui.Fila(contenido, backend.Cuenta.Gamertag, "Nombre", Apagado);
            ui.Fila(contenido, backend.Cuenta.Correo, "Correo", Apagado, ("Cerrar sesión", Secundario, async () =>
            {
                await cerrarSesion();
                panel.SetActive(false);
            }));

            var todos = progreso.Armas.Concat(progreso.Personajes).Concat(progreso.Camuflajes).ToArray();
            Titulo($"Logros: {todos.Count(l => l.ganada)} de {todos.Length}");
            foreach (var logro in progreso.Personajes)
                Logro(logro, "Personaje " + CatalogoPersonajes.Buscar(logro.clave).Nombre);
            foreach (var logro in progreso.Armas)
                Logro(logro, "Arma " + CatalogoArmas.Buscar(logro.clave).Nombre);
            foreach (var logro in progreso.Camuflajes)
                Logro(logro, "Camuflaje " + CatalogoCamuflajes.Buscar(logro.clave).Nombre);
        }

        void Logro(Logro logro, string premio)
        {
            var llevas = Mathf.Min(logro.llevas, logro.meta);
            var detalle = logro.meta == 0 ? "La tienes desde el principio" : logro.ganada ? $"{logro.Descripcion}: conseguido" : $"{logro.Descripcion}: {llevas} de {logro.meta}";
            var fondo = ui.Fila(contenido, premio, detalle, logro.ganada ? Conectado : Apagado);
            var lleno = logro.ganada || logro.meta == 0 ? 1f : (float)llevas / logro.meta;
            // Una raya abajo que se va llenando.
            foreach (var (color, hasta) in new[] { (new Color(1f, 1f, 1f, 0.12f), 1f), (logro.ganada ? Conectado : Acento, lleno) })
            {
                var raya = new GameObject("Avance", typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
                raya.GetComponent<LayoutElement>().ignoreLayout = true;
                raya.rectTransform.SetParent(fondo.transform, false);
                (raya.rectTransform.anchorMin, raya.rectTransform.anchorMax) = (Vector2.zero, new Vector2(hasta, 0f));
                (raya.rectTransform.offsetMin, raya.rectTransform.offsetMax) = (Vector2.zero, new Vector2(0f, 8f));
                (raya.color, raya.raycastTarget) = (color, false);
            }
        }

        // --- Créditos -------------------------------------------------------------

        // Quienes dejaron sus modelos, fotos y grabaciones para que cualquiera los use. Con más detalle, en los LEEME.txt de cada carpeta.
        const string EnSketchfab = ", en Sketchfab. CC BY 4.0, con cambios";

        void Creditos()
        {
            Titulo("Hecho con el trabajo de");
            foreach (var (que, quien) in new[]
            {
                ("Cuerpo de Eclipse", "«Knight (Final)», de Daniel Gryningstjerna" + EnSketchfab),
                ("Cuerpo de Geoda", "«Ancient Brass Golem», de Lazanja" + EnSketchfab),
                ("Cuerpo de Tormenta", "«Sci-Fi Soldier / Futuristic Combat Trooper», de ART_LOLL" + EnSketchfab),
                ("Cuerpo de Micelio", "«Cursed Undead Soldier Rig», de DM-913" + EnSketchfab),
                ("Cuerpo de Polilla", "«Female Knight Model», de Desmond.Ballantyne" + EnSketchfab),
                ("Cuerpo de Ámbar", "«Warrior of the Sewer Lands», de Spinnee" + EnSketchfab),
                ("Cuerpo de Engranaje", "«Armored Guard Knight Rig», de DM-913" + EnSketchfab),
                ("Cuerpo de Marea", "«Strong Knight», de DJMaesen" + EnSketchfab),
                ("Cuerpo de Panal", "«Sci-Fi Soldier», de Lazanja" + EnSketchfab),
                ("Cuerpo de Vitral", "«Female Noble Knight Armor», de Meast" + EnSketchfab),
                ("Vector", "«KRSV VECTOR», de h1ggs" + EnSketchfab),
                ("MP5", "«MP5 Submachine Gun», de Rotuma" + EnSketchfab),
                ("SCAR", "«SCAR L», de DelthorGames" + EnSketchfab),
                ("AUG", "«Steyr AUG A3», de Dmitriev Evgeny" + EnSketchfab),
                ("Tejón silencioso", "«Honey Badger», de bagusmars" + EnSketchfab),
                ("AWP", "«Sniper», de DJMaesen" + EnSketchfab),
                ("Pesado .50", "«Heavy Sniper Rifle», de tnnv" + EnSketchfab),
                ("Táctico", "«Modern Sniper Rifle | Free Lowpoly», de Vlasov Daniil" + EnSketchfab),
                ("Licencia CC BY 4.0", "creativecommons.org/licenses/by/4.0"),
                ("Manos y esqueleto", "Microsoft Rocketbox, © 2020 Microsoft. Licencia MIT"),
                ("Escorpión", "Kutejnikov, en OpenGameArt. Licencia CC BY 4.0, con cambios"),
                ("AK-47", "loafbrr, en OpenGameArt"),
                ("M4", "3dmodelscc0.com, en OpenGameArt"),
                ("Las demás armas", "Dominio público (CC0), en OpenGameArt"),
                ("Movimientos", "Quaternius. Dominio público (CC0)"),
                ("Texturas y fondos", "Poly Haven. Dominio público (CC0)"),
                ("Disparos", "B. Jaszczak, B. Nelson, K. Heras y M. Nanney (CC0)"),
                ("Recargas", "SpringySpringo y zer0_sol, en OpenGameArt (CC0)"),
                ("Detector de personas", "YOLOX, © 2021-2022 Megvii Inc. Licencia Apache 2.0")
            })
                ui.Fila(contenido, que, quien, Apagado);
        }

        // --- Sonido y gráficos ----------------------------------------------------

        const int SegunCalidad = -1;

        void Sonido()
        {
            Titulo("Sonido");
            Volumen("Música", () => Preferencias.Musica, v => Preferencias.Musica = v);
            Volumen("Disparos", () => Preferencias.Efectos, v => Preferencias.Efectos = v);
            Volumen("Voces", () => Preferencias.Voces, v => Preferencias.Voces = v);
        }

        void LosGraficos()
        {
            Titulo("Gráficos de los mapas");
            Opciones("Calidad", () => Preferencias.Graficos switch
                {
                    Graficos.Maximos => "Todo: sombras en vivo y resplandor del sol. Para teléfonos potentes.",
                    Graficos.Altos => "Todo el detalle, con sombras en vivo y sin resplandor.",
                    Graficos.Medios => "Menos nítida y con menos partículas, pero más fluida.",
                    Graficos.Bajos => "Sin relieve y mucho menos nítida: la más ligera.",
                    _ => $"Baja sola si el teléfono va lento. Ahora va en {AjusteDeNitidez.Automatico}."
                },
                new[] { ("Automática", Graficos.Automaticos), ("Máxima", Graficos.Maximos), ("Alta", Graficos.Altos), ("Media", Graficos.Medios), ("Baja", Graficos.Bajos) },
                () => Preferencias.Graficos, v => Preferencias.Graficos = v);
            Opciones("Movimiento", () => Preferencias.Cuadros > 30 ? "60 imágenes por segundo. Gasta más batería." : "30 imágenes por segundo. Gasta menos y calienta menos.",
                new[] { ("Fluido", 60), ("Ahorro", 30) }, () => Preferencias.Cuadros, v => Preferencias.Cuadros = v);
            Titulo("A tu gusto");
            AlGusto(Gusto.Colores, "Colores", "Cómo de fuertes se ven.", ("Naturales", SegunCalidad), ("Vivos", 1));
            AlGusto(Gusto.Sombras, "Sombras en vivo", "La que echa cada personaje al sol.", ("Según la calidad", SegunCalidad), ("Sí", 1), ("No", 0));
            AlGusto(Gusto.Resplandor, "Resplandor", "El sol, el fuego y las luces deslumbran.", ("Según la calidad", SegunCalidad), ("Sí", 1), ("No", 0));
            AlGusto(Gusto.Relieve, "Relieve y reflejos", "En paredes, suelos, hielo y charcos.", ("Según la calidad", SegunCalidad), ("Sí", 1), ("No", 0));
            AlGusto(Gusto.Texturas, "Texturas", "Las ligeras gastan menos memoria.", ("Según la calidad", SegunCalidad), ("Nítidas", 1), ("Ligeras", 0));
            AlGusto(Gusto.Bordes, "Bordes suaves", "Sin escalones en las líneas.", ("Según la calidad", SegunCalidad), ("Sí", 1), ("No", 0));
            AlGusto(Gusto.Particulas, "Nieve, polvo y chispas", "Lo que flota en el aire.", ("Según la calidad", SegunCalidad), ("Muchas", 2), ("Algunas", 1), ("Casi nada", 0));
            AlGusto(Gusto.Resolucion, "Nitidez de la imagen", "Con menos, va más fluido.", ("Según la calidad", SegunCalidad), ("Completa", 2), ("Intermedia", 1), ("Reducida", 0));
            ui.Boton(contenido, "Dejar como al principio", Secundario, () =>
            {
                foreach (Gusto gusto in Enum.GetValues(typeof(Gusto)))
                    Preferencias.Poner(gusto, SegunCalidad);
                (Preferencias.Graficos, Preferencias.Cuadros) = (Graficos.Automaticos, 60);
                return Mostrar(4);
            }, alto: 100);
        }

        void AlGusto(Gusto gusto, string nombre, string detalle, params (string nombre, int valor)[] opciones) =>
            Opciones(nombre, () => detalle, opciones, () => Preferencias.Leer(gusto), v => Preferencias.Poner(gusto, v));

        // --- Sensibilidad ---------------------------------------------------------

        void Sensibilidad()
        {
            Titulo("Sensibilidad");
            var barras = new[]
            {
                Barra("Mirar", () => Preferencias.Sensibilidad, v => Preferencias.Sensibilidad = v),
                Barra("Con la mira", () => Preferencias.SensibilidadMira, v => Preferencias.SensibilidadMira = v),
                Barra("Caminar", () => Preferencias.SensibilidadPalanca, v => Preferencias.SensibilidadPalanca = v)
            };
            Titulo("Arrastra el dedo aquí para probar cómo gira la vista");
            Probador();
            ui.Boton(contenido, "Dejar como al principio", Secundario, () =>
            {
                foreach (var barra in barras)
                    barra.value = 0.5f;
                return Task.CompletedTask;
            }, alto: 100);
        }

        // De 1 a 100, que se entiende mejor que las veces que multiplica.
        Slider Barra(string nombre, Func<float> leer, Action<float> guardar)
        {
            var fila = Tarjeta(nombre, 130);
            FijarAncho(ui.Texto(fila, nombre, 38, Color.white, 100).gameObject, AnchoOpcion);
            Text numero = null;
            void Rotular() => numero.text = Mathf.RoundToInt(Mathf.Lerp(1f, 100f, leer())).ToString();
            var barra = ui.Deslizador(fila, leer(), valor =>
            {
                guardar(valor);
                Rotular();
            });
            numero = ui.Texto(fila, "", 44, Color.white, 100, FontStyle.Bold);
            numero.alignment = TextAnchor.MiddleCenter;
            FijarAncho(numero.gameObject, 120f);
            Rotular();
            return barra;
        }

        // Un trozo de paisaje al tamaño que tiene en la partida, que gira igual que allí.
        void Probador()
        {
            const float Alto = 270f, AltoDePantalla = 1080f, GradosDeAlto = 60f;
            var marco = new GameObject("Probador", typeof(RawImage), typeof(LayoutElement)).GetComponent<RawImage>();
            marco.transform.SetParent(contenido, false);
            marco.GetComponent<LayoutElement>().preferredHeight = Alto;
            var paisaje = Resources.Load<Texture2D>("Fondos/mapa_templo");
            // Al llegar al borde sigue con su reflejo, para poder girar sin fin.
            paisaje.wrapModeU = TextureWrapMode.Mirror;
            marco.texture = paisaje;
            var aspecto = (float)paisaje.width / paisaje.height;
            var lugar = new Vector2(0.5f, 0.55f);
            void Pintar()
            {
                var medio = new Vector2(marco.rectTransform.rect.width / AltoDePantalla / aspecto, Alto / AltoDePantalla);
                lugar.y = Mathf.Clamp(lugar.y, medio.y / 2f, 1f - medio.y / 2f);
                marco.uvRect = new Rect(lugar - medio / 2f, medio);
            }
            marco.gameObject.AddComponent<ZonaTactil>().AlArrastrar = (_, movido) =>
            {
                var grados = MandosMapa.Grados(movido);
                lugar += new Vector2(grados.x / (GradosDeAlto * aspecto), grados.y / GradosDeAlto);
                Pintar();
            };
            var mira = new GameObject("Mira", typeof(Image)).GetComponent<Image>();
            mira.rectTransform.SetParent(marco.transform, false);
            mira.rectTransform.sizeDelta = Vector2.one * 14f;
            (mira.sprite, mira.raycastTarget) = (Imagenes.Buscar("Iconos/circulo"), false);
            Canvas.ForceUpdateCanvases();
            Pintar();
        }

        Transform Tarjeta(string nombre, float alto)
        {
            var fila = Contenedor(contenido, nombre, vertical: false, alto: alto);
            var fondo = fila.AddComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = ConstructorUI.Tarjeta;
            var grupo = fila.GetComponent<HorizontalLayoutGroup>();
            (grupo.padding, grupo.spacing) = (new RectOffset(28, 20, 15, 15), 16);
            return fila.transform;
        }

        void Volumen(string nombre, Func<float> leer, Action<float> guardar)
        {
            var fila = Tarjeta(nombre, 116);
            FijarAncho(ui.Texto(fila, nombre, 38, Color.white, 100).gameObject, AnchoOpcion);
            Text boton = null;
            // Al volver a ponerla queda como estaba.
            var anterior = leer() > 0f ? leer() : 1f;
            void Rotular() => boton.text = leer() > 0f ? "Quitar" : "Poner";
            var barra = ui.Deslizador(fila, leer(), valor =>
            {
                guardar(valor);
                if (valor > 0f)
                    anterior = valor;
                Rotular();
            });
            boton = ui.Boton(fila, nombre, Secundario, () =>
            {
                barra.value = leer() > 0f ? 0f : anterior;
                return Task.CompletedTask;
            }, ancho: 210, alto: 86);
            Rotular();
        }

        void Opciones<T>(string nombre, Func<string> detalle, (string nombre, T valor)[] opciones, Func<T> leer, Action<T> guardar)
        {
            var fila = Tarjeta(nombre, 190);
            fila.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            var columna = Contenedor(fila, "Columna", vertical: true, alto: 160);
            columna.GetComponent<LayoutElement>().flexibleWidth = 1;
            columna.GetComponent<VerticalLayoutGroup>().spacing = 8;
            var titulo = ui.Texto(columna.transform, "", 38, Color.white, 52);
            titulo.supportRichText = true;
            var botones = Contenedor(columna.transform, "Botones", vertical: false, alto: 96).transform;
            var fondos = new Image[opciones.Length];
            void Marcar()
            {
                for (var i = 0; i < fondos.Length; i++)
                    fondos[i].color = Equals(opciones[i].valor, leer()) ? Elegida : Secundario;
                titulo.text = $"{nombre}  <size=28><color=#C2C4BD>{detalle()}</color></size>";
            }
            for (var i = 0; i < opciones.Length; i++)
            {
                var valor = opciones[i].valor;
                fondos[i] = ui.Boton(botones, opciones[i].nombre, Secundario, () =>
                {
                    guardar(valor);
                    Marcar();
                    return Task.CompletedTask;
                }, alto: 92).transform.parent.GetComponent<Image>();
            }
            Marcar();
        }
    }
}
