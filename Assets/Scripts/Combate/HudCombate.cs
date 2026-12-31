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
        const float SegundosDeConsejo = 2.5f;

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
        readonly List<BotonMantener> agacharse = new();
        readonly List<Image> apuntar = new();
        readonly List<BotonMantener> granadas = new();
        // Solo mientras se tiene una en la mano: dónde soltar el dedo para guardarla, y con cuánta fuerza saldría.
        Image cancelar;
        bool puedeCancelar;
        GameObject medidor;
        Image barraFuerza;
        Text textoMetros;
        int metrosVistos = -1;
        Text consejo;
        TarjetaArmas tarjeta;
        GameObject tomar;
        Image peligro;
        Text textoTomar;
        BotonMantener botonTomar;
        Image resplandor;
        GameObject telescopio;
        readonly List<Image> hilos = new();
        float enfoque;
        Text rival;
        Text diagnostico;
        float finMarca;
        bool hayRival;

        public Action AlRecargar { get; set; }
        public bool Disparando => gatillos.Exists(g => g.Pulsado);
        public bool Agachando => agacharse.Exists(b => b.Pulsado);
        public bool TomandoGranada => granadas.Exists(b => b.Pulsado);
        /// <summary>El dedo de la granada está sobre CANCELAR: al levantarlo no sale.</summary>
        public bool CancelaGranada { get; private set; }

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
            foreach (var boton in gatillos)
                boton.gameObject.AddComponent<Mapas.ZonaTactil>().AlArrastrar = (_, movido) => accion(movido);
        }

        /// <summary>El botón de las granadas.</summary>
        /// <param name="alArrastrar">El dedo se mueve sin haber soltado el botón. Recibe píxeles.</param>
        public void PonerGranadas(Action<Vector2> alArrastrar)
        {
            granadas.AddRange(Botones("granada"));
            if (granadas.Count == 0)
                return;
            CrearMedidor();
            foreach (var boton in granadas)
            {
                var dedo = boton.gameObject.AddComponent<Mapas.ZonaTactil>();
                dedo.AlTocar = lugar =>
                {
                    puedeCancelar = false;
                    MirarSiCancela(lugar);
                };
                dedo.AlArrastrar = (lugar, movido) =>
                {
                    MirarSiCancela(lugar);
                    alArrastrar(movido);
                };
                var cuenta = Rectangulo("Cuenta", Vector2.one, Vector2.zero, Vector2.one * 54f, new Color(0.03f, 0.04f, 0.05f, 0.85f));
                cuenta.sprite = Imagenes.Buscar("Iconos/circulo");
                cuenta.rectTransform.SetParent(boton.transform, false);
                cuenta.rectTransform.anchoredPosition = Vector2.one * -14f;
                Texto(cuenta, "", 34);
                boton.gameObject.AddComponent<CanvasGroup>();
            }
        }

        // Al lado de los botones y más abajo: no queda en el camino de quien apunta.
        void CrearMedidor()
        {
            var derecha = Mandos.Uno("granada").derecha;
            cancelar = BotonRedondo.Crear(zona, "CANCELAR", "cerrar", 150f);
            cancelar.raycastTarget = false;
            new PiezaMando { derecha = derecha, x = 890f, y = 110f, tamano = 150f }.Colocar(cancelar.rectTransform);

            var marco = Rectangulo("Fuerza", new Vector2(0.5f, 0.5f), new Vector2(170f, 0f), new Vector2(26f, 216f), new Color(0.03f, 0.04f, 0.05f, 0.6f));
            medidor = marco.gameObject;
            barraFuerza = Rectangulo("Barra", Vector2.zero, Vector2.zero, Vector2.zero, Color.white);
            var barra = barraFuerza.rectTransform;
            barra.SetParent(marco.transform, false);
            (barra.offsetMin, barra.offsetMax) = (Vector2.one * 5f, Vector2.one * -5f);
            var metros = Rectangulo("Metros", new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(130f, 48f), Color.clear);
            metros.rectTransform.SetParent(marco.transform, false);
            textoMetros = Texto(metros, "", 38);
            var borde = textoMetros.gameObject.AddComponent<Outline>();
            (borde.effectColor, borde.effectDistance) = (new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));
            medidor.SetActive(false);
            cancelar.gameObject.SetActive(false);
        }

        // Si el botón se puso justo ahí, primero hay que salir del círculo: si no, nunca se podría lanzar.
        void MirarSiCancela(Vector2 lugar)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(cancelar.rectTransform, lugar, null, out var punto);
            var dentro = punto.magnitude < cancelar.rectTransform.rect.width * 0.6f;
            puedeCancelar |= !dentro;
            CancelaGranada = dentro && puedeCancelar;
            cancelar.color = CancelaGranada ? new Color(0.85f, 0.16f, 0.12f, 0.9f) : new Color(0.55f, 0.1f, 0.08f, 0.6f);
            cancelar.transform.localScale = Vector3.one * (CancelaGranada ? 1.15f : 1f);
            medidor.SetActive(medidor.activeSelf && !CancelaGranada);
        }

        /// <summary>Con cuánta fuerza saldría la granada, de 0 a 1, y a cuántos metros acabaría.</summary>
        public void MostrarFuerza(float fuerza, float metros)
        {
            medidor.SetActive(true);
            barraFuerza.rectTransform.anchorMax = new Vector2(1f, Mathf.Max(0.03f, fuerza));
            barraFuerza.color = Color.Lerp(new Color(1f, 0.8f, 0.35f), new Color(1f, 0.3f, 0.12f), fuerza);
            var enteros = Mathf.RoundToInt(metros);
            if (enteros == metrosVistos)
                return;
            metrosVistos = enteros;
            textoMetros.text = enteros + " m";
        }

        /// <summary>Tocó el botón sin mantenerlo: se le dice cómo se lanza.</summary>
        public void ExplicarGranada()
        {
            if (consejo == null)
            {
                consejo = Texto(Rectangulo("Consejo", new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(1300f, 60f), Color.clear), "Mantén pulsado GRANADA, mueve el dedo para apuntar y suéltalo", 38);
                var borde = consejo.gameObject.AddComponent<Outline>();
                (borde.effectColor, borde.effectDistance) = (new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));
            }
            consejo.enabled = true;
            CancelInvoke(nameof(QuitarConsejo));
            Invoke(nameof(QuitarConsejo), SegundosDeConsejo);
        }

        void QuitarConsejo() => consejo.enabled = false;

        /// <summary>La tarjeta para cambiar de arma.</summary>
        public void PonerBotonesDeEquipo(Action cambiar)
        {
            var sitio = Mandos.Uno("cambiar");
            if (sitio != null)
                tarjeta = TarjetaArmas.Crear(zona, sitio, cambiar);
        }

        /// <summary>Cuántas granadas quedan, y si lleva una en la mano.</summary>
        public void MostrarGranadas(int cuantas, bool enLaMano)
        {
            foreach (var boton in granadas)
            {
                boton.transform.Find("Cuenta").GetComponentInChildren<Text>().text = cuantas.ToString();
                boton.GetComponent<Image>().color = enLaMano ? Encendido : BotonRedondo.Relleno;
                boton.GetComponent<CanvasGroup>().alpha = cuantas > 0 ? 1f : 0.4f;
            }
            if (cancelar == null)
                return;
            cancelar.gameObject.SetActive(enLaMano);
            if (enLaMano && consejo != null)
                QuitarConsejo();
            if (!enLaMano)
                medidor.SetActive(false);
        }

        /// <summary>En una sala que todavía no lleva la cuenta de las granadas ni de las armas del piso.</summary>
        public void SinEquipo()
        {
            foreach (var boton in granadas)
                boton.gameObject.SetActive(false);
            if (tarjeta != null)
                tarjeta.gameObject.SetActive(false);
        }

        /// <summary>Hay una granada de un rival a punto de estallar muy cerca.</summary>
        public void MostrarPeligro(bool cerca)
        {
            if (peligro == null)
            {
                if (!cerca)
                    return;
                peligro = Rectangulo("Peligro", new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), Vector2.one * 104f, Color.red);
                peligro.sprite = Imagenes.Buscar("Iconos/granada");
                var borde = peligro.gameObject.AddComponent<Outline>();
                (borde.effectColor, borde.effectDistance) = (new Color(0f, 0f, 0f, 0.8f), new Vector2(3f, -3f));
            }
            peligro.enabled = cerca;
            peligro.color = new Color(1f, 0.24f, 0.14f, 0.55f + 0.45f * Mathf.PingPong(Time.time * 5f, 1f));
        }

        /// <param name="otra">La que no lleva en la mano, o null si solo tiene una.</param>
        public void MostrarArmas(DatosArma enMano, DatosArma otra, int balasDeOtra)
        {
            nombreArma.text = enMano.Nombre;
            if (tarjeta != null)
                tarjeta.Mostrar(enMano, otra, balasDeOtra);
        }

        /// <summary>Botón para tomar un arma del piso a cambio de la que tomó antes. Null para quitarlo.</summary>
        public void OfrecerArma(string nombre, Action alTomar)
        {
            if (nombre == null)
            {
                if (tomar != null)
                    tomar.SetActive(false);
                return;
            }
            if (tomar == null)
            {
                var fondo = Rectangulo("Tomar", new Vector2(0.5f, 0f), new Vector2(0f, 235f), new Vector2(520f, 92f), new Color(1f, 0.62f, 0.1f, 0.82f));
                Imagenes.DarForma(fondo);
                fondo.raycastTarget = true;
                tomar = fondo.gameObject;
                textoTomar = Texto(fondo, "", 38);
                botonTomar = tomar.AddComponent<BotonMantener>();
            }
            tomar.SetActive(true);
            textoTomar.text = "Tomar " + nombre;
            botonTomar.AlPulsar = alTomar;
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
                agacharse.Add(boton);
            }
            foreach (var boton in Botones("vista"))
                boton.AlPulsar = vista;
        }

        /// <summary>El botón de agacharse se queda encendido mientras no se está de pie, y tumbado cambia de dibujo.</summary>
        public void MostrarPostura(Mapas.Postura postura)
        {
            foreach (var boton in agacharse)
            {
                boton.GetComponent<Image>().color = postura == Mapas.Postura.DePie ? BotonRedondo.Relleno : Encendido;
                boton.transform.Find("Icono").GetComponent<Image>().sprite = Imagenes.Buscar(postura == Mapas.Postura.Tumbado ? "Iconos/tumbarse" : "Iconos/agacharse");
            }
        }

        /// <summary>Al acercar el ojo a la mira, la cruz deja paso al punto rojo.</summary>
        /// <param name="enfoque">De 0 a 1.</param>
        /// <param name="porTelescopio">Con el ojo pegado al cristal del arma de francotirador.</param>
        public void MostrarEnfoque(bool apuntando, float enfoque, bool porTelescopio = false)
        {
            this.enfoque = enfoque;
            if (porTelescopio && telescopio == null)
                CrearTelescopio();
            if (telescopio != null && telescopio.activeSelf != porTelescopio)
                telescopio.SetActive(porTelescopio);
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
            if (telescopio != null && telescopio.activeSelf)
            {
                foreach (var trazo in mira)
                    trazo.color = Color.clear;
                resplandor.enabled = false;
                foreach (var hilo in hilos)
                    hilo.color = Time.time < finMarca ? Color.red : new Color(0f, 0f, 0f, 0.92f);
                hilos[^1].color = hayRival ? EnLaMira : PuntoRojo;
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

        // Todo negro menos el círculo del cristal, con sus hilos finos y las marcas para apuntar más alto de lejos. Va detrás de los botones.
        void CrearTelescopio()
        {
            const float alto = 1080f;
            const int lado = 512;
            telescopio = new GameObject("Telescopio", typeof(RectTransform));
            var rect = ConstructorUI.Estirar(telescopio, transform);
            rect.SetAsFirstSibling();
            var cristal = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var puntos = new Color32[lado * lado];
            for (var i = 0; i < puntos.Length; i++)
            {
                var r = new Vector2(i % lado + 0.5f - lado / 2f, i / lado + 0.5f - lado / 2f).magnitude / (lado / 2f);
                // Un aro fino algo azulado, como el del cristal, y sombra hacia el borde.
                var aro = Mathf.Clamp01(1f - Mathf.Abs(r - 0.93f) / 0.012f) * 0.5f;
                var tapa = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.93f, 0.95f, r)), Mathf.Pow(Mathf.InverseLerp(0.62f, 0.95f, r), 2f) * 0.75f);
                puntos[i] = new Color(aro * 0.25f, aro * 0.4f, aro * 0.5f, tapa);
            }
            cristal.SetPixels32(puntos);
            cristal.Apply(false, true);
            var medio = new GameObject("Cristal", typeof(RawImage)).GetComponent<RawImage>();
            medio.texture = cristal;
            medio.raycastTarget = false;
            Poner(medio.rectTransform, Vector2.zero, Vector2.one * alto);
            void Poner(RectTransform pieza, Vector2 donde, Vector2 tamano)
            {
                pieza.SetParent(rect, false);
                pieza.anchorMin = pieza.anchorMax = new Vector2(0.5f, 0.5f);
                (pieza.anchoredPosition, pieza.sizeDelta) = (donde, tamano);
            }
            Image Trazo(Vector2 donde, Vector2 tamano, Color color)
            {
                var trazo = new GameObject("Trazo", typeof(Image)).GetComponent<Image>();
                (trazo.color, trazo.raycastTarget) = (color, false);
                Poner(trazo.rectTransform, donde, tamano);
                return trazo;
            }
            foreach (var hacia in new[] { -1f, 1f })
            {
                Trazo(new Vector2(hacia * (alto / 2f + 1500f), 0f), new Vector2(3002f, 3000f), Color.black);
                Trazo(new Vector2(0f, hacia * (alto / 2f + 500f)), new Vector2(alto + 4f, 1002f), Color.black);
                hilos.Add(Trazo(new Vector2(hacia * 262f, 0f), new Vector2(476f, 3f), Color.black));
                hilos.Add(Trazo(new Vector2(0f, hacia * 262f), new Vector2(3f, 476f), Color.black));
                hilos.Add(Trazo(new Vector2(hacia * 400f, 0f), new Vector2(200f, 9f), Color.black));
            }
            hilos.Add(Trazo(new Vector2(0f, -400f), new Vector2(9f, 200f), Color.black));
            for (var i = 1; i <= 4; i++)
            {
                hilos.Add(Trazo(new Vector2(0f, -56f * i), new Vector2(46f - 6f * i, 3f), Color.black));
                foreach (var hacia in new[] { -1f, 1f })
                    hilos.Add(Trazo(new Vector2(hacia * 56f * i, 0f), new Vector2(3f, 18f), Color.black));
            }
            var punto = Trazo(Vector2.zero, Vector2.one * 9f, PuntoRojo);
            punto.sprite = Imagenes.Buscar("Iconos/circulo");
            hilos.Add(punto);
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

        // Si entra una llamada, el teléfono no avisa de que se levantó el dedo.
        void OnApplicationFocus(bool enUso) => Pulsado &= enUso;
    }
}
