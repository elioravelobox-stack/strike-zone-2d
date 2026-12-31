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
    /// Lo que se gana con logros, en una cuadrícula y con la figura al lado. Al tocar algo se ve puesto, también si aún falta ganarlo.
    /// </summary>
    public abstract class PantallaColeccion : MonoBehaviour
    {
        const float AnchoLista = 1130f;
        const float AltoTarjeta = 254f;
        const float Hueco = 16f;
        static readonly Color SinGanar = new(0.5f, 0.52f, 0.56f);

        ConstructorUI ui;
        GameObject panel;
        RectTransform lista;
        Transform tarjetas;
        Transform ficha;
        Text titulo;
        Text aviso;
        float anchoTarjeta;
        int porFila;
        // Cuántas tarjetas hay, y cuál es la de lo que lleva puesto.
        int cuantas, puesta;
        string visto;

        protected ControlProgreso Progreso { get; private set; }
        protected FiguraSoldado Figura { get; private set; }

        /// <summary>Ancho entre alto del hueco de la imagen de cada tarjeta.</summary>
        protected float Proporcion => (anchoTarjeta - 16f) / (AltoTarjeta - 16f);

        protected abstract string Titulo { get; }
        protected abstract string Aviso { get; }
        /// <summary>Clave de lo que lleva puesto.</summary>
        protected abstract string Puesto { get; }

        /// <summary>Pone las tarjetas, la figura y la ficha de lo que se está viendo.</summary>
        protected abstract void Pintar(string visto);

        protected void Dibujar(RawImage cara, Texture2D imagen)
        {
            cara.texture = imagen;
            // Entera, sin estirarla.
            var (suya, hueco) = ((float)imagen.width / imagen.height, Proporcion);
            cara.uvRect = hueco > suya ? new Rect((1f - hueco / suya) / 2f, 0f, hueco / suya, 1f) : new Rect(0f, (1f - suya / hueco) / 2f, 1f, suya / hueco);
        }

        protected void Montar(Transform lienzo, ControlProgreso progreso, ControlSala sala, string nombre, int porFila, float altoFigura, Vector2 lugarFigura)
        {
            Progreso = progreso;
            this.porFila = porFila;
            anchoTarjeta = (AnchoLista - Hueco * (porFila - 1)) / porFila;

            panel = new GameObject(nombre, typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "lobby");
            Figura = FiguraSoldado.Crear(panel.transform, altoFigura, lugarFigura);
            Figura.Rotular(24f);
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            raiz.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            raiz.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(50, 50, 30, 30);
            raiz = Contenedor(raiz.transform, "Columna", vertical: true);
            FijarAncho(raiz, AnchoLista);
            raiz.GetComponent<LayoutElement>().flexibleHeight = 1;
            raiz.GetComponent<VerticalLayoutGroup>().spacing = Hueco;
            titulo = ui.Texto(raiz.transform, "", 60, Color.white, 80, FontStyle.Bold);
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 44);

            // Si no caben todas a lo alto, se deslizan: el título, la ficha y el botón se quedan en su sitio.
            lista = (RectTransform)ListaDesplazable(raiz.transform);
            var cuadricula = new GameObject("Tarjetas", typeof(RectTransform), typeof(GridLayoutGroup));
            cuadricula.transform.SetParent(lista, false);
            var grupo = cuadricula.GetComponent<GridLayoutGroup>();
            grupo.cellSize = new Vector2(anchoTarjeta, AltoTarjeta);
            grupo.spacing = Vector2.one * Hueco;
            grupo.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grupo.constraintCount = porFila;
            tarjetas = cuadricula.transform;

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
            await Progreso.CargarAsync();
            visto = Puesto;
            aviso.text = Aviso;
            Pintar();
            panel.SetActive(true);
            // Se abre por donde está lo que lleva puesto, y asoma la fila de antes.
            lista.anchoredPosition = Vector2.up * Mathf.Max(0f, (puesta / porFila - 0.5f) * (AltoTarjeta + Hueco));
        }

        void Pintar()
        {
            foreach (Transform hijo in tarjetas)
                Destroy(hijo.gameObject);
            foreach (Transform hijo in ficha)
                Destroy(hijo.gameObject);
            titulo.text = Titulo;
            (cuantas, puesta) = (0, 0);
            Pintar(visto);
        }

        /// <param name="logro">Null si no hay que ganarlo.</param>
        /// <param name="dibujar">Pone la imagen de la tarjeta.</param>
        protected void Tarjeta(string clave, string nombre, Logro logro, Action<RawImage> dibujar)
        {
            if (clave == Puesto)
                puesta = cuantas;
            cuantas++;
            var tarjeta = new GameObject(nombre, typeof(Image), typeof(Button));
            tarjeta.transform.SetParent(tarjetas, false);
            var fondo = tarjeta.GetComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = clave == visto ? Acento : ConstructorUI.Tarjeta;
            tarjeta.GetComponent<Button>().onClick.AddListener(() =>
            {
                visto = clave;
                Pintar();
            });

            var imagen = new GameObject("Imagen", typeof(RawImage)).GetComponent<RawImage>();
            var marco = Estirar(imagen.gameObject, tarjeta.transform);
            marco.offsetMin = Vector2.one * 8f;
            marco.offsetMax = Vector2.one * -8f;
            imagen.raycastTarget = false;
            dibujar(imagen);

            var falta = logro is { ganada: false };
            if (falta)
                imagen.color *= SinGanar;
            var texto = ui.Texto(tarjeta.transform, nombre, 32, Color.white, 44, FontStyle.Bold);
            texto.alignment = TextAnchor.LowerCenter;
            (texto.resizeTextForBestFit, texto.resizeTextMinSize, texto.resizeTextMaxSize) = (true, 18, 32);
            var hueco = Estirar(texto.gameObject, tarjeta.transform);
            hueco.offsetMin = new Vector2(10f, falta ? 24f : 12f);
            hueco.offsetMax = new Vector2(-10f, 0f);
            if (falta)
                Barra(tarjeta.transform, (float)logro.llevas / logro.meta);
            else if (clave == Puesto)
                Marca(tarjeta.transform, 52f, 30f);
        }

        /// <summary>Qué es lo que se está viendo, y el botón para ponérselo.</summary>
        protected void Ficha(string nombre, string historia, Logro logro, string yaPuesto, Func<Task> usar)
        {
            if (logro is { ganada: false })
                ui.Fila(ficha, $"{logro.Descripcion}: {logro.llevas} de {logro.meta}", historia, Apagado);
            else if (visto == Puesto)
                ui.Fila(ficha, yaPuesto, historia, Conectado);
            else
                ui.Fila(ficha, nombre, historia, Apagado, ("Usar", Acento, usar));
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
