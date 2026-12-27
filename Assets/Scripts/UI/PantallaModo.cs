using System;
using System.Threading.Tasks;
using LightWars.Mapas;
using UnityEngine;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>Tarjetas grandes para elegir dónde se juega: uno de los mapas o, si se ofrece, el modo real con la cámara.</summary>
    public sealed class PantallaModo : MonoBehaviour
    {
        const float AnchoTarjeta = 560f;

        ConstructorUI ui;
        GameObject panel;
        Transform tarjetas;
        Text titulo;
        Text aviso;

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
            aviso = ui.Texto(raiz.transform, "", 34, new Color(1f, 0.8f, 0.4f), 44);
            var fila = Contenedor(raiz.transform, "Tarjetas", vertical: false);
            fila.GetComponent<LayoutElement>().flexibleHeight = 1;
            var centrado = fila.GetComponent<HorizontalLayoutGroup>();
            (centrado.spacing, centrado.childAlignment, centrado.childForceExpandHeight) = (36, TextAnchor.MiddleCenter, true);
            tarjetas = fila.transform;
            var pie = Contenedor(raiz.transform, "Pie", vertical: false, alto: 110);
            ui.Boton(pie.transform, "Cancelar", Secundario, Cerrar, ancho: 420);
            panel.SetActive(false);
        }

        /// <param name="enMapa">Lo que hace la tarjeta de cada mapa.</param>
        /// <param name="enModoReal">Lo que hace la tarjeta del modo real, con la cámara. Null para no ofrecerla.</param>
        public Task AbrirAsync(string titulo, Func<DatosMapa, Task> enMapa, string textoModoReal = null, Func<Task> enModoReal = null)
        {
            this.titulo.text = titulo;
            aviso.text = "";
            foreach (Transform hijo in tarjetas)
                Destroy(hijo.gameObject);
            if (enModoReal != null)
                Tarjeta(CatalogoMapas.ModoReal, textoModoReal, "lobby", enModoReal);
            foreach (var mapa in CatalogoMapas.Todos)
                Tarjeta(mapa.Nombre, mapa.Descripcion, "mapa_" + mapa.Clave, () => enMapa(mapa));
            panel.SetActive(true);
            return Task.CompletedTask;
        }

        Task Cerrar()
        {
            panel.SetActive(false);
            return Task.CompletedTask;
        }

        void Tarjeta(string nombre, string descripcion, string foto, Func<Task> accion)
        {
            var tarjeta = Contenedor(tarjetas, nombre, vertical: true);
            FijarAncho(tarjeta, AnchoTarjeta);
            var fondo = tarjeta.AddComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = ConstructorUI.Tarjeta;
            var grupo = tarjeta.GetComponent<VerticalLayoutGroup>();
            (grupo.padding, grupo.spacing) = (new RectOffset(18, 18, 18, 18), 10);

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

            ui.Texto(tarjeta.transform, nombre, 42, Color.white, 58, FontStyle.Bold);
            var detalle = ui.Texto(tarjeta.transform, descripcion, 28, Apagado, 108);
            detalle.alignment = TextAnchor.UpperLeft;
            ui.Boton(tarjeta.transform, "Elegir", Acento, async () =>
            {
                await accion();
                panel.SetActive(false);
            }, alto: 100);
        }
    }
}
