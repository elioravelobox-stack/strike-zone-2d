using System;
using System.Collections.Generic;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Mira continuamente el centro de la cámara y dice a qué rival se apunta:
    /// primero busca una persona y luego compara su ropa con la que se registró en la sala, o su camiseta con el color
    /// que eligió si falta registrar a alguien. Amplía el centro de la imagen si está lejos,
    /// y la reduce si está cerca, para verla siempre entera y con sitio alrededor.
    /// </summary>
    public sealed class BuscadorRival : MonoBehaviour
    {
        // Medir el movimiento en cada fotograma sería mucho trabajo para un teléfono sencillo.
        const float SegundosEntreMovimientos = 0.1f;

        // Parte del parecido que se conserva de un análisis al siguiente, para que el nombre no salte de uno a otro.
        const float Memoria = 0.5f;

        // Cuánto más debe parecerse a un eliminado que a cualquier vivo para no contar el disparo.
        const float VentajaDeEliminado = 2f;

        // Si alguien insiste este tiempo en disparar a quien parece un eliminado, es que sigue vivo y su camiseta engaña:
        // quizá no es del color que eligió. Sin esto nadie podría quitarle vida. La pausa deja recargar sin empezar de nuevo.
        const float SegundosDeInsistencia = 1.5f;
        const float PausaDeInsistencia = 4f;

        // Con menos, la ropa no tiene nada que ver con el color que eligió ese jugador. Y si hay que aclarar la imagen
        // más que esto, está tan oscura que el color no dice nada.
        const float ParecidoMinimo = 0.06f;
        const float AclaradoSinColor = 5.5f;

        const float AmpliacionMinima = 0.3f;
        const float AmpliacionMaxima = 4f;

        // Parte de la imagen que debe ocupar el cuerpo. Entre los otros dos valores no se cambia nada.
        const float CuerpoIdeal = 0.42f;
        const float CuerpoPequeno = 0.3f;
        const float CuerpoGrande = 0.55f;

        // Lo que puede temblar la mano, en píxeles de la imagen sin ampliar. Son unos 0,7 grados.
        const float MargenDePulso = 6f;

        readonly Color32[] imagen = new Color32[DetectorPersonas.Lado * DetectorPersonas.Lado];
        readonly Dictionary<string, float> parecidos = new();
        readonly PersonaEnMira mira = new();
        readonly QuienEs quien = new();
        IDetectorPersonas detector;
        Func<Color32[], float, bool> fotografiar;
        Func<Vector2?> medirMovimiento;
        Func<EstadoSala> leerSala;
        string yoId;
        string rivalId;
        float proximoMovimiento;
        float primerDisparo;
        float ultimoDisparo = float.NegativeInfinity;
        bool pareceEliminado;
        bool gatilloNuevo = true;
        bool ocupado;

        /// <summary>Id del rival vivo que está en la mira, o null.</summary>
        public string RivalId => mira.Hay(Time.unscaledTime) ? rivalId : null;

        /// <summary>Cuánto tardó el último análisis, para saber si el teléfono va sobrado.</summary>
        public int Milisegundos { get; private set; }

        /// <summary>Cuánto se amplía ahora el centro de la imagen. Con menos de 1 se ve más de lo que cabe.</summary>
        public float Ampliacion { get; private set; } = 1f;

        /// <param name="fotografiar">Copia el centro de la cámara con esa ampliación. Devuelve false si aún no hay imagen.</param>
        /// <param name="medirMovimiento">Cuánto se movió la imagen desde la última llamada, en partes del cuadrado
        /// central, o null si no se sabe.</param>
        public void Iniciar(IDetectorPersonas detector, Func<Color32[], float, bool> fotografiar,
            Func<Vector2?> medirMovimiento, Func<EstadoSala> leerSala, string yoId)
        {
            this.detector = detector;
            this.fotografiar = fotografiar;
            this.medirMovimiento = medirMovimiento;
            this.leerSala = leerSala;
            this.yoId = yoId;
        }

        /// <summary>True si en la mira hay alguien que parece un eliminado y por eso los disparos no cuentan aún.</summary>
        public bool PareceEliminado => pareceEliminado && !Insiste;

        /// <summary>Por qué no cuentan los disparos a quien está en la mira, o "".</summary>
        public string Aviso => PareceEliminado ? "Parece eliminado. Si sigue vivo, insiste." : quien.Aviso;

        /// <summary>Llamar mientras no se dispara.</summary>
        public void SoltarGatillo() => gatilloNuevo = true;

        /// <summary>Llamar en cada disparo, dé a alguien o no.</summary>
        public void AnotarDisparo()
        {
            if (!pareceEliminado)
            {
                // Los tiros de más al eliminar a alguien no son insistir: irían a otro jugador que no está ahí.
                gatilloNuevo &= RivalId == null;
                return;
            }
            if (!gatilloNuevo)
                return;
            if (Time.unscaledTime - ultimoDisparo > PausaDeInsistencia)
                primerDisparo = Time.unscaledTime;
            ultimoDisparo = Time.unscaledTime;
        }

        bool Insiste => ultimoDisparo - primerDisparo >= SegundosDeInsistencia
            && Time.unscaledTime - ultimoDisparo <= PausaDeInsistencia;

        void Update()
        {
            if (detector == null)
                return;
            if (Time.unscaledTime >= proximoMovimiento)
                Seguir();
            if (!ocupado)
                Buscar();
        }

        void Seguir()
        {
            proximoMovimiento = Time.unscaledTime + SegundosEntreMovimientos;
            mira.Mover(medirMovimiento(), Time.unscaledTime);
        }

        async void Buscar()
        {
            ocupado = true;
            try
            {
                var ampliacion = Ampliacion;
                if (!fotografiar(imagen, ampliacion))
                    return;
                Seguir();
                mira.Fotografiar();

                var inicio = Time.unscaledTime;
                var persona = await detector.BuscarEnCentroAsync(imagen, MargenDePulso * ampliacion);
                if (this == null)
                    return;
                var duracion = Time.unscaledTime - inicio;
                Milisegundos = Mathf.RoundToInt(duracion * 1000f);
                Ampliacion = SiguienteAmpliacion(ampliacion, persona?.caja.size / DetectorPersonas.Lado);

                if (persona == null)
                {
                    pareceEliminado = false;
                    parecidos.Clear();
                    quien.Olvidar();
                    mira.NoVer(Time.unscaledTime);
                    return;
                }
                var (caja, confianza) = persona.Value;
                var sala = leerSala();
                JugadorSala rival;
                bool deSuColor;
                if (quien.Sirve(sala, yoId))
                {
                    pareceEliminado = false;
                    quien.Mirar(imagen, caja, ampliacion, sala, yoId);
                    (rival, deSuColor) = (quien.Rival, quien.VaDeSuColor);
                }
                else
                {
                    quien.Olvidar();
                    rival = Reconocer(imagen, caja, sala, yoId, parecidos, out pareceEliminado);
                    if (pareceEliminado && !Insiste)
                        rival = null;
                    deSuColor = rival != null && VaDeSuColor(imagen, caja, rival);
                }
                if (rival == null)
                    mira.Olvidar();
                else if (mira.Ver(caja, confianza, DetectorPersonas.Lado, ampliacion, deSuColor, duracion, Time.unscaledTime))
                    rivalId = rival.id;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                enabled = false;
            }
            finally
            {
                ocupado = false;
                if (this == null)
                    detector.Dispose();
            }
        }

        /// <summary>Qué ampliación usar en el próximo análisis.</summary>
        /// <param name="cuerpo">Parte del ancho y del alto de la imagen que ocupa la persona, o null si no se vio a nadie.</param>
        public static float SiguienteAmpliacion(float actual, Vector2? cuerpo)
        {
            // Nadie en la mira: se alternan estas dos, que juntas ven a cualquiera de cerca y de lejos.
            if (cuerpo == null)
                return Mathf.Approximately(actual, 1f) ? 2f : 1f;
            // Si se redujo, la cámara solo ocupa esa parte del alto; lo que sobresalga del cuerpo es su reflejo.
            var tamano = Mathf.Max(cuerpo.Value.x, Mathf.Min(cuerpo.Value.y, actual));
            if (tamano >= CuerpoPequeno && tamano <= CuerpoGrande)
                return actual;
            return Mathf.Clamp(actual * CuerpoIdeal / tamano, AmpliacionMinima, AmpliacionMaxima);
        }

        void OnDestroy()
        {
            // Si hay un análisis en marcha, él mismo libera el detector al acabar.
            if (!ocupado)
                detector?.Dispose();
        }

        /// <summary>
        /// Rival vivo al que más se parece esa persona por el color que eligió. Siempre elige a uno, aunque la luz engañe con el color:
        /// solo devuelve null si no queda nadie vivo.
        /// </summary>
        /// <param name="parecidos">Lo que se parecía a cada uno en los análisis anteriores. Se actualiza.</param>
        /// <param name="pareceEliminado">True si se parece mucho más a un jugador ya eliminado.</param>
        public static JugadorSala Reconocer(Color32[] imagen, Rect persona, EstadoSala sala, string yoId,
            Dictionary<string, float> parecidos, out bool pareceEliminado)
        {
            pareceEliminado = false;
            if (sala == null)
                return null;

            var rivales = Array.FindAll(sala.jugadores, j => j.id != yoId);
            // En un 1 contra 1 cualquier persona es el rival: el color no hace falta.
            if (rivales.Length == 1)
                return rivales[0].Vivo ? rivales[0] : null;

            var pecho = FirmaRopa.Pecho(persona);
            var luz = Recorte.CorregirLuz(imagen);

            JugadorSala vivo = null;
            var (deVivo, deEliminado) = (-1f, 0f);
            foreach (var rival in rivales)
            {
                var parecido = ColorRopa.Buscar(rival.color).Parecido(imagen, DetectorPersonas.Lado, pecho, luz);
                parecido += parecidos.GetValueOrDefault(rival.id) * Memoria;
                parecidos[rival.id] = parecido;

                if (!rival.Vivo)
                {
                    deEliminado = Mathf.Max(deEliminado, parecido);
                }
                else if (parecido > deVivo)
                {
                    deVivo = parecido;
                    vivo = rival;
                }
            }
            pareceEliminado = vivo != null && deEliminado > deVivo * VentajaDeEliminado;
            return vivo;
        }

        /// <summary>False si se ve bien el color y no es el suyo: quizá no es una persona, o es otra.</summary>
        public static bool VaDeSuColor(Color32[] imagen, Rect persona, JugadorSala rival) =>
            Recorte.Aclarado(imagen) > AclaradoSinColor || ColorRopa.Buscar(rival.color)
                .Parecido(imagen, DetectorPersonas.Lado, FirmaRopa.Pecho(persona), Recorte.CorregirLuz(imagen)) >= ParecidoMinimo;
    }
}
