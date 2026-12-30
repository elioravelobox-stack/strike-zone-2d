using System;
using System.Collections.Generic;
using System.Linq;
using LightWars.Combate;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.UI
{
    /// <summary>Imágenes de Assets/Resources listas para la interfaz. Cada una se prepara una sola vez.</summary>
    public static class Imagenes
    {
        static readonly Dictionary<string, Sprite> preparadas = new();

        /// <param name="borde">Lo que no se deforma en las esquinas al estirarla.</param>
        public static Sprite Buscar(string nombre, float borde = 0f)
        {
            if (!preparadas.TryGetValue(nombre, out var imagen) || imagen == null)
            {
                var textura = Resources.Load<Texture2D>(nombre);
                imagen = Sprite.Create(textura, new Rect(0f, 0f, textura.width, textura.height), Vector2.one * 0.5f,
                    100f, 0, SpriteMeshType.FullRect, Vector4.one * borde);
                preparadas[nombre] = imagen;
            }
            return imagen;
        }

        /// <summary>Da a una imagen la forma de las tarjetas y botones del menú, con dos esquinas cortadas.</summary>
        public static void DarForma(Image imagen)
        {
            imagen.sprite = Buscar("Iconos/boton", 18f);
            imagen.type = Image.Type.Sliced;
        }
    }

    /// <summary>Fondo del menú: llena la pantalla sin deformarse y se acerca y aleja muy despacio.</summary>
    public sealed class Escenario : MonoBehaviour
    {
        const float Zoom = 0.03f;
        // Algo más oscuro que la foto, para que resalten los textos y los soldados.
        static readonly Color Luz = new(0.8f, 0.8f, 0.8f);
        static readonly List<Escenario> abiertos = new();

        void OnEnable() => abiertos.Add(this);

        void OnDisable() => abiertos.Remove(this);

        /// <summary>Si hay otra pantalla abierta encima de donde está algo.</summary>
        public static bool Tapa(Transform algo)
        {
            foreach (var otro in abiertos)
            {
                // Se sube desde las dos hasta donde se separan: allí manda el orden en que se dibujan.
                for (var pantalla = otro.transform.parent; pantalla.parent != null; pantalla = pantalla.parent)
                {
                    var suya = algo;
                    while (suya != null && suya.parent != pantalla.parent)
                        suya = suya.parent;
                    if (suya == null)
                        continue;
                    if (suya.GetSiblingIndex() < pantalla.GetSiblingIndex())
                        return true;
                    break;
                }
            }
            return false;
        }

        public static void Crear(Transform padre, string fondo)
        {
            var imagen = new GameObject("Escenario", typeof(RawImage), typeof(AspectRatioFitter), typeof(Escenario))
                .GetComponent<RawImage>();
            ConstructorUI.Estirar(imagen.gameObject, padre);
            imagen.texture = Resources.Load<Texture2D>("Fondos/" + fondo);
            imagen.color = Luz;
            imagen.raycastTarget = false;
            var ajuste = imagen.GetComponent<AspectRatioFitter>();
            ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            ajuste.aspectRatio = (float)imagen.texture.width / imagen.texture.height;
        }

        void Update() =>
            transform.localScale = Vector3.one * (1f + Zoom * (1f - Mathf.Cos(Time.unscaledTime * 0.12f)));
    }

    /// <summary>Personaje en 3D, de pie y con su arma, del color que se pida (<see cref="Maniqui"/>).</summary>
    public sealed class FiguraSoldado : MonoBehaviour
    {
        // La imagen abarca más que el cuerpo, para que quepan los cuernos, las alas y los efectos.
        const float Margen = Maniqui.Alto / 2.02f;
        // De los retratos de Resources/Caras: ancho entre alto.
        const float ProporcionDeCara = 176f / 256f;
        // Lo que mide el dibujo de los camuflajes lo pone FotoCamuflada.shader.
        const float ProporcionDeFoto = 860f / 1500f;
        const int LineasComoMucho = 1300;
        static readonly Color Estatua = new(0.05f, 0.06f, 0.06f, 0.42f);
        static readonly Color Caido = new(0.36f, 0.34f, 0.34f);

        static readonly Dictionary<DatosCamuflaje, Material> camuflados = new();
        static Material pintura;

        RawImage cuerpo;
        Maniqui maniqui;
        Action sacar;
        Text rotulo;
        readonly List<RectTransform> delante = new();

        /// <summary>Queda apoyado en el centro del borde de abajo de su padre.</summary>
        /// <param name="alto">Lo que mide el cuerpo; los adornos de la cabeza pueden sobresalir.</param>
        public static FiguraSoldado Crear(Transform padre, float alto, Vector2 posicion)
        {
            var figura = new GameObject("Soldado", typeof(RectTransform)).AddComponent<FiguraSoldado>();
            var rect = (RectTransform)figura.transform;
            rect.SetParent(padre, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = posicion;

            var sombra = figura.Capa("Sombra");
            sombra.texture = Imagenes.Buscar("Iconos/sombra").texture;
            sombra.color = new Color(0f, 0f, 0f, 0.75f);
            sombra.rectTransform.anchorMin = new Vector2(0.2f, -0.02f);
            sombra.rectTransform.anchorMax = new Vector2(0.8f, 0.12f);
            figura.cuerpo = figura.Capa("Cuerpo");
            figura.cuerpo.material = pintura != null ? pintura : pintura = new Material(Resources.Load<Shader>("Efectos/Figura"));
            figura.cuerpo.enabled = false;

            rect.sizeDelta = new Vector2(alto * Maniqui.Ancho / Maniqui.Alto, alto) * Margen;
            return figura;
        }

        /// <summary>Escribe delante quién es y qué arma lleva, a esta altura desde el borde de abajo.</summary>
        public void Rotular(float altura)
        {
            // Una sombra detrás, para que se lea sobre cualquier uniforme.
            var fondo = new GameObject("SombraOperador", typeof(RawImage)).GetComponent<RawImage>();
            fondo.texture = Imagenes.Buscar("Iconos/sombra").texture;
            fondo.color = new Color(0f, 0f, 0f, 0.9f);
            fondo.raycastTarget = false;
            Delante(fondo.rectTransform, altura - 110f, new Vector2(1000f, 340f));

            rotulo = new GameObject("Operador", typeof(Text), typeof(Shadow)).GetComponent<Text>();
            Delante(rotulo.rectTransform, altura, new Vector2(700f, 150f));
            rotulo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rotulo.fontSize = 34;
            rotulo.alignment = TextAnchor.LowerCenter;
            rotulo.color = Color.white;
            rotulo.raycastTarget = false;
            var sombra = rotulo.GetComponent<Shadow>();
            sombra.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sombra.effectDistance = new Vector2(3f, -3f);
        }

        /// <summary>A un lado o al otro, con su nombre.</summary>
        /// <param name="x">Desde el centro de su padre.</param>
        public void Mover(float x)
        {
            foreach (var rect in delante.Append((RectTransform)transform))
                rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        void Delante(RectTransform rect, float altura, Vector2 tamano)
        {
            delante.Add(rect);
            rect.SetParent(transform.parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(((RectTransform)transform).anchoredPosition.x, altura);
            rect.sizeDelta = tamano;
        }

        /// <summary>Sin camuflaje, el arma va con su aspecto original; sin color, el personaje lleva su uniforme.</summary>
        public void Vestir(DatosPersonaje personaje, DatosArma arma, DatosCamuflaje camuflaje, Color? color, bool vivo = true)
        {
            cuerpo.color = vivo ? Color.white : Caido;
            if (rotulo != null)
                rotulo.text = $"<b><size=76>{personaje.Nombre.ToUpperInvariant()}</size></b>\n{arma.Nombre}";
            sacar = () =>
            {
                var antes = maniqui;
                var lineas = Mathf.RoundToInt(((RectTransform)transform).sizeDelta.y * Mathf.Min(Screen.width, Screen.height) / 1080f);
                maniqui = Maniqui.Tomar(personaje, arma, camuflaje, color, Mathf.Clamp(lineas, 256, LineasComoMucho));
                if (antes != null)
                    antes.Soltar();
                cuerpo.texture = maniqui.Imagen;
                cuerpo.enabled = true;
            };
            if (isActiveAndEnabled)
                sacar();
        }

        void OnEnable() => sacar?.Invoke();

        // Debajo de otra pantalla no se ve: que el teléfono no lo dibuje.
        void LateUpdate()
        {
            if (maniqui != null)
                maniqui.Tapado = Escenario.Tapa(transform);
        }

        void OnDisable()
        {
            if (maniqui != null)
                maniqui.Soltar();
            maniqui = null;
        }

        /// <summary>Silueta oscura para un sitio libre.</summary>
        public void HacerEstatua()
        {
            Vestir(CatalogoPersonajes.Todos[0], CatalogoArmas.Todas[0], null, null);
            cuerpo.color = Estatua;
        }

        /// <summary>Encuadra solo la cabeza y los hombros.</summary>
        /// <param name="proporcion">Ancho entre alto del hueco donde va.</param>
        public static void Retratar(RawImage imagen, DatosPersonaje personaje, float proporcion)
        {
            var (ancho, alto) = (Mathf.Min(1f, proporcion / ProporcionDeCara), Mathf.Min(1f, ProporcionDeCara / proporcion));
            imagen.texture = Resources.Load<Texture2D>("Caras/" + personaje.Modelo);
            imagen.uvRect = new Rect(0.5f - ancho / 2f, 0.5f - alto / 2f, ancho, alto);
        }

        /// <summary>Un trozo del dibujo de un camuflaje.</summary>
        /// <param name="proporcion">Ancho entre alto del hueco donde va.</param>
        public static void Muestra(RawImage imagen, DatosCamuflaje camuflaje, float proporcion)
        {
            const float alto = 0.105f;
            var ancho = alto * proporcion / ProporcionDeFoto;
            imagen.material = Camuflado(camuflaje);
            imagen.uvRect = new Rect(0.5f - ancho / 2f, 0.5f - alto / 2f, ancho, alto);
            // El material aclara el dibujo según lo claro que sea lo que hay debajo.
            imagen.color = new Color(0.42f, 0.42f, 0.42f);
        }

        static Material Camuflado(DatosCamuflaje camuflaje)
        {
            if (camuflaje == null)
                return null;
            if (camuflados.TryGetValue(camuflaje, out var hecho))
                return hecho;
            hecho = new Material(Resources.Load<Material>("Camuflajes/foto"));
            var delArma = camuflaje.Material;
            hecho.SetTexture("_Patron", delArma.GetTexture("_Patron"));
            foreach (var medida in new[] { "_Metros", "_Fuerza", "_Late" })
                hecho.SetFloat(medida, delArma.GetFloat(medida));
            hecho.SetVector("_Luz", delArma.GetVector("_Luz"));
            return camuflados[camuflaje] = hecho;
        }

        RawImage Capa(string nombre)
        {
            var capa = new GameObject(nombre, typeof(RawImage)).GetComponent<RawImage>();
            ConstructorUI.Estirar(capa.gameObject, transform);
            capa.raycastTarget = false;
            return capa;
        }
    }

    /// <summary>Botones circulares y transparentes para la partida: dejan ver la cámara que hay detrás.</summary>
    public static class BotonRedondo
    {
        public static readonly Color Relleno = new(0.03f, 0.04f, 0.05f, 0.26f);
        static readonly Color Trazo = new(1f, 1f, 1f, 0.55f);
        static readonly Color Dibujo = new(1f, 1f, 1f, 0.85f);

        /// <summary>Devuelve el círculo, que es lo que recibe el toque.</summary>
        public static Image Crear(Transform padre, string nombre, string icono, float diametro)
        {
            var circulo = Pieza(padre, nombre, "circulo", Relleno, Vector2.zero, Vector2.one);
            circulo.rectTransform.sizeDelta = Vector2.one * diametro;
            circulo.raycastTarget = true;
            Pieza(circulo.transform, "Aro", "aro", Trazo, Vector2.zero, Vector2.one);
            Pieza(circulo.transform, "Icono", icono, Dibujo, new Vector2(0.25f, 0.33f), new Vector2(0.75f, 0.83f));

            var texto = new GameObject("Texto", typeof(Text)).GetComponent<Text>();
            var rect = ConstructorUI.Estirar(texto.gameObject, circulo.transform);
            rect.anchorMin = new Vector2(0f, 0.14f);
            rect.anchorMax = new Vector2(1f, 0.36f);
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            texto.text = nombre;
            texto.fontSize = Mathf.Max(20, Mathf.RoundToInt(diametro * 0.11f));
            texto.fontStyle = FontStyle.Bold;
            texto.alignment = TextAnchor.MiddleCenter;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.color = Dibujo;
            texto.raycastTarget = false;
            return circulo;
        }

        static Image Pieza(Transform padre, string nombre, string imagen, Color color, Vector2 desde, Vector2 hasta)
        {
            var pieza = new GameObject(nombre, typeof(Image)).GetComponent<Image>();
            var rect = ConstructorUI.Estirar(pieza.gameObject, padre);
            rect.anchorMin = desde;
            rect.anchorMax = hasta;
            pieza.sprite = Imagenes.Buscar("Iconos/" + imagen);
            pieza.color = color;
            pieza.raycastTarget = false;
            return pieza;
        }
    }
}
