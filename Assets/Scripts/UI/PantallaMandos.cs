using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Mapas;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static LightWars.UI.ConstructorUI;

namespace LightWars.UI
{
    /// <summary>
    /// La pantalla de juego con sus botones, para arrastrarlos a otro sitio, cambiarles el tamaño, repetirlos o quitarlos.
    /// Cada cambio se guarda al momento.
    /// </summary>
    public sealed class PantallaMandos : MonoBehaviour
    {
        const float PasoDeTamano = 1.12f;
        const float TamanoMinimo = 0.55f;
        const float TamanoMaximo = 1.7f;
        // El recuadro del centro: ahí taparían la mira.
        static readonly Vector2 Centro = new(920f, 460f);
        static readonly Color Elegido = new(1f, 0.74f, 0.16f, 0.55f);

        readonly Dictionary<PiezaMando, RectTransform> dibujadas = new();
        ConstructorUI ui;
        GameObject panel;
        RectTransform zona;
        Transform quitados;
        Text aviso;
        Text nombre;
        GameObject herramientas;
        GameObject repetir;
        GameObject quitar;
        PiezaMando elegida;
        Vector2 agarre;
        Vector2 antes;

        public void Construir(Transform lienzo)
        {
            panel = new GameObject("Controles", typeof(Image), typeof(CanvasGroup));
            panel.GetComponent<Image>().color = Fondo;
            Estirar(panel, lienzo);
            Escenario.Crear(panel.transform, "mapa_templo");
            ui = new ConstructorUI(new EjecutorUI(panel.GetComponent<CanvasGroup>(), mensaje => aviso.text = mensaje));
            zona = Estirar(new GameObject("Zona", typeof(RectTransform)), panel.transform);
            AjustarAZonaSegura(zona);

            var caja = Contenedor(zona, "Herramientas", vertical: true);
            var fondo = caja.AddComponent<Image>();
            Imagenes.DarForma(fondo);
            fondo.color = new Color(0.06f, 0.07f, 0.08f, 0.9f);
            var rect = (RectTransform)caja.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = Centro;
            var grupo = caja.GetComponent<VerticalLayoutGroup>();
            (grupo.padding, grupo.spacing) = (new RectOffset(28, 28, 18, 22), 12);

            nombre = Centrado(ui.Texto(caja.transform, "", 40, Color.white, 52, FontStyle.Bold));
            aviso = Centrado(ui.Texto(caja.transform, "", 28, Apagado, 76));
            herramientas = Contenedor(caja.transform, "Tamano", vertical: false, alto: 92);
            ui.Boton(herramientas.transform, "Más chico", Secundario, () => Escalar(1f / PasoDeTamano), alto: 92);
            ui.Boton(herramientas.transform, "Más grande", Secundario, () => Escalar(PasoDeTamano), alto: 92);
            repetir = Objeto(ui.Boton(herramientas.transform, "Duplicar", Secundario, Duplicar, alto: 92));
            quitar = Objeto(ui.Boton(herramientas.transform, "Quitar", Secundario, Quitar, alto: 92));
            quitados = Contenedor(caja.transform, "Quitados", vertical: false, alto: 76).transform;
            var pie = Contenedor(caja.transform, "Pie", vertical: false, alto: 92);
            ui.Boton(pie.transform, "Dejar como al principio", Secundario, Restaurar, alto: 92);
            ui.Boton(pie.transform, "Listo", Acento, () =>
            {
                Cerrar();
                return Task.CompletedTask;
            }, alto: 92);
            panel.SetActive(false);
        }

        static GameObject Objeto(Text rotulo) => rotulo.transform.parent.gameObject;

        static Text Centrado(Text texto)
        {
            texto.alignment = TextAnchor.MiddleCenter;
            return texto;
        }

        public Task AbrirAsync()
        {
            panel.SetActive(true);
            Canvas.ForceUpdateCanvases();
            elegida = null;
            Pintar();
            return Task.CompletedTask;
        }

        public void Cerrar() => panel.SetActive(false);

        // --- Dibujo -------------------------------------------------------------

        void Pintar()
        {
            foreach (var rect in dibujadas.Values)
                Destroy(rect.gameObject);
            dibujadas.Clear();
            foreach (var pieza in Mandos.Piezas)
                dibujadas[pieza] = Dibujar(pieza);

            foreach (Transform hijo in quitados)
                Destroy(hijo.gameObject);
            var faltan = Mandos.Tipos.Where(t => Mandos.Uno(t.Clave) == null).ToArray();
            quitados.gameObject.SetActive(faltan.Length > 0);
            foreach (var tipo in faltan)
                ui.Boton(quitados, "+ " + tipo.Rotulo, Secundario, () => Devolver(tipo), alto: 76);
            Contar();
        }

        // Lo que dice el recuadro sobre el botón elegido.
        void Contar(string mensaje = null)
        {
            foreach (var (pieza, rect) in dibujadas)
                rect.Find("Elegido").gameObject.SetActive(pieza == elegida);
            herramientas.SetActive(elegida != null);
            var tipo = elegida == null ? null : Mandos.Tipo(elegida.clave);
            nombre.text = tipo == null ? "Tus controles" : tipo.Rotulo;
            aviso.text = mensaje ?? (tipo == null ? "Toca un botón para elegirlo.\nArrástralo para cambiarlo de sitio." : "Arrástralo para cambiarlo de sitio.");
            if (tipo == null)
                return;
            var copias = Mandos.De(tipo.Clave).Length;
            repetir.SetActive(tipo.SeDuplica && copias < Mandos.CopiasComoMucho);
            quitar.SetActive(tipo.SeQuita || copias > 1);
        }

        RectTransform Dibujar(PiezaMando pieza)
        {
            var tipo = Mandos.Tipo(pieza.clave);
            RectTransform rect;
            if (pieza.clave == "palanca")
                (rect, _, _) = MandosMapa.Dibujar(zona, pieza.tamano);
            else if (pieza.clave == "mapa")
                rect = DibujarMapa();
            else if (pieza.clave == "cambiar")
                rect = TarjetaArmas.Muestra(zona);
            else
                rect = BotonRedondo.Crear(zona, tipo.Rotulo, tipo.Icono, pieza.tamano).rectTransform;
            // Por debajo del recuadro del centro.
            rect.SetAsFirstSibling();
            Colocar(pieza, rect);
            rect.name = "Mover " + tipo.Rotulo;

            var marca = new GameObject("Elegido", typeof(Image)).GetComponent<Image>();
            Estirar(marca.gameObject, rect);
            marca.transform.SetAsFirstSibling();
            if (pieza.clave is not ("mapa" or "cambiar"))
                marca.sprite = Imagenes.Buscar("Iconos/circulo");
            (marca.color, marca.raycastTarget) = (Elegido, false);

            rect.GetComponent<Graphic>().raycastTarget = true;
            var dedo = rect.gameObject.AddComponent<ZonaTactil>();
            dedo.AlTocar = lugar =>
            {
                elegida = pieza;
                antes = pieza.Centro(zona.rect.size);
                agarre = antes - Lugar(lugar);
                Contar();
            };
            dedo.AlArrastrar = (lugar, _) => Arrastrar(pieza, rect, Lugar(lugar) + agarre);
            dedo.AlSoltar = () => Dejar(pieza, rect);
            return rect;
        }

        // Un plano de muestra: solo importa el sitio que ocupa.
        RectTransform DibujarMapa()
        {
            var fondo = new GameObject("Mapa", typeof(Image)).GetComponent<Image>();
            fondo.rectTransform.SetParent(zona, false);
            fondo.color = MiniMapa.Libre;
            foreach (var (x, y, ancho, alto) in new[] { (0f, 0f, 1f, 0.06f), (0f, 0.94f, 1f, 0.06f), (0f, 0f, 0.06f, 1f), (0.94f, 0f, 0.06f, 1f), (0.3f, 0.4f, 0.4f, 0.2f), (0.16f, 0.72f, 0.2f, 0.1f), (0.64f, 0.18f, 0.2f, 0.1f) })
            {
                var pared = new GameObject("Pared", typeof(Image)).GetComponent<Image>();
                var rect = Estirar(pared.gameObject, fondo.transform);
                (rect.anchorMin, rect.anchorMax) = (new Vector2(x, y), new Vector2(x + ancho, y + alto));
                (pared.color, pared.raycastTarget) = (MiniMapa.Pared, false);
            }
            Estirar(Centrado(ui.Texto(fondo.transform, "MAPA", 30, Color.white, 40, FontStyle.Bold)).gameObject, fondo.transform);
            return fondo.rectTransform;
        }

        // --- Mover --------------------------------------------------------------

        Vector2 Lugar(Vector2 pixeles)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(zona, pixeles, null, out var punto);
            return punto - zona.rect.min;
        }

        void Arrastrar(PiezaMando pieza, RectTransform rect, Vector2 centro)
        {
            pieza.Mover(Dentro(centro, pieza.tamano), zona.rect.size);
            Colocar(pieza, rect);
        }

        static void Colocar(PiezaMando pieza, RectTransform rect)
        {
            pieza.Colocar(rect);
            if (pieza.clave == "cambiar")
                TarjetaArmas.Ajustar(rect, pieza.tamano);
        }

        Vector2 Dentro(Vector2 centro, float tamano)
        {
            var medio = Vector2.one * (tamano / 2f);
            return Vector2.Max(medio, Vector2.Min(centro, zona.rect.size - medio));
        }

        void Dejar(PiezaMando pieza, RectTransform rect)
        {
            string mensaje = null;
            var lugar = pieza.Centro(zona.rect.size);
            if (EnElCentro(lugar, pieza.tamano))
            {
                pieza.Mover(antes, zona.rect.size);
                Colocar(pieza, rect);
                mensaje = "En el centro taparía la mira.";
            }
            else if (Encima(pieza, lugar, Grosor(pieza)))
                mensaje = "Ojo: queda encima de otro botón.";
            Mandos.Guardar();
            if (rect != null && panel.activeSelf)
                Contar(mensaje);
        }

        // Lo que se toca por error si dos se juntan. El plano no se toca, pero se taparían.
        static bool Chocan(Vector2 a, float tamanoA, Vector2 b, float tamanoB) => Vector2.Distance(a, b) < (tamanoA + tamanoB) * 0.46f;

        // La tarjeta de las armas es más ancha que alta: cuenta lo que ocuparía de redonda.
        static float Grosor(PiezaMando pieza) => pieza.clave == "cambiar" ? pieza.tamano * 0.72f : pieza.tamano;

        bool Encima(PiezaMando propia, Vector2 lugar, float tamano) =>
            Mandos.Piezas.Any(p => p != propia && Chocan(lugar, tamano, p.Centro(zona.rect.size), Grosor(p)))
            // El botón de salir no se mueve de su esquina.
            || Chocan(lugar, tamano, new Vector2(110f, zona.rect.height - 106f), 140f);

        bool EnElCentro(Vector2 lugar, float tamano)
        {
            var lejos = lugar - zona.rect.size / 2f;
            var medio = (Centro + Vector2.one * tamano * 0.6f) / 2f;
            return Mathf.Abs(lejos.x) < medio.x && Mathf.Abs(lejos.y) < medio.y;
        }

        /// <summary>El sitio libre más cercano al que se pide.</summary>
        Vector2 Hueco(Vector2 deseado, float tamano)
        {
            var mejor = deseado;
            var cerca = float.MaxValue;
            for (var x = tamano / 2f + 20f; x <= zona.rect.width - tamano / 2f - 20f; x += 30f)
            for (var y = tamano / 2f + 20f; y <= zona.rect.height - tamano / 2f - 20f; y += 30f)
            {
                var lugar = new Vector2(x, y);
                var lejos = (lugar - deseado).sqrMagnitude;
                if (lejos >= cerca || EnElCentro(lugar, tamano) || Encima(null, lugar, tamano))
                    continue;
                (mejor, cerca) = (lugar, lejos);
            }
            return mejor;
        }

        // --- Botones del recuadro -------------------------------------------------

        Task Escalar(float veces)
        {
            var normal = Mandos.Tipo(elegida.clave).Inicial.tamano;
            elegida.tamano = Mathf.Clamp(elegida.tamano * veces, normal * TamanoMinimo, normal * TamanoMaximo);
            elegida.Mover(Dentro(elegida.Centro(zona.rect.size), elegida.tamano), zona.rect.size);
            Mandos.Guardar();
            Pintar();
            return Task.CompletedTask;
        }

        Task Duplicar()
        {
            var copia = elegida.Copiar();
            // Al otro lado de la pantalla, para el otro pulgar.
            var lugar = elegida.Centro(zona.rect.size);
            Anadir(copia, new Vector2(zona.rect.width - lugar.x, lugar.y));
            return Task.CompletedTask;
        }

        Task Devolver(TipoMando tipo)
        {
            var pieza = tipo.Inicial.Copiar();
            var suyo = pieza.Centro(zona.rect.size);
            Anadir(pieza, suyo);
            return Task.CompletedTask;
        }

        void Anadir(PiezaMando pieza, Vector2 deseado)
        {
            if (Encima(null, deseado, pieza.tamano) || EnElCentro(deseado, pieza.tamano))
                deseado = Hueco(deseado, pieza.tamano);
            pieza.Mover(deseado, zona.rect.size);
            Mandos.Poner(pieza);
            elegida = pieza;
            Pintar();
        }

        Task Quitar()
        {
            Mandos.Quitar(elegida);
            elegida = null;
            Pintar();
            return Task.CompletedTask;
        }

        Task Restaurar()
        {
            Mandos.Restaurar();
            elegida = null;
            Pintar();
            Contar("Todo está otra vez en su sitio.");
            return Task.CompletedTask;
        }
    }
}
