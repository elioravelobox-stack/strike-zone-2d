using System;
using System.Collections.Generic;
using LightWars.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LightWars.Combate
{
    /// <summary>Mira, munición, marcador y botones de disparo y recarga, donde los haya puesto cada uno (<see cref="Mandos"/>).</summary>
    public sealed class HudCombate : MonoBehaviour
    {
        const float SegundosDeMarca = 0.12f;

        static readonly Color EnLaMira = new(1f, 0.75f, 0.1f);
        static readonly Color Oscuro = new(0.03f, 0.04f, 0.05f, 0.38f);
        static readonly Color Encendido = new(1f, 0.62f, 0.1f, 0.6f);
        static readonly Color PuntoRojo = new(1f, 0.13f, 0.08f);

        Font fuente;
        RectTransform zona;
        Text municion;
        Text nombreArma;
        Text ayuda;
        Text marcador;
        Image[] mira;
        // Se puede tener más de uno de cada.
        readonly List<BotonMantener> gatillos = new();
        readonly List<Image> agacharse = new();
        readonly List<Image> apuntar = new();
        Image resplandor;
        float enfoque;
        Text rival;
        Text diagnostico;
        float finMarca;
        bool hayRival;

        public Action AlRecargar { get; set; }
        public bool Disparando => gatillos.Exists(g => g.Pulsado);

        public void MarcarImpacto() => finMarca = Time.time + SegundosDeMarca;

        /// <summary>Marca la mira cuando hay un rival en ella. Null o "" si no hay ninguno.</summary>
        public void MostrarRival(string nombre)
        {
            hayRival = !string.IsNullOrEmpty(nombre);
            rival.text = nombre;
        }

        /// <summary>Datos de cámara y detector, solo mientras el juego está en pruebas.</summary>
        public void MostrarDiagnostico(string datos) => diagnostico.text = datos;

        public void MostrarArma(string nombre) => nombreArma.text = nombre;

        /// <summary>Botón para ver la cámara más clara. Al pulsarlo se muestra lo que devuelva <paramref name="subir"/>.</summary>
        public void PonerBrillo(string nivel, Func<string> subir)
        {
            var circulo = BotonRedondo.Crear(zona, "BRILLO", "brillo", 140f);
            var rect = circulo.rectTransform;
            // A la derecha del botón de salir.
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(200f, -36f);
            var etiqueta = circulo.GetComponentInChildren<Text>();
            etiqueta.text = nivel;
            circulo.gameObject.AddComponent<BotonMantener>().AlPulsar = () => etiqueta.text = subir();
        }

        /// <summary>Arrastrar el pulgar sin soltar el gatillo. Recibe píxeles.</summary>
        public void AlArrastrarGatillo(Action<Vector2> accion)
        {
            foreach (var gatillo in gatillos)
                gatillo.gameObject.AddComponent<Mapas.ZonaTactil>().AlArrastrar = (_, movido) => accion(movido);
        }

        /// <summary>Los botones que solo hacen falta en los mapas.</summary>
        /// <param name="vista">Pasar de primera a tercera persona.</param>
        /// <param name="mirar">Acercar el ojo a la mira, o dejar de hacerlo.</param>
        public void PonerBotonesDeCuerpo(Action saltar, Action agachar, Action vista, Action mirar)
        {
            foreach (var boton in Botones("apuntar"))
            {
                boton.AlPulsar = mirar;
                apuntar.Add(boton.GetComponent<Image>());
            }
            foreach (var boton in Botones("saltar"))
                boton.AlPulsar = saltar;
            foreach (var boton in Botones("agachar"))
            {
                boton.AlPulsar = agachar;
                agacharse.Add(boton.GetComponent<Image>());
            }
            foreach (var boton in Botones("vista"))
                boton.AlPulsar = vista;
        }

        /// <summary>El botón se queda encendido mientras se está agachado.</summary>
        public void MostrarAgachado(bool agachado)
        {
            foreach (var boton in agacharse)
                boton.color = agachado ? Encendido : BotonRedondo.Relleno;
        }

        /// <summary>Al acercar el ojo a la mira, la cruz deja paso al punto rojo.</summary>
        /// <param name="enfoque">De 0 a 1.</param>
        public void MostrarEnfoque(bool apuntando, float enfoque)
        {
            this.enfoque = enfoque;
            foreach (var boton in apuntar)
                boton.color = apuntando ? Encendido : BotonRedondo.Relleno;
        }

        /// <summary>Consejo para el jugador en la parte alta. "" para quitarlo.</summary>
        public void MostrarAyuda(string texto) => ayuda.text = texto;

        public void Mostrar(int balas, int cargador, bool recargando, string puntos)
        {
            municion.text = recargando ? "Recargando" : $"{balas} / {cargador}";
            marcador.text = puntos;
            var color = Time.time < finMarca ? Color.red : hayRival ? EnLaMira : Color.white;
            foreach (var trazo in mira)
                trazo.color = color;
            if (enfoque <= 0f)
            {
                resplandor.enabled = false;
                return;
            }
            // La cruz solo vuelve un instante para decir que acertó.
            var cruz = Time.time < finMarca ? 1f : 1f - enfoque;
            for (var i = 0; i < mira.Length - 1; i++)
                mira[i].color = new Color(color.r, color.g, color.b, cruz);
            mira[^1].color = Color.clear;
            resplandor.enabled = true;
            var punto = hayRival ? EnLaMira : PuntoRojo;
            resplandor.color = new Color(punto.r, punto.g, punto.b, enfoque);
        }

        void Awake()
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var lienzo = gameObject.AddComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            gameObject.AddComponent<EscalaLienzo>();
            gameObject.AddComponent<GraphicRaycaster>();
            zona = ConstructorUI.Estirar(new GameObject("Zona", typeof(RectTransform)), transform);
            ConstructorUI.AjustarAZonaSegura(zona);

            var centro = new Vector2(0.5f, 0.5f);
            mira = new[]
            {
                Rectangulo("MiraIzquierda", centro, new Vector2(-34, 0), new Vector2(32, 5), Color.white),
                Rectangulo("MiraDerecha", centro, new Vector2(34, 0), new Vector2(32, 5), Color.white),
                Rectangulo("MiraArriba", centro, new Vector2(0, 34), new Vector2(5, 32), Color.white),
                Rectangulo("MiraAbajo", centro, new Vector2(0, -34), new Vector2(5, 32), Color.white),
                Rectangulo("MiraPunto", centro, Vector2.zero, new Vector2(6, 6), Color.white)
            };
            resplandor = Rectangulo("PuntoRojo", centro, Vector2.zero, Vector2.one * 15f, PuntoRojo);
            resplandor.sprite = Imagenes.Buscar("Iconos/circulo");
            resplandor.enabled = false;

            gatillos.AddRange(Botones("disparar"));
            foreach (var boton in Botones("recargar"))
                boton.AlPulsar = () => AlRecargar?.Invoke();

            // Encima del gatillo, o debajo si se puso arriba del todo.
            var principal = Mandos.Uno("disparar");
            var esquina = new Vector2(principal.derecha ? 1f : 0f, principal.arriba ? 1f : 0f);
            Vector2 Sobre(float alto) => new(principal.derecha ? -principal.x : principal.x, principal.arriba ? -principal.y - alto : principal.y + alto);
            var borde0 = principal.tamano / 2f;
            var (alNumero, alNombre) = principal.arriba ? (borde0 + 94f, borde0 + 38f) : (borde0 + 50f, borde0 + 106f);
            municion = Texto(Rectangulo("Municion", esquina, Sobre(alNumero), new Vector2(260, 64), Oscuro), "", 42);
            nombreArma = Texto(Rectangulo("NombreArma", esquina, Sobre(alNombre), new Vector2(260, 44), Oscuro), "", 32);
            ayuda = Texto(Rectangulo("Ayuda", centro, new Vector2(0, 370), new Vector2(980, 160), Color.clear), "", 38);
            rival = Texto(Rectangulo("Rival", centro, new Vector2(0, -90), new Vector2(500, 50), Color.clear), "", 34);
            rival.color = EnLaMira;
            // Con borde, para que se lea sobre cualquier ropa y cualquier fondo.
            var borde = rival.gameObject.AddComponent<Outline>();
            (borde.effectColor, borde.effectDistance) = (new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));
            diagnostico = Texto(Rectangulo("Diagnostico", new Vector2(0, 0), new Vector2(500, 30), new Vector2(960, 36), Color.clear), "", 24);
            diagnostico.alignment = TextAnchor.MiddleLeft;
            // Arriba en el centro, donde nadie pone botones.
            marcador = Texto(Rectangulo("Marcador", new Vector2(0.5f, 1f), new Vector2(-126, -44), new Vector2(240, 60), Oscuro), "", 38);
        }

        Image Rectangulo(string nombre, Vector2 ancla, Vector2 posicion, Vector2 tamano, Color color)
        {
            var imagen = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            var rect = imagen.rectTransform;
            // La mira va en el centro exacto de la pantalla, que es hacia donde apunta la cámara.
            rect.SetParent(ancla == new Vector2(0.5f, 0.5f) ? transform : zona, false);
            rect.anchorMin = rect.anchorMax = ancla;
            rect.anchoredPosition = posicion;
            rect.sizeDelta = tamano;
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen;
        }

        // Todas las copias de un botón, cada una en su sitio.
        BotonMantener[] Botones(string clave) => Array.ConvertAll(Mandos.De(clave), pieza =>
        {
            var tipo = Mandos.Tipo(clave);
            var circulo = BotonRedondo.Crear(zona, tipo.Rotulo, tipo.Icono, pieza.tamano);
            pieza.Colocar(circulo.rectTransform);
            return circulo.gameObject.AddComponent<BotonMantener>();
        });

        Text Texto(Image fondo, string contenido, int tamano)
        {
            var texto = new GameObject("Texto", typeof(Text)).GetComponent<Text>();
            var rect = texto.rectTransform;
            rect.SetParent(fondo.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            texto.font = fuente;
            texto.fontSize = tamano;
            texto.fontStyle = FontStyle.Bold;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.color = Color.white;
            texto.text = contenido;
            texto.raycastTarget = false;
            return texto;
        }
    }

    /// <summary>Botón que informa si se mantiene pulsado, para el disparo continuo. Se encoge un poco al pulsarlo.</summary>
    public sealed class BotonMantener : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        const float EscalaPulsado = 0.92f;

        public bool Pulsado { get; private set; }
        public Action AlPulsar { get; set; }

        void Update() => transform.localScale = Vector3.one * (Pulsado ? EscalaPulsado : 1f);

        public void OnPointerDown(PointerEventData datos)
        {
            Pulsado = true;
            AlPulsar?.Invoke();
        }

        public void OnPointerUp(PointerEventData datos) => Pulsado = false;

        void OnDisable() => Pulsado = false;
    }
}
