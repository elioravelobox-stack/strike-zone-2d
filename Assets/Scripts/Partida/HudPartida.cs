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

        static readonly Color Oscuro = new(0.05f, 0.07f, 0.11f, 0.75f);

        readonly List<(RectTransform rect, float hasta)> avisos = new();
        ConstructorUI ui;
        RectTransform zona;
        Image golpe;
        Image barraVida;
        Text textoVida;
        Text textoVivos;
        Text cartel;
        Text verdugo;
        GameObject panelVida;
        string problema = "";
        long ultimaBaja;
        int vidaAnterior = 100;
        float finGolpe;

        public static HudPartida Crear(Func<Task> salir)
        {
            var hud = new GameObject("HudPartida", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(CanvasGroup)).AddComponent<HudPartida>();
            hud.Construir(salir);
            return hud;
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
                Avisar(string.IsNullOrEmpty(baja.asesino)
                    ? $"{baja.victima} abandonó"
                    : $"{baja.asesino} eliminó a {baja.victima}");
            }

            if (yo.vida < vidaAnterior)
                finGolpe = Time.time + SegundosDeGolpe;
            vidaAnterior = yo.vida;

            textoVivos.text = $"En pie: {sala.Vivos}";
            textoVida.text = $"Vida {yo.vida}";
            barraVida.rectTransform.anchorMax = new Vector2(yo.vida / 100f, 1f);
            barraVida.color = yo.vida > 30 ? ConstructorUI.Conectado : Color.red;

            if (!yo.Vivo)
                MostrarEspectador(sala, yo);
            else if (sinConexion)
                cartel.text = "Sin conexión. Reintentando...";
            else
                cartel.text = problema;
        }

        void MostrarEspectador(EstadoSala sala, JugadorSala yo)
        {
            panelVida.SetActive(false);
            verdugo.text = "Te eliminó " + sala.QuienElimino(yo);
            var vivos = Array.FindAll(sala.jugadores, j => j.Vivo);
            cartel.text = "Estás de espectador.\n\n"
                          + string.Join("\n", Array.ConvertAll(vivos, j => $"{j.gamertag}: {j.vida} de vida"));
        }

        void Avisar(string mensaje)
        {
            var fondo = Rectangulo("Aviso", new Vector2(0, 1), Vector2.zero, new Vector2(620, AltoDeAviso - 8), Oscuro);
            fondo.rectTransform.pivot = new Vector2(0, 1);
            Rellenar(fondo.transform, mensaje, 32, TextAnchor.MiddleLeft);
            avisos.Add((fondo.rectTransform, Time.time + SegundosDeAviso));
        }

        void Update()
        {
            // Con el teléfono de lado hay la mitad de alto para los mensajes.
            Colocar(cartel, EscalaLienzo.Horizontal ? 120f : 330f);
            Colocar(verdugo, EscalaLienzo.Horizontal ? 400f : 600f);

            var color = golpe.color;
            color.a = Mathf.Clamp01((finGolpe - Time.time) / SegundosDeGolpe) * 0.45f;
            golpe.color = color;

            // Los avisos viejos se quitan y los demás suben a ocupar su sitio.
            for (var i = avisos.Count - 1; i >= 0; i--)
            {
                if (Time.time < avisos[i].hasta)
                    continue;
                Destroy(avisos[i].rect.gameObject);
                avisos.RemoveAt(i);
            }
            for (var i = 0; i < avisos.Count; i++)
                avisos[i].rect.anchoredPosition = new Vector2(40, -190 - i * AltoDeAviso);
        }

        static void Colocar(Text texto, float altura) =>
            ((RectTransform)texto.transform.parent).anchoredPosition = new Vector2(0f, altura);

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

            var botones = ConstructorUI.Contenedor(zona, "Botones", vertical: false, alto: 100);
            var esquina = (RectTransform)botones.transform;
            esquina.anchorMin = esquina.anchorMax = esquina.pivot = new Vector2(0, 1);
            esquina.anchoredPosition = new Vector2(40, -60);
            esquina.sizeDelta = new Vector2(220, 100);
            ui.Boton(esquina, "Salir", ConstructorUI.Secundario, salir, ancho: 220, alto: 100);

            textoVivos = Rellenar(Rectangulo("EnPie", new Vector2(1, 1), new Vector2(-190, -240),
                new Vector2(300, 80), Oscuro).transform, "", 42, TextAnchor.MiddleCenter);

            var marco = Rectangulo("Vida", Vector2.zero, new Vector2(230, 90), new Vector2(380, 64), Oscuro);
            panelVida = marco.gameObject;
            barraVida = new GameObject("Barra", typeof(Image)).GetComponent<Image>();
            ConstructorUI.Estirar(barraVida.gameObject, marco.transform);
            barraVida.raycastTarget = false;
            textoVida = Rellenar(marco.transform, "", 36, TextAnchor.MiddleCenter);

            cartel = Rellenar(Rectangulo("Cartel", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(960, 420), Color.clear).transform, "", 44, TextAnchor.MiddleCenter);
            verdugo = Rellenar(Rectangulo("Verdugo", new Vector2(0.5f, 0.5f), Vector2.zero,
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
