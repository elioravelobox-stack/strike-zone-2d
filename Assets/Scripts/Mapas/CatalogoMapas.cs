using System;
using LightWars.Combate;
using LightWars.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightWars.Mapas
{
    /// <summary>Un mapa que se puede elegir. La clave va en minúsculas y sin espacios, como pide 11_mapas_nuevos.sql.</summary>
    public sealed class DatosMapa
    {
        public string Clave { get; }
        public string Nombre { get; }
        public string Descripcion { get; }
        /// <summary>De qué es el suelo, para el sonido de los pasos.</summary>
        public string Suelo { get; }

        /// <summary>El único tipo de arma que vale ahí. Null si vale cualquiera. En las salas lo hace cumplir 13_armas_y_camuflajes.sql.</summary>
        public string SoloTipo { get; }

        public DatosMapa(string clave, string nombre, string descripcion, string suelo, string soloTipo = null)
        {
            (Clave, Nombre, Descripcion, Suelo) = (clave, nombre, descripcion, suelo);
            SoloTipo = soloTipo;
        }

        public bool Admite(DatosArma arma) => SoloTipo == null || arma.Tipo == SoloTipo;

        /// <summary>La que lleva equipada, si ahí vale. Si no, la más sencilla de las que valen.</summary>
        public DatosArma ArmaPara(DatosArma suya) => Admite(suya) ? suya : Array.Find(CatalogoArmas.Todas, Admite);
    }

    public static class CatalogoMapas
    {
        public static readonly DatosMapa[] Todos =
        {
            new("templo", "Templo en la selva", "Una pirámide con túnel, casas en ruinas y columnas entre los árboles.", "piedra"),
            new("puerto", "Puerto de noche", "Un muelle entre dos barcos, con contenedores, una grúa y dos almacenes.", "cemento"),
            new("desierto", "Ciudad del desierto", "Calles de arena con casas a las que se sube, un mercado y un puente entre azoteas.", "arena"),
            new("nevado", "Valle nevado", "Solo con fusiles de francotirador. Campo abierto con dos lomas, un lago helado y poco con que cubrirse.", "nieve", CatalogoArmas.Francotirador)
        };

        /// <summary>Así se llama en la app la partida con cámara.</summary>
        public const string ModoReal = "Modo real";

        /// <summary>Null si esta versión todavía no tiene ese mapa.</summary>
        public static DatosMapa Buscar(string clave) => Array.Find(Todos, m => m.Clave == clave);

        /// <summary>Dónde se juega en una sala, para enseñarlo. El mapa va vacío si es con cámara.</summary>
        public static string NombreDeSala(string mapa, string modo = null) => string.IsNullOrEmpty(mapa) ? ModoReal
            : (Buscar(mapa)?.Nombre ?? "Mapa nuevo") + (modo == "escuadras" ? "  ·  Escuadras" : "");
    }

    /// <summary>Lo que se ve mientras se carga un mapa.</summary>
    public sealed class TelonMapa : MonoBehaviour
    {
        const float SegundosDeFundido = 0.35f;

        CanvasGroup grupo;
        bool subiendo;

        public static TelonMapa Bajar(DatosMapa mapa)
        {
            var telon = new GameObject("TelonMapa", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup)).AddComponent<TelonMapa>();
            telon.grupo = telon.GetComponent<CanvasGroup>();
            var lienzo = telon.GetComponent<Canvas>();
            lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
            lienzo.sortingOrder = 20;
            telon.gameObject.AddComponent<EscalaLienzo>();
            var fondo = new GameObject("Fondo", typeof(Image)).GetComponent<Image>();
            ConstructorUI.Estirar(fondo.gameObject, telon.transform);
            fondo.color = Color.black;
            Escenario.Crear(telon.transform, "mapa_" + mapa.Clave);
            Letrero(telon.transform, mapa.Nombre, 78, 150f);
            Letrero(telon.transform, "Cargando el mapa...", 36, 76f);
            return telon;
        }

        static void Letrero(Transform padre, string contenido, int tamano, float alto)
        {
            var texto = new GameObject("Texto", typeof(Text), typeof(Shadow)).GetComponent<Text>();
            var rect = texto.rectTransform;
            rect.SetParent(padre, false);
            (rect.anchorMin, rect.anchorMax, rect.pivot) = (Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f));
            rect.offsetMin = new Vector2(110f, alto);
            rect.offsetMax = new Vector2(-110f, alto + tamano * 1.3f);
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            (texto.text, texto.fontSize, texto.fontStyle, texto.color) = (contenido, tamano, FontStyle.Bold, Color.white);
        }

        public void Subir() => subiendo = true;

        void Update()
        {
            if (!subiendo)
                return;
            // El primer fotograma del mapa tarda: no cuenta para el fundido.
            grupo.alpha -= Mathf.Min(Time.unscaledDeltaTime, 0.05f) / SegundosDeFundido;
            if (grupo.alpha <= 0f)
                Destroy(gameObject);
        }
    }
}
