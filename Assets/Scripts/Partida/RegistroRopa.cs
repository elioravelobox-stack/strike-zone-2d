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
    /// <summary>
    /// Antes de empezar, un amigo enfoca a otro con la cámara y se guarda en la sala cómo va vestido. Así cada teléfono
    /// sabe a quién le da, sin fiarse del color que dijo llevar.
    /// </summary>
    public sealed class RegistroRopa : MonoBehaviour
    {
        // Vistas de las que se saca la media.
        const int Vistas = 4;
        const float ConfianzaMinima = 0.5f;

        // Lo que se espera a que se aleje quien no sale entero. Después vale solo con la camiseta.
        const float SegundosDePaciencia = 6f;

        // Entre dos vistas seguidas la ropa no cambia tanto: es que se cruzó otra persona.
        const float OtraPersona = 0.45f;

        // De muy cerca no cabe ni alejando la imagen: se admite más grande. Igual que PersonaEnMira.
        const float AmpliacionDeCerca = 0.6f;
        const float TamanoDeCerca = 0.9f;
        const float MargenDePulso = 6f;

        static readonly Color SinNadie = new(1f, 1f, 1f, 0.6f);

        readonly Color32[] imagen = new Color32[DetectorPersonas.Lado * DetectorPersonas.Lado];
        readonly List<FirmaRopa> vistas = new();
        VistaAR vista;
        ControlSala sala;
        JugadorSala jugador;
        Action<string> alCerrar;
        Text estado;
        Image mira;
        GameObject boton;
        float ampliacion = 1f;
        float finPaciencia;
        int vecesSinVer;
        bool tomando;
        bool cerrado;

        /// <param name="alCerrar">Recibe lo que hay que decirle al jugador, o "" si lo dejó sin terminar.</param>
        public static RegistroRopa Abrir(VistaAR vista, Func<IDetectorPersonas> crearDetector, ControlSala sala,
            JugadorSala jugador, Action<string> alCerrar)
        {
            var registro = new GameObject("RegistroRopa", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(CanvasGroup)).AddComponent<RegistroRopa>();
            (registro.vista, registro.sala, registro.jugador, registro.alCerrar) = (vista, sala, jugador, alCerrar);
            registro.Construir();
            sala.AlCambiar += registro.Revisar;
            registro.Mirar(crearDetector);
            return registro;
        }

        void Construir()
        {
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            gameObject.AddComponent<EscalaLienzo>();
            var ui = new ConstructorUI(new EjecutorUI(GetComponent<CanvasGroup>(), _ => { }));

            mira = new GameObject("Mira", typeof(Image)).GetComponent<Image>();
            mira.rectTransform.SetParent(transform, false);
            mira.rectTransform.sizeDelta = Vector2.one * 170f;
            (mira.sprite, mira.color, mira.raycastTarget) = (Imagenes.Buscar("Iconos/mira"), SinNadie, false);

            var zona = Estirar(new GameObject("Zona", typeof(RectTransform)), transform);
            AjustarAZonaSegura(zona);
            ui.BotonDeSalida(zona, "Volver", () =>
            {
                Cerrar("");
                return Task.CompletedTask;
            });

            Franja(zona, new Vector2(0.5f, 1f), new Vector2(0f, -70f), 84f, ui, $"Apunta a {jugador.gamertag}, de pies a cabeza", 48);
            estado = Franja(zona, new Vector2(0.5f, 0f), new Vector2(0f, 220f), 70f, ui, "Abriendo la cámara...", 38);

            var pie = Contenedor(zona, "Pie", vertical: false, alto: 130);
            var rect = (RectTransform)pie.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            (rect.sizeDelta, rect.anchoredPosition) = (new Vector2(820f, 130f), new Vector2(0f, 100f));
            ui.Boton(pie.transform, $"Es {jugador.gamertag}: registrar", Acento, () =>
            {
                Empezar();
                return Task.CompletedTask;
            }, alto: 130);
            boton = pie;
            boton.SetActive(false);
        }

        static Text Franja(Transform zona, Vector2 ancla, Vector2 sitio, float alto, ConstructorUI ui, string contenido, int letra)
        {
            var fondo = new GameObject("Franja", typeof(Image)).GetComponent<Image>();
            fondo.rectTransform.SetParent(zona, false);
            fondo.rectTransform.anchorMin = fondo.rectTransform.anchorMax = ancla;
            (fondo.rectTransform.sizeDelta, fondo.rectTransform.anchoredPosition) = (new Vector2(1180f, alto), sitio);
            Imagenes.DarForma(fondo);
            (fondo.color, fondo.raycastTarget) = (Tarjeta, false);
            var texto = ui.Texto(fondo.transform, contenido, letra, Color.white, alto, FontStyle.Bold);
            texto.alignment = TextAnchor.MiddleCenter;
            Estirar(texto.gameObject, fondo.transform);
            return texto;
        }

        void Empezar()
        {
            vistas.Clear();
            tomando = true;
            finPaciencia = Time.unscaledTime + SegundosDePaciencia;
            boton.SetActive(false);
            estado.text = "No se muevan...";
        }

        async void Mirar(Func<IDetectorPersonas> crearDetector)
        {
            IDetectorPersonas detector = null;
            try
            {
                // Lo justo para que se vea el mensaje, por si el teléfono se para al abrir la cámara.
                await Awaitable.WaitForSecondsAsync(0.1f);
                if (this == null || cerrado)
                    return;
                var problema = vista == null ? "Falta usar el menú LightWars > Preparar escena." : await vista.AbrirPartidaAsync();
                if (this == null || cerrado)
                {
                    // Mientras se pedía el permiso se cerró esto, y quizá ya empezó la partida, que usa la misma cámara.
                    if (sala != null && sala.Sala is not { Jugando: true })
                        vista.Cerrar();
                    return;
                }
                if (problema != null)
                {
                    estado.text = problema;
                    return;
                }
                detector = crearDetector();
                while (this != null && !cerrado)
                {
                    await MirarUnaVezAsync(detector);
                    await Awaitable.NextFrameAsync();
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null && !cerrado)
                    estado.text = "No se pudo usar la cámara. Que lo registre otro teléfono.";
            }
            finally
            {
                detector?.Dispose();
            }
        }

        async Task MirarUnaVezAsync(IDetectorPersonas detector)
        {
            var camara = vista.CamaraPartida;
            var usada = ampliacion;
            if (!camara.FotografiarCentro(imagen, usada))
            {
                estado.text = camara.Aviso == "" ? "Abriendo la cámara..." : camara.Aviso;
                return;
            }
            var persona = await detector.BuscarEnCentroAsync(imagen, MargenDePulso * usada);
            if (this == null || cerrado)
                return;
            ampliacion = BuscadorRival.SiguienteAmpliacion(usada, persona?.caja.size / DetectorPersonas.Lado);

            var firma = persona == null || !Fiable(persona.Value.caja, persona.Value.confianza, usada)
                ? null : FirmaRopa.Medir(imagen, persona.Value.caja, usada);
            // Al buscar se alterna entre cerca y lejos: no verlo una vez no quiere decir nada.
            vecesSinVer = firma == null ? vecesSinVer + 1 : 0;
            if (firma == null && vecesSinVer < 3)
                return;
            mira.color = firma == null ? SinNadie : Conectado;
            if (!tomando)
            {
                boton.SetActive(firma != null);
                estado.text = firma == null ? "No veo a nadie en el centro." : "Lo veo. Comprueba que sea quien dice arriba.";
                return;
            }
            if (firma == null)
            {
                estado.text = $"Apunta otra vez a {jugador.gamertag}.";
                return;
            }
            if (!firma.ConPantalon && Time.unscaledTime < finPaciencia)
            {
                estado.text = "Aléjate un poco: que se vea de pies a cabeza.";
                return;
            }
            if (vistas.Count > 0 && firma.Distancia(vistas[0]) > OtraPersona)
                vistas.Clear();
            vistas.Add(firma);
            estado.text = $"No se muevan... {vistas.Count} de {Vistas}";
            if (vistas.Count >= Vistas)
                await GuardarAsync();
        }

        static bool Fiable(Rect caja, float confianza, float ampliacion)
        {
            var tamano = Mathf.Max(caja.width, caja.height) / DetectorPersonas.Lado;
            return confianza >= ConfianzaMinima
                && tamano <= (ampliacion < AmpliacionDeCerca ? TamanoDeCerca : LectorYolox.TamanoFiable);
        }

        async Task GuardarAsync()
        {
            estado.text = "Guardando...";
            try
            {
                await sala.RegistrarRopaAsync(jugador.id, FirmaRopa.Promediar(vistas).Codificar());
                if (this != null)
                    Cerrar($"Listo: el juego ya reconoce a {jugador.gamertag}.");
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning("Registro: " + e.Message);
                if (this == null || cerrado)
                    return;
                tomando = false;
                estado.text = e.MensajeJugador;
                // Que dé tiempo a leerlo.
                await Awaitable.WaitForSecondsAsync(2.5f);
            }
        }

        // La sala se cerró, empezó la partida o ese jugador se fue.
        void Revisar()
        {
            if (sala.Sala is null or { Jugando: true } || sala.Sala.Buscar(jugador.id) == null)
                Cerrar("");
        }

        void Cerrar(string mensaje)
        {
            if (cerrado)
                return;
            cerrado = true;
            sala.AlCambiar -= Revisar;
            Destroy(gameObject);
            try
            {
                if (vista != null)
                    vista.Cerrar();
            }
            finally
            {
                alCerrar(mensaje);
            }
        }

        void OnDestroy()
        {
            cerrado = true;
            if (sala != null)
                sala.AlCambiar -= Revisar;
        }
    }
}
