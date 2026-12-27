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
    /// <summary>
    /// Retratos de todos los personajes. Al tocar uno se ve de cuerpo entero, también si aún falta ganarlo.
    /// </summary>
    public sealed class PantallaPersonajes : MonoBehaviour
    {
        const float AnchoLista = 1000f;
        const int PorFila = 4;
        const float Hueco = 16f;
        static readonly Vector2 Retrato = new((AnchoLista - Hueco * (PorFila - 1)) / PorFila, 254f);
        static readonly Color SinGanar = new(0.5f, 0.52f, 0.56f);

        ControlProgreso progreso;
        ConstructorUI ui;
        GameObject panel;
        Transform retratos;
        Transform ficha;
        FiguraSoldado figura;
        Text aviso;
        string visto;

        public void Construir(Transform lienzo, ControlProgreso progreso, ControlSala sala)
        {
            this.progreso = progreso;

            panel = new GameObject("Personajes", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "lobby");
            // De cuerpo entero, con sitio encima para cuernos y tentáculos.
            figura = FiguraSoldado.Crear(panel.transform, 890f, new Vector2(560f, 30f));
            figura.Rotular(24f);
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            raiz.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            raiz.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(50, 50, 30, 30);
            raiz = Contenedor(raiz.transform, "Columna", vertical: true);
            FijarAncho(raiz, AnchoLista);
            raiz.GetComponent<LayoutElement>().flexibleHeight = 1;
            raiz.GetComponent<VerticalLayoutGroup>().spacing = Hueco;
            ui.Texto(raiz.transform, "Personajes", 60, Color.white, 80, FontStyle.Bold);
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 44);

            var cuadricula = new GameObject("Retratos", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
            cuadricula.transform.SetParent(raiz.transform, false);
            cuadricula.GetComponent<LayoutElement>().flexibleHeight = 1;
            var grupo = cuadricula.GetComponent<GridLayoutGroup>();
            grupo.cellSize = Retrato;
            grupo.spacing = Vector2.one * Hueco;
            grupo.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grupo.constraintCount = PorFila;
            retratos = cuadricula.transform;

            ficha = Contenedor(raiz.transform, "Ficha", vertical: true, alto: 130).transform;
            ui.Boton(raiz.transform, "Listo", Acento, () =>
            {
                panel.SetActive(false);
                return Task.CompletedTask;
            }, alto: 100);
            panel.SetActive(false);

            progreso.AlCambiar += Pintar;
            sala.AlCambiar += () =>
            {
                if (sala.Sala is { Jugando: true })
                    panel.SetActive(false);
            };
        }

        public async Task AbrirAsync()
        {
            await progreso.CargarAsync();
            visto = progreso.Personaje.Clave;
            aviso.text = progreso.Personajes.Length == 0
                ? "Falta ejecutar 04_personajes.sql en Supabase." : "Toca uno para verlo. Se ganan con logros.";
            Pintar();
            panel.SetActive(true);
        }

        void Pintar()
        {
            foreach (Transform hijo in retratos)
                Destroy(hijo.gameObject);
            foreach (Transform hijo in ficha)
                Destroy(hijo.gameObject);
            foreach (var logro in progreso.Personajes)
                CrearRetrato(logro, CatalogoPersonajes.Buscar(logro.clave));

            var elegido = CatalogoPersonajes.Buscar(visto);
            figura.Vestir(elegido, progreso.Arma, null);
            var suyo = Array.Find(progreso.Personajes, l => l.clave == elegido.Clave);
            if (suyo == null)
                return;
            if (!suyo.ganada)
                ui.Fila(ficha, $"{suyo.Descripcion}: {suyo.llevas} de {suyo.meta}", elegido.Historia, Apagado);
            else if (elegido == progreso.Personaje)
                ui.Fila(ficha, "Es tu personaje", elegido.Historia, Conectado);
            else
                ui.Fila(ficha, elegido.Nombre, elegido.Historia, Apagado,
                    ("Usar", Acento, () => progreso.ElegirPersonajeAsync(elegido.Clave)));
        }

        void CrearRetrato(Logro logro, DatosPersonaje personaje)
        {
            var tarjeta = new GameObject(personaje.Nombre, typeof(Image), typeof(Button));
            tarjeta.transform.SetParent(retratos, false);
            var fondo = tarjeta.GetComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = personaje.Clave == visto ? Acento : Tarjeta;
            tarjeta.GetComponent<Button>().onClick.AddListener(() =>
            {
                visto = personaje.Clave;
                Pintar();
            });

            var cara = new GameObject("Cara", typeof(RawImage)).GetComponent<RawImage>();
            var marco = Estirar(cara.gameObject, tarjeta.transform);
            marco.offsetMin = Vector2.one * 8f;
            marco.offsetMax = Vector2.one * -8f;
            FiguraSoldado.Retratar(cara, personaje, (Retrato.x - 16f) / (Retrato.y - 16f));
            cara.color = logro.ganada ? Color.white : SinGanar;
            cara.raycastTarget = false;

            var nombre = ui.Texto(tarjeta.transform, personaje.Nombre, 32, Color.white, 44, FontStyle.Bold);
            nombre.alignment = TextAnchor.LowerCenter;
            Estirar(nombre.gameObject, tarjeta.transform).offsetMin = new Vector2(0f, logro.ganada ? 12f : 24f);
            if (!logro.ganada)
                Barra(tarjeta.transform, (float)logro.llevas / logro.meta);
            else if (personaje == progreso.Personaje)
                Marca(tarjeta.transform, 52f, 30f);
        }

        // Cuánto falta para ganarlo.
        static void Barra(Transform tarjeta, float parte)
        {
            foreach (var (nombre, color, hasta) in new[] { ("Falta", new Color(0f, 0f, 0f, 0.7f), 1f), ("Lleva", Acento, parte) })
            {
                var barra = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
                barra.transform.SetParent(tarjeta, false);
                barra.color = color;
                barra.raycastTarget = false;
                barra.rectTransform.anchorMin = new Vector2(0.08f, 0.05f);
                barra.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.08f, 0.92f, hasta), 0.085f);
                barra.rectTransform.offsetMin = barra.rectTransform.offsetMax = Vector2.zero;
            }
        }
    }
}
