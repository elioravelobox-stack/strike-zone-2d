using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.Partida
{
    /// <summary>Vida, jugadores en pie, avisos de quién eliminó a quién y modo espectador.</summary>
    public sealed class HudPartida : MonoBehaviour
    {
        const float SegundosDeAviso = 4f;
        const float SegundosDeGolpe = 0.4f;
        const float AltoDeAviso = 66f;
        const float AnchoDeAviso = 620f;
        const float SegundosDeCaida = 2.5f;

        static readonly Color Oscuro = new(0.03f, 0.04f, 0.05f, 0.38f);
        static readonly Color AzulChaleco = new(0.36f, 0.68f, 1f);

        readonly List<(RectTransform rect, float hasta)> avisos = new();
        ConstructorUI ui;
        RectTransform zona;
        Image golpe;
        Image barraVida;
        Image barraChaleco;
        GameObject marcoChaleco;
        Text textoVida;
        Text textoVivos;
        Text textoHablan;
        Text cartel;
        Text verdugo;
        GameObject panelVida;
        Image[] corazones = Array.Empty<Image>();
        float finCaida;
        bool enMapa;
        string problema = "";
        long ultimaBaja;
        int vidaAnterior = 100;
        int blindajeAnterior;
        int vidasAnteriores;
        int caidasVistas;
        float finCartel;
        float finGolpe;
        // Por debajo del botón de salir.
        float altoDeAvisos = 190f;

        /// <param name="enMapa">Con tres vidas y la palanca ocupando la esquina de la izquierda.</param>
        public static HudPartida Crear(Func<Task> salir, bool enMapa = false)
        {
            var hud = new GameObject("HudPartida", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(CanvasGroup)).AddComponent<HudPartida>();
            hud.enMapa = enMapa;
            hud.Construir(salir);
            return hud;
        }

        /// <summary>Plano pequeño con dónde está cada uno. Null si el jugador lo quitó en Ajustes.</summary>
        public Mapas.MiniMapa PonerPlano(Mapas.JugadorMapa jugador, Color color)
        {
            var sitio = Mandos.Uno("mapa");
            if (sitio == null)
                return null;
            // Los avisos salen arriba a la izquierda: si el plano está ahí, por debajo de él.
            if (sitio is { derecha: false, arriba: true } && sitio.x - sitio.tamano / 2f < AnchoDeAviso)
                altoDeAvisos = Mathf.Max(altoDeAvisos, sitio.y + sitio.tamano / 2f + 15f);
            return Mapas.MiniMapa.Crear(zona, sitio, jugador, color);
        }

        /// <summary>Los nombres de los compañeros de escuadra, sobre sus cabezas.</summary>
        public Mapas.NombresEscuadra PonerNombres(Mapas.JugadorMapa jugador) => Mapas.NombresEscuadra.Crear(zona, jugador);

        /// <summary>Quien practica no tiene vidas que contar: vuelve a aparecer siempre.</summary>
        public void MostrarPractica()
        {
            foreach (var corazon in corazones)
                corazon.gameObject.SetActive(false);
            cartel.text = "Todos contra todos\nPalanca hasta arriba: correr  ·  Corriendo y AGACHAR: deslizarse\nMantén AGACHAR: tumbarse  ·  Mantén GRANADA, apunta y suelta";
            finCartel = Time.time + 9f;
        }

        /// <summary>En la práctica: la vida que le queda y las veces que ha caído.</summary>
        public void MostrarVida(int vida, int caidas)
        {
            textoVivos.text = $"Caídas: {caidas}";
            PintarVida(vida, caidas > caidasVistas);
            caidasVistas = caidas;
        }

        /// <summary>Lo que aún aguanta el chaleco, en azul bajo la vida. Con 0 de máximo no sale.</summary>
        public void MostrarBlindaje(int queda, int maximo)
        {
            if (marcoChaleco == null)
                return;
            if (queda < blindajeAnterior)
                finGolpe = Time.time + SegundosDeGolpe;
            blindajeAnterior = queda;
            marcoChaleco.SetActive(maximo > 0);
            barraChaleco.rectTransform.anchorMax = new Vector2(maximo > 0 ? (float)queda / maximo : 0f, 1f);
        }

        void PintarVida(int vida, bool cayo)
        {
            if (vida < vidaAnterior || cayo)
                finGolpe = Time.time + SegundosDeGolpe;
            vidaAnterior = vida;
            textoVida.text = $"Vida {vida}";
            barraVida.rectTransform.anchorMax = new Vector2(vida / 100f, 1f);
            barraVida.color = vida > 30 ? ConstructorUI.Conectado : Color.red;
        }

        /// <summary>Lo acaban de eliminar, pero le quedan vidas.</summary>
        public void AvisarCaida(string quien, string cuantas)
        {
            verdugo.text = quien;
            cartel.text = cuantas;
            finCaida = Time.time + SegundosDeCaida;
        }

        /// <summary>Deja fijo un mensaje que impide disparar, como la falta de permiso de cámara.</summary>
        public void MostrarProblema(string mensaje) => cartel.text = problema = mensaje;

        public void Mostrar(EstadoSala sala, JugadorSala yo, bool sinConexion)
        {
            foreach (var baja in sala.bajas)
            {
                if (baja.id <= ultimaBaja)
                    continue;
                ultimaBaja = baja.id;
                string Nombre(string gamertag) => Escuadra.Pintar(gamertag, Array.Find(sala.jugadores, j => j.gamertag == gamertag));
                Avisar(string.IsNullOrEmpty(baja.asesino)
                    ? $"{baja.victima} abandonó"
                    : $"{Nombre(baja.asesino)} eliminó a {Nombre(baja.victima)}");
            }

            PintarVida(yo.vida, yo.vidas < vidasAnteriores);
            MostrarBlindaje(yo.blindaje, string.IsNullOrEmpty(yo.chaleco) ? 0 : Combate.CatalogoChalecos.Buscar(yo.chaleco).Blindaje);
            vidasAnteriores = yo.vidas;
            for (var i = 0; i < corazones.Length; i++)
                corazones[i].color = i < yo.vidas ? new Color(1f, 0.25f, 0.22f) : new Color(0f, 0f, 0f, 0.5f);

            textoVivos.text = sala.PorEscuadras ? EnPie(sala) : $"En pie: {sala.Vivos}";

            if (!yo.Vivo)
                MostrarEspectador(sala, yo);
            else if (Time.time < finCaida)
                return;
            else if (sinConexion)
                cartel.text = "Sin conexión. Reintentando...";
            else
                cartel.text = problema;
        }

        // Cuántos quedan de cada escuadra: la azul, a la izquierda.
        static string EnPie(EstadoSala sala) => string.Join("  -  ", Array.ConvertAll(Escuadra.Todas, e =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(e.Color)}>{Array.FindAll(sala.DeEscuadra(e.Clave), j => j.Vivo).Length}</color>"));

        void MostrarEspectador(EstadoSala sala, JugadorSala yo)
        {
            panelVida.SetActive(false);
            verdugo.text = "Te eliminó " + sala.QuienElimino(yo);
            var vivos = Array.FindAll(sala.jugadores, j => j.Vivo);
            cartel.text = "Estás de espectador.\n\n" + (sala.PorEscuadras ? "Tu escuadra sigue jugando."
                          : string.Join("\n", Array.ConvertAll(vivos, j => enMapa
                              ? $"{j.gamertag}: " + (j.vidas == 1 ? "1 vida" : $"{j.vidas} vidas") : $"{j.gamertag}: {j.vida} de vida")));
        }

        /// <summary>Renglón en la lista de arriba a la izquierda, que se borra solo.</summary>
        public void Avisar(string mensaje)
        {
            var fondo = Rectangulo("Aviso", new Vector2(0, 1), Vector2.zero, new Vector2(AnchoDeAviso, AltoDeAviso - 8), Oscuro);
            fondo.rectTransform.pivot = new Vector2(0, 1);
            Rellenar(fondo.transform, mensaje, 32, TextAnchor.MiddleLeft).supportRichText = true;
            avisos.Add((fondo.rectTransform, Time.time + SegundosDeAviso));
        }

        void Update()
        {
            var color = golpe.color;
            color.a = Mathf.Clamp01((finGolpe - Time.time) / SegundosDeGolpe) * 0.45f;
            golpe.color = color;

            if (finCaida > 0f && Time.time >= finCaida)
            {
                finCaida = 0f;
                // El de la última caída se queda: ya no vuelve.
                if (panelVida.activeSelf)
                    verdugo.text = cartel.text = "";
            }
            if (finCartel > 0f && Time.time >= finCartel)
            {
                finCartel = 0f;
                cartel.text = "";
            }

            // Los avisos viejos se quitan y los demás suben a ocupar su sitio.
            for (var i = avisos.Count - 1; i >= 0; i--)
            {
                if (Time.time < avisos[i].hasta)
                    continue;
                Destroy(avisos[i].rect.gameObject);
                avisos.RemoveAt(i);
            }
            for (var i = 0; i < avisos.Count; i++)
                avisos[i].rect.anchoredPosition = new Vector2(40, -altoDeAvisos - i * AltoDeAviso);
            if (textoHablan != null && Voz.ControlVoz.Actual != null)
                textoHablan.text = string.Join("  ·  ", System.Linq.Enumerable.Select(Voz.ControlVoz.Actual.Hablan(), j => Escuadra.Pintar(j.gamertag, j)));
        }

        // Hablar, no oír a nadie y, arriba en el centro, quién está hablando.
        void PonerVoz()
        {
            Image Boton(string clave)
            {
                var sitio = Mandos.Uno(clave);
                if (sitio == null)
                    return null;
                var tipo = Mandos.Tipo(clave);
                var boton = BotonRedondo.Crear(zona, tipo.Rotulo, tipo.Icono, sitio.tamano);
                sitio.Colocar(boton.rectTransform);
                return boton;
            }
            Voz.BotonesVoz.Poner(gameObject, Boton("microfono"), Boton("altavoz"), Avisar);
            textoHablan = Rellenar(Rectangulo("Hablan", new Vector2(0.5f, 1f), new Vector2(0, -104), new Vector2(900, 50), Color.clear).transform, "", 32, TextAnchor.MiddleCenter);
            textoHablan.supportRichText = true;
            textoHablan.color = ConstructorUI.Conectado;
        }

        void Construir(Func<Task> salir)
        {
            GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            gameObject.AddComponent<EscalaLienzo>();
            ui = new ConstructorUI(new EjecutorUI(GetComponent<CanvasGroup>(), mensaje => cartel.text = mensaje));

            golpe = new GameObject("Golpe", typeof(Image)).GetComponent<Image>();
            ConstructorUI.Estirar(golpe.gameObject, transform);
            golpe.color = new Color(0.8f, 0f, 0f, 0f);
            golpe.raycastTarget = false;

            zona = ConstructorUI.Estirar(new GameObject("Zona", typeof(RectTransform)), transform);
            ConstructorUI.AjustarAZonaSegura(zona);

            ui.BotonDeSalida(zona, "Salir", salir);

            // Al lado de las bajas de HudCombate.
            textoVivos = Rellenar(Rectangulo("EnPie", new Vector2(0.5f, 1f), new Vector2(126, -44),
                new Vector2(240, 60), Oscuro).transform, "", 38, TextAnchor.MiddleCenter);
            textoVivos.supportRichText = true;

            var marco = enMapa
                ? Rectangulo("Vida", new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(420, 48), Oscuro)
                : Rectangulo("Vida", Vector2.zero, new Vector2(230, 90), new Vector2(380, 64), Oscuro);
            panelVida = marco.gameObject;
            barraVida = new GameObject("Barra", typeof(Image)).GetComponent<Image>();
            ConstructorUI.Estirar(barraVida.gameObject, marco.transform);
            barraVida.raycastTarget = false;
            textoVida = Rellenar(marco.transform, "", enMapa ? 30 : 36, TextAnchor.MiddleCenter);
            if (enMapa)
            {
                // Una raya azul debajo de la vida, con su escudo.
                var chaleco = Rectangulo("Chaleco", new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(420f, 16f), Oscuro);
                marcoChaleco = chaleco.gameObject;
                chaleco.transform.SetParent(marco.transform, true);
                barraChaleco = new GameObject("Barra", typeof(Image)).GetComponent<Image>();
                ConstructorUI.Estirar(barraChaleco.gameObject, chaleco.transform);
                (barraChaleco.color, barraChaleco.raycastTarget) = (AzulChaleco, false);
                var escudo = new GameObject("Escudo", typeof(Image)).GetComponent<Image>();
                escudo.rectTransform.SetParent(chaleco.transform, false);
                (escudo.rectTransform.sizeDelta, escudo.rectTransform.anchoredPosition) = (Vector2.one * 46f, new Vector2(-240f, 10f));
                (escudo.sprite, escudo.color, escudo.raycastTarget) = (Imagenes.Buscar("Iconos/escudo"), AzulChaleco, false);
                marcoChaleco.SetActive(false);

                corazones = new Image[Mapas.PartidaMapa.VidasAlEmpezar];
                for (var i = 0; i < corazones.Length; i++)
                {
                    var corazon = corazones[i] = new GameObject("Corazon", typeof(Image)).GetComponent<Image>();
                    corazon.rectTransform.SetParent(marco.transform, false);
                    corazon.rectTransform.sizeDelta = Vector2.one * 52f;
                    corazon.rectTransform.anchoredPosition = new Vector2((i - (corazones.Length - 1) / 2f) * 62f, 58f);
                    corazon.sprite = Imagenes.Buscar("Iconos/corazon");
                    corazon.raycastTarget = false;
                }
            }

            if (enMapa)
                PonerVoz();

            cartel = Rellenar(Rectangulo("Cartel", new Vector2(0.5f, 0.5f), new Vector2(0, 120),
                new Vector2(1500, 420), Color.clear).transform, "", 44, TextAnchor.MiddleCenter);
            verdugo = Rellenar(Rectangulo("Verdugo", new Vector2(0.5f, 0.5f), new Vector2(0, 400),
                new Vector2(1000, 110), Color.clear).transform, "", 68, TextAnchor.MiddleCenter);
            verdugo.color = new Color(1f, 0.3f, 0.25f);
        }

        Image Rectangulo(string nombre, Vector2 ancla, Vector2 posicion, Vector2 tamano, Color color)
        {
            var imagen = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            var rect = imagen.rectTransform;
            rect.SetParent(zona, false);
            rect.anchorMin = rect.anchorMax = ancla;
            rect.anchoredPosition = posicion;
            rect.sizeDelta = tamano;
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen;
        }

        Text Rellenar(Transform padre, string contenido, int tamano, TextAnchor alineacion)
        {
            var texto = ui.Texto(padre, contenido, tamano, Color.white, 0, FontStyle.Bold);
            var rect = ConstructorUI.Estirar(texto.gameObject, padre);
            rect.offsetMin = new Vector2(16, 0);
            rect.offsetMax = new Vector2(-16, 0);
            texto.alignment = alineacion;
            return texto;
        }
    }
}
