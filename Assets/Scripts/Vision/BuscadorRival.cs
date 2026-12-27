using System;
using System.Collections.Generic;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Mira continuamente el centro de la cámara y dice a qué rival se apunta:
    /// primero busca una persona y luego compara el color de su camiseta. Para alcanzar lejos amplía el
    /// centro de la imagen, y se queda en la ampliación en la que mejor se ve a quien está en la mira.
    /// </summary>
    public sealed class BuscadorRival : MonoBehaviour
    {
        // Medir el movimiento en cada fotograma sería mucho trabajo para un teléfono sencillo.
        const float SegundosEntreMovimientos = 0.1f;

        // Parte del parecido que se conserva de un análisis al siguiente, para que el nombre no salte de uno a otro.
        const float Memoria = 0.5f;

        // Cuánto más debe parecerse a un eliminado que a cualquier vivo para no contar el disparo.
        const float VentajaDeEliminado = 2f;

        // Con menos, la ropa no tiene nada que ver con el color que eligió ese jugador. Y si hay que aclarar la imagen
        // más que esto, está tan oscura que el color no dice nada.
        const float ParecidoMinimo = 0.06f;
        const float AclaradoSinColor = 5.5f;

        static readonly float[] Ampliaciones = { 1f, 2f, 4f };

        // Parte de la imagen que ocupa el cuerpo: por debajo conviene ampliar más, y por encima, menos.
        const float CuerpoPequeno = 0.4f;
        const float CuerpoGrande = 0.9f;

        // Lo que puede temblar la mano, en píxeles de la imagen sin ampliar. Son unos 0,7 grados.
        const float MargenDePulso = 6f;

        readonly Color32[] imagen = new Color32[DetectorPersonas.Lado * DetectorPersonas.Lado];
        readonly Dictionary<string, float> parecidos = new();
        readonly PersonaEnMira mira = new();
        IDetectorPersonas detector;
        Func<Color32[], float, bool> fotografiar;
        Func<Vector2?> medirMovimiento;
        Func<EstadoSala> leerSala;
        string yoId;
        string rivalId;
        float proximoMovimiento;
        int nivel;
        bool ocupado;

        /// <summary>Id del rival vivo que está en la mira, o null.</summary>
        public string RivalId => mira.Hay(Time.unscaledTime) ? rivalId : null;

        /// <summary>Cuánto tardó el último análisis, para saber si el teléfono va sobrado.</summary>
        public int Milisegundos { get; private set; }

        /// <summary>Cuánto se amplía ahora el centro de la imagen.</summary>
        public float Ampliacion => Ampliaciones[nivel];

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
                nivel = SiguienteNivel(nivel, persona?.caja.height / DetectorPersonas.Lado);

                if (persona == null)
                {
                    parecidos.Clear();
                    mira.NoVer(Time.unscaledTime);
                    return;
                }
                var (caja, confianza) = persona.Value;
                var rival = Reconocer(imagen, caja, leerSala(), yoId, parecidos);
                if (rival == null)
                    mira.Olvidar();
                else if (mira.Ver(caja, confianza, DetectorPersonas.Lado, ampliacion,
                    VaDeSuColor(imagen, caja, rival), duracion, Time.unscaledTime))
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
        /// <param name="cuerpo">Parte del alto de la imagen que ocupa la persona, o null si no se vio a nadie.</param>
        public static int SiguienteNivel(int nivel, float? cuerpo)
        {
            // Nadie en la mira: se alternan las dos primeras, que juntas ven a cualquiera de cerca y de lejos.
            if (cuerpo == null)
                return nivel == 1 ? 0 : 1;
            if (cuerpo < CuerpoPequeno)
                return Mathf.Min(nivel + 1, Ampliaciones.Length - 1);
            return cuerpo > CuerpoGrande ? Mathf.Max(nivel - 1, 0) : nivel;
        }

        void OnDestroy()
        {
            // Si hay un análisis en marcha, él mismo libera el detector al acabar.
            if (!ocupado)
                detector?.Dispose();
        }

        /// <summary>
        /// Rival vivo al que más se parece esa persona. Siempre elige a uno, aunque la luz engañe con el color:
        /// solo devuelve null si no queda nadie vivo o si está claro que es un jugador ya eliminado.
        /// </summary>
        /// <param name="parecidos">Lo que se parecía a cada uno en los análisis anteriores. Se actualiza.</param>
        public static JugadorSala Reconocer(Color32[] imagen, Rect persona, EstadoSala sala, string yoId,
            Dictionary<string, float> parecidos)
        {
            if (sala == null)
                return null;

            var rivales = Array.FindAll(sala.jugadores, j => j.id != yoId);
            // En un 1 contra 1 cualquier persona es el rival: el color no hace falta.
            if (rivales.Length == 1)
                return rivales[0].Vivo ? rivales[0] : null;

            var pecho = Pecho(persona);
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
            return deEliminado > deVivo * VentajaDeEliminado ? null : vivo;
        }

        /// <summary>False si se ve bien el color y no es el suyo: quizá no es una persona, o es otra.</summary>
        public static bool VaDeSuColor(Color32[] imagen, Rect persona, JugadorSala rival) =>
            Recorte.Aclarado(imagen) > AclaradoSinColor || ColorRopa.Buscar(rival.color)
                .Parecido(imagen, DetectorPersonas.Lado, Pecho(persona), Recorte.CorregirLuz(imagen)) >= ParecidoMinimo;

        // El centro del recuadro, por debajo de la cabeza y por encima de la cintura.
        static RectInt Pecho(Rect persona) => new(
            (int)(persona.x + persona.width * 0.3f), (int)(persona.y + persona.height * 0.22f),
            Mathf.Max((int)(persona.width * 0.4f), 2), Mathf.Max((int)(persona.height * 0.25f), 2));
    }
}
