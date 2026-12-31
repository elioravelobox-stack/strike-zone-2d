using System;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Mapas;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>
    /// Tarjetas grandes para elegir dónde se juega: uno de los mapas o, si se ofrece, el modo real con la cámara. Al crear una sala
    /// pregunta además si van todos contra todos o por escuadras.
    /// </summary>
    public sealed class PantallaModo : MonoBehaviour
    {
        const int TarjetasPorFila = 3;
        const string PrefEscuadras = "lightwars_por_escuadras";

        ConstructorUI ui;
        GameObject panel;
        Transform tarjetas;
        Transform modos;
        Text titulo;
        Text aviso;

        /// <summary>Lo último que se eligió, que se recuerda para la próxima sala.</summary>
        public bool PorEscuadras
        {
            get => PlayerPrefs.GetInt(PrefEscuadras, 0) == 1;
            private set => PlayerPrefs.SetInt(PrefEscuadras, value ? 1 : 0);
        }

        public void Construir(Transform lienzo)
        {
            panel = new GameObject("Modo", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "sala");
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));

            var raiz = Contenedor(panel.transform, "Raiz", vertical: true);
            AjustarAZonaSegura(Estirar(raiz, panel.transform));
            var grupo = raiz.GetComponent<VerticalLayoutGroup>();
            grupo.padding = new RectOffset(50, 50, 40, 40);
            grupo.spacing = 20;
            titulo = ui.Texto(raiz.transform, "", 60, Color.white, 80, FontStyle.Bold);
            modos = Contenedor(raiz.transform, "Modos", vertical: false, alto: 100).transform;
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 44);
            var filas = Contenedor(raiz.transform, "Tarjetas", vertical: true);
            filas.GetComponent<LayoutElement>().flexibleHeight = 1;
            var repartidas = filas.GetComponent<VerticalLayoutGroup>();
            (repartidas.spacing, repartidas.childForceExpandHeight) = (22, true);
            tarjetas = filas.transform;
            var pie = Contenedor(raiz.transform, "Pie", vertical: false, alto: 110);
            ui.Boton(pie.transform, "Cancelar", Secundario, Cerrar, ancho: 420);
            panel.SetActive(false);
        }

        /// <param name="enMapa">Lo que hace la tarjeta de cada mapa.</param>
        /// <param name="enModoReal">Lo que hace la tarjeta del modo real, con la cámara. Null para no ofrecerla.</param>
        /// <param name="conModo">Pregunta también si se juega por escuadras: queda en <see cref="PorEscuadras"/>.</param>
        public Task AbrirAsync(string titulo, Func<DatosMapa, Task> enMapa, string textoModoReal = null, Func<Task> enModoReal = null,
            bool conModo = false)
        {
            this.titulo.text = titulo;
            aviso.text = "";
            modos.gameObject.SetActive(conModo);
            if (conModo)
                PintarModos();
            foreach (Transform hijo in tarjetas)
                Destroy(hijo.gameObject);
            var sitios = CatalogoMapas.Todos.Select(m => (m.Nombre, m.Descripcion, foto: "mapa_" + m.Clave, accion: (Func<Task>)(() => enMapa(m)))).ToList();
            if (enModoReal != null)
                sitios.Insert(0, (CatalogoMapas.ModoReal, textoModoReal, "lobby", enModoReal));
            // En dos filas parecidas, para que quepan todas sin tener que deslizar.
            var porFila = sitios.Count <= TarjetasPorFila ? sitios.Count : (sitios.Count + 1) / 2;
            Transform fila = null;
            for (var i = 0; i < sitios.Count; i++)
            {
                if (i % porFila == 0)
                {
                    var nueva = Contenedor(tarjetas, "Fila", vertical: false);
                    nueva.GetComponent<LayoutElement>().flexibleHeight = 1;
                    var grupo = nueva.GetComponent<HorizontalLayoutGroup>();
                    (grupo.spacing, grupo.childForceExpandHeight, grupo.childForceExpandWidth) = (22, true, true);
                    fila = nueva.transform;
                }
                Tarjeta(fila, sitios[i].Nombre, sitios[i].Descripcion, sitios[i].foto, sitios[i].accion);
            }
            panel.SetActive(true);
            return Task.CompletedTask;
        }

        void PintarModos() => ElegirModo(ui, modos, PorEscuadras, porEscuadras =>
        {
            PorEscuadras = porEscuadras;
            PintarModos();
            return Task.CompletedTask;
        }, 560f, 100f);

        /// <summary>Los dos modos, uno al lado del otro, con el que está puesto marcado.</summary>
        public static void ElegirModo(ConstructorUI ui, Transform padre, bool porEscuadras, Func<bool, Task> alElegir, float ancho, float alto)
        {
            foreach (Transform hijo in padre)
                Destroy(hijo.gameObject);
            ui.Boton(padre, "Todos contra todos", porEscuadras ? Secundario : Elegida, () => alElegir(false), ancho, alto);
            ui.Boton(padre, "Escuadras 5 contra 5", porEscuadras ? Elegida : Secundario, () => alElegir(true), ancho, alto);
        }

        Task Cerrar()
        {
            panel.SetActive(false);
            return Task.CompletedTask;
        }

        void Tarjeta(Transform fila, string nombre, string descripcion, string foto, Func<Task> accion)
        {
            var tarjeta = Contenedor(fila, nombre, vertical: true);
            var sitio = tarjeta.GetComponent<LayoutElement>();
            // Todas igual de anchas, digan lo que digan.
            (sitio.flexibleWidth, sitio.preferredWidth, sitio.minWidth) = (1f, 0f, 0f);
            var fondo = tarjeta.AddComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = ConstructorUI.Tarjeta;
            var grupo = tarjeta.GetComponent<VerticalLayoutGroup>();
            (grupo.padding, grupo.spacing) = (new RectOffset(12, 12, 12, 12), 8);

            var marco = new GameObject("Foto", typeof(RectTransform), typeof(RectMask2D), typeof(LayoutElement));
            marco.transform.SetParent(tarjeta.transform, false);
            marco.GetComponent<LayoutElement>().flexibleHeight = 1;
            var imagen = new GameObject("Imagen", typeof(RawImage), typeof(AspectRatioFitter)).GetComponent<RawImage>();
            Estirar(imagen.gameObject, marco.transform);
            imagen.texture = Resources.Load<Texture2D>("Fondos/" + foto);
            imagen.raycastTarget = false;
            var ajuste = imagen.GetComponent<AspectRatioFitter>();
            ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ajuste.aspectRatio = (float)imagen.texture.width / imagen.texture.height;

            var pie = Contenedor(tarjeta.transform, "Pie", vertical: false, alto: 106);
            pie.GetComponent<HorizontalLayoutGroup>().spacing = 12;
            var textos = Contenedor(pie.transform, "Textos", vertical: true, alto: 106);
            textos.GetComponent<LayoutElement>().flexibleWidth = 1;
            textos.GetComponent<VerticalLayoutGroup>().spacing = 0;
            var rotulo = ui.Texto(textos.transform, nombre, 36, Color.white, 44, FontStyle.Bold);
            (rotulo.resizeTextForBestFit, rotulo.resizeTextMinSize, rotulo.resizeTextMaxSize) = (true, 24, 36);
            var detalle = ui.Texto(textos.transform, descripcion, 24, Apagado, 62);
            (detalle.alignment, detalle.resizeTextForBestFit, detalle.resizeTextMinSize, detalle.resizeTextMaxSize) = (TextAnchor.UpperLeft, true, 18, 24);
            ui.Boton(pie.transform, "Elegir", Acento, async () =>
            {
                await accion();
                panel.SetActive(false);
            }, ancho: 170, alto: 84);
        }
    }
}
