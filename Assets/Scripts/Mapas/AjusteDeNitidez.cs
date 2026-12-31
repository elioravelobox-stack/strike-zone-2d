using LightWars.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightWars.Mapas
{
    /// <summary>
    /// Dibuja el mapa con los gráficos que se eligieron en Ajustes o, si se dejaron en automático, con los mejores que el teléfono aguanta
    /// sin perder fluidez. Los que encuentra se recuerdan para la próxima partida. Lo que se haya cambiado por separado en Ajustes manda
    /// sobre la calidad. Los botones y los textos no pierden nitidez.
    /// </summary>
    public sealed class AjusteDeNitidez : MonoBehaviour
    {
        /// <summary>El nivel que encontró el modo automático. Los de antes de la 0.22 se guardaban con otro nombre y sin la calidad máxima.</summary>
        public const string PrefNivel = "lightwars_nivel_automatico_2";
        const string PrefNivelAntiguo = "lightwars_nivel_automatico";
        const float SegundosPorMedida = 2f;
        const float CuadrosMinimos = 38f;
        // Con menos que esto se bajan dos niveles de una vez.
        const float CuadrosMuyPocos = 24f;
        // Más líneas que estas no se notan en una pantalla de teléfono, y cuestan mucho.
        const float LineasComoMucho = 1080f;
        // Si bajar no lo hace al menos así de más rápido, el freno no está en los puntos y no vale la pena.
        const float MejoraMinima = 1.04f;
        // Con menos memoria, el teléfono es de los justos: el automático no empieza por la calidad máxima.
        const int MegasParaLaMaxima = 5200;

        /// <summary>Todo lo que cambia de un nivel a otro.</summary>
        readonly struct Nivel
        {
            /// <summary>Parte de los puntos de la pantalla.</summary>
            public readonly float Puntos;
            /// <summary>Muestras por punto en los bordes.</summary>
            public readonly int Bordes;
            public readonly bool Relieve;
            /// <summary>Parte de las partículas que se dibuja.</summary>
            public readonly float Particulas;
            /// <summary>Veces que se dejan las texturas a la mitad.</summary>
            public readonly int Recorte;
            /// <summary>Metros hasta los que un personaje se ve con todo su detalle.</summary>
            public readonly float Detalle;
            /// <summary>Que los personajes echen su sombra.</summary>
            public readonly bool Sombras;
            /// <summary>Que el sol, el fuego y lo que brilla deslumbren un poco.</summary>
            public readonly bool Resplandor;

            public Nivel(float puntos, int bordes, bool relieve, float particulas, int recorte, float detalle, bool sombras = false, bool resplandor = false) =>
                (Puntos, Bordes, Relieve, Particulas, Recorte, Detalle, Sombras, Resplandor) = (puntos, bordes, relieve, particulas, recorte, detalle, sombras, resplandor);

            /// <summary>El mismo, con lo que cada uno haya cambiado por separado.</summary>
            public Nivel AlGusto()
            {
                bool Quiere(Gusto gusto, bool segunCalidad) => Preferencias.Leer(gusto) is var g && g < 0 ? segunCalidad : g > 0;
                return new Nivel(
                    Preferencias.Leer(Gusto.Resolucion) switch { 2 => 1f, 1 => 0.75f, 0 => 0.55f, _ => Puntos },
                    Preferencias.Leer(Gusto.Bordes) switch { 1 => 4, 0 => 1, _ => Bordes },
                    Quiere(Gusto.Relieve, Relieve),
                    Preferencias.Leer(Gusto.Particulas) switch { 2 => 1f, 1 => 0.4f, 0 => 0.08f, _ => Particulas },
                    Preferencias.Leer(Gusto.Texturas) switch { 1 => 0, 0 => 1, _ => Recorte },
                    Detalle, Quiere(Gusto.Sombras, Sombras), Quiere(Gusto.Resplandor, Resplandor));
            }
        }

        // De más a menos. Máxima, Alta, Media y Baja tienen que distinguirse a simple vista: los de en medio son para el automático.
        static readonly Nivel[] Niveles =
        {
            new(1f, 4, true, 1f, 0, 24f, true, true), new(1f, 4, true, 1f, 0, 18f, true), new(1f, 2, true, 1f, 0, 14f), new(0.85f, 2, true, 0.7f, 0, 14f),
            new(0.72f, 2, true, 0.5f, 0, 11f), new(0.65f, 1, false, 0.4f, 1, 9f), new(0.52f, 1, false, 0.2f, 1, 7f), new(0.45f, 1, false, 0.1f, 1, 5f)
        };
        const int NivelAlto = 1;
        const int NivelMedio = 4;
        const int NivelBajo = 6;

        static readonly int Resplandor = Shader.PropertyToID("_MapaResplandor");
        static readonly int Viveza = Shader.PropertyToID("_MapaViveza");

        Camera camara;
        Mapa mapa;
        UniversalRenderPipelineAsset dibujo;
        (float puntos, int bordes, float sombras, int nitidez) normal;
        int recorteNormal;
        int nivel;
        float inicio;
        float cuadrosAntes;
        int antes;
        int cuadros;
        bool anteriorLenta;
        bool terminado;

        /// <summary>En qué anda el modo automático en este teléfono, para contarlo en Ajustes.</summary>
        public static string Automatico
        {
            get
            {
                var nivel = Recordado;
                return nivel < NivelAlto ? "Máxima" : nivel < NivelMedio - 1 ? "Alta" : nivel < NivelBajo - 1 ? "Media" : "Baja";
            }
        }

        static int Recordado
        {
            get
            {
                if (PlayerPrefs.HasKey(PrefNivel))
                    return Mathf.Clamp(PlayerPrefs.GetInt(PrefNivel), 0, Niveles.Length - 1);
                // A quien ya tuvo que bajar antes no se le vuelve a empezar por lo más alto.
                var antiguo = PlayerPrefs.GetInt(PrefNivelAntiguo, 0);
                return antiguo > 0 ? Mathf.Min(antiguo + 1, Niveles.Length - 1) : SystemInfo.systemMemorySize >= MegasParaLaMaxima ? 0 : NivelAlto;
            }
        }

        public static void Poner(GameObject donde, Camera camara, Mapa mapa)
        {
            // Que no arranque hasta saber a quién ajusta.
            var estaba = donde.activeSelf;
            donde.SetActive(false);
            var ajuste = donde.AddComponent<AjusteDeNitidez>();
            (ajuste.camara, ajuste.mapa) = (camara, mapa);
            donde.SetActive(estaba);
        }

        void OnEnable()
        {
            dibujo = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            normal = (dibujo.renderScale, dibujo.msaaSampleCount, dibujo.shadowDistance, dibujo.mainLightShadowmapResolution);
            recorteNormal = QualitySettings.globalTextureMipmapLimit;
            Deslumbrar();
            Shader.SetGlobalFloat(Viveza, Preferencias.Leer(Gusto.Colores) > 0 ? 1f : 0f);
            terminado = Preferencias.Graficos != Graficos.Automaticos;
            Poner(Preferencias.Graficos switch
            {
                Graficos.Maximos => 0,
                Graficos.Altos => NivelAlto,
                Graficos.Medios => NivelMedio,
                Graficos.Bajos => NivelBajo,
                _ => Recordado
            });
            Medir();
        }

        void OnDisable()
        {
            (dibujo.renderScale, dibujo.msaaSampleCount, dibujo.shadowDistance, dibujo.mainLightShadowmapResolution) = normal;
            QualitySettings.globalTextureMipmapLimit = recorteNormal;
            Combate.Aura.Cantidad = 1f;
            Muneco.SombrasVivas = false;
            Shader.SetGlobalFloat(Resplandor, 0f);
        }

        void OnApplicationPause(bool pausado) => Medir();

        // El halo alrededor de lo que deslumbra y las esquinas algo más oscuras, como en una cámara. Solo se nota si está encendido.
        void Deslumbrar()
        {
            if (camara.GetComponent<Volume>() != null)
                return;
            var efecto = camara.gameObject.AddComponent<Volume>();
            (efecto.isGlobal, efecto.priority, efecto.sharedProfile) = (true, 10f, Resources.Load<VolumeProfile>("Efectos/Resplandor"));
        }

        void Poner(int nivel)
        {
            this.nivel = nivel;
            var datos = Niveles[nivel].AlGusto();
            dibujo.renderScale = datos.Puntos * Mathf.Min(1f, LineasComoMucho / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)));
            dibujo.msaaSampleCount = datos.Bordes;
            Combate.Aura.Cantidad = datos.Particulas;
            Mapa.ConRelieve = datos.Relieve;
            Muneco.Lejos = datos.Detalle;
            // Cambiarlo obliga a cargar otra vez las texturas: solo cuando toca.
            if (QualitySettings.globalTextureMipmapLimit != datos.Recorte)
                QualitySettings.globalTextureMipmapLimit = datos.Recorte;

            // El mapa trae su luz ya calculada: en vivo solo hacen sombra los personajes.
            var extra = camara.GetUniversalAdditionalCameraData();
            extra.renderShadows = datos.Sombras;
            mapa.ConSombras = datos.Sombras;
            Muneco.SombrasVivas = datos.Sombras;
            if (datos.Sombras)
                (dibujo.shadowDistance, dibujo.mainLightShadowmapResolution) = (Muneco.AlcanceDeSombras, nivel == 0 ? 2048 : 1024);
            // Solo el resplandor necesita guardar cuánto pasa de blanco cada punto.
            (camara.allowHDR, extra.renderPostProcessing) = (datos.Resplandor, datos.Resplandor);
            Shader.SetGlobalFloat(Resplandor, datos.Resplandor ? 1f : 0f);
        }

        void Recordar(int nivel)
        {
            Poner(nivel);
            PlayerPrefs.SetInt(PrefNivel, nivel);
        }

        void Medir() => (inicio, cuadros) = (Time.unscaledTime, 0);

        void Update()
        {
            if (terminado)
                return;
            cuadros++;
            var segundos = Time.unscaledTime - inicio;
            if (segundos < SegundosPorMedida)
                return;
            var porSegundo = cuadros / segundos;
            Medir();
            if (cuadrosAntes > 0f && porSegundo < cuadrosAntes * MejoraMinima)
            {
                Recordar(antes);
                terminado = true;
                return;
            }
            cuadrosAntes = 0f;
            // Un tirón suelto, como el de abrir el mapa, no cuenta: hacen falta dos medidas lentas seguidas.
            var lenta = porSegundo < Mathf.Min(CuadrosMinimos, Preferencias.Cuadros * 0.8f);
            var seguidas = lenta && anteriorLenta;
            anteriorLenta = lenta;
            if (!seguidas || nivel == Niveles.Length - 1)
                return;
            (cuadrosAntes, antes) = (porSegundo, nivel);
            Recordar(Mathf.Min(nivel + (porSegundo < CuadrosMuyPocos ? 2 : 1), Niveles.Length - 1));
        }
    }
}
