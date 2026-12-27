using System;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Lista de armas: qué falta para ganar cada una y cuál llevar. También avisa de las nuevas.</summary>
    public sealed class PantallaArmas : MonoBehaviour
    {
        const float SegundosDePremio = 5f;
        const float AnchoLista = 1000f;

        ControlArmas armas;
        ConstructorUI ui;
        GameObject panel;
        Transform contenido;
        FiguraSoldado figura;
        Text aviso;
        GameObject cartelPremio;
        Text textoPremio;
        float finPremio;

        public void Construir(Transform lienzo, ControlArmas armas, ControlSala sala)
        {
            this.armas = armas;

            panel = new GameObject("Armas", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "lobby");
            figura = FiguraSoldado.Crear(panel.transform, 1340f, new Vector2(480f, -420f));
            figura.Rotular(36f);
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            raiz.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            raiz.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(50, 50, 40, 40);
            raiz = Contenedor(raiz.transform, "Columna", vertical: true);
            FijarAncho(raiz, AnchoLista);
            raiz.GetComponent<LayoutElement>().flexibleHeight = 1;
            ui.Texto(raiz.transform, "Armas", 60, Color.white, 90, FontStyle.Bold);
            ui.Texto(raiz.transform, "Cada arma trae su operador. Cumple logros para ganarlos.", 34, Color.white, 60);
            contenido = ListaDesplazable(raiz.transform);
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 90);
            ui.Boton(raiz.transform, "Listo", Acento, () =>
            {
                panel.SetActive(false);
                return Task.CompletedTask;
            });
            panel.SetActive(false);
            CrearPremio();

            armas.AlCambiar += Pintar;
            armas.AlGanar += Premiar;
            sala.AlCambiar += () =>
            {
                if (sala.Sala is { Jugando: true })
                    panel.SetActive(false);
            };
        }

        public async Task AbrirAsync()
        {
            await armas.CargarAsync();
            Pintar();
            aviso.text = armas.Logros.Length == 0 ? "Falta ejecutar 03_armas_y_logros.sql en Supabase." : "";
            panel.SetActive(true);
        }

        void Pintar()
        {
            foreach (Transform hijo in contenido)
                Destroy(hijo.gameObject);
            figura.Vestir(armas.Equipada.Clave, null);
            foreach (var logro in armas.Logros)
                Fila(logro, CatalogoArmas.Buscar(logro.clave));
        }

        void Fila(LogroArma logro, DatosArma arma)
        {
            var nombre = $"{arma.Nombre} · {arma.Operador}";
            var datos = $"{arma.Cargador} balas · Daño {arma.Dano}";
            if (!logro.ganada)
                ui.Fila(contenido, nombre, $"{logro.Descripcion}: {logro.llevas} de {logro.meta}", Apagado);
            else if (arma == armas.Equipada)
                ui.Fila(contenido, nombre, datos + " · Equipada", Conectado);
            else
                ui.Fila(contenido, nombre, datos, Apagado,
                    ("Usar", Acento, () => armas.EquiparAsync(arma.Clave)));
        }

        // --- Aviso de arma nueva ------------------------------------------------

        void Premiar(DatosArma arma)
        {
            // Si se ganan dos a la vez, caben en el mismo aviso.
            var varias = cartelPremio.activeSelf ? textoPremio.text + "\n" : "";
            textoPremio.text = varias + $"¡Nuevo operador: {arma.Operador} ({arma.Nombre})!";
            cartelPremio.SetActive(true);
            finPremio = Time.unscaledTime + SegundosDePremio;
        }

        void Update()
        {
            if (cartelPremio.activeSelf && Time.unscaledTime >= finPremio)
                cartelPremio.SetActive(false);
        }

        // Va en su propio lienzo para verse también encima de la cámara.
        void CrearPremio()
        {
            cartelPremio = new GameObject("Premio", typeof(Canvas), typeof(CanvasScaler));
            cartelPremio.transform.SetParent(transform, false);
            var lienzo = cartelPremio.GetComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 100;
            cartelPremio.AddComponent<EscalaLienzo>();

            var fondo = new GameObject("Fondo", typeof(Image)).GetComponent<Image>();
            fondo.transform.SetParent(cartelPremio.transform, false);
            fondo.color = new Color(0.75f, 0.5f, 0.05f, 0.95f);
            fondo.raycastTarget = false;
            var rect = fondo.rectTransform;
            // En la mitad de abajo, para no tapar el resultado ni la mira.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.32f);
            rect.sizeDelta = new Vector2(900f, 190f);

            textoPremio = ui.Texto(fondo.transform, "", 48, Color.white, 190, FontStyle.Bold);
            textoPremio.alignment = TextAnchor.MiddleCenter;
            Estirar(textoPremio.gameObject, fondo.transform);
            cartelPremio.SetActive(false);
        }
    }
}
