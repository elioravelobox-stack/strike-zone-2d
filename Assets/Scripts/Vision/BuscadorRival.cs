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
        // Lo que sigue contando un acierto si en el siguiente análisis no se ve al rival, por ejemplo al moverse.
        const float SegundosMinimosValido = 0.6f;

        // Parte del parecido que se conserva de un análisis al siguiente, para que el nombre no salte de uno a otro.
        const float Memoria = 0.5f;

        // Cuánto más debe parecerse a un eliminado que a cualquier vivo para no contar el disparo.
        const float VentajaDeEliminado = 2f;

        static readonly float[] Ampliaciones = { 1f, 2f, 4f };

        // Parte de la imagen que ocupa el cuerpo: por debajo conviene ampliar más, y por encima, menos.
        const float CuerpoPequeno = 0.4f;
        const float CuerpoGrande = 0.9f;

        // Lo que puede temblar la mano, en píxeles de la imagen sin ampliar. Son unos 0,7 grados.
        const float MargenDePulso = 6f;

        readonly Color32[] imagen = new Color32[DetectorPersonas.Lado * DetectorPersonas.Lado];
        readonly Dictionary<string, float> parecidos = new();
        IDetectorPersonas detector;
        Func<Color32[], float, bool> fotografiar;
        Func<EstadoSala> leerSala;
        string yoId;
        string rivalId;
        float validoHasta;
        int nivel;
        bool ocupado;

        /// <summary>Id del rival vivo que está en la mira, o null.</summary>
        public string RivalId => Time.unscaledTime < validoHasta ? rivalId : null;

        /// <summary>Cuánto tardó el último análisis, para saber si el teléfono va sobrado.</summary>
        public int Milisegundos { get; private set; }

        /// <summary>Cuánto se amplía ahora el centro de la imagen.</summary>
        public float Ampliacion => Ampliaciones[nivel];

        /// <param name="fotografiar">Copia el centro de la cámara con esa ampliación. Devuelve false si aún no hay imagen.</param>
        public void Iniciar(IDetectorPersonas detector, Func<Color32[], float, bool> fotografiar,
            Func<EstadoSala> leerSala, string yoId)
        {
            this.detector = detector;
            this.fotografiar = fotografiar;
            this.leerSala = leerSala;
            this.yoId = yoId;
        }

        void Update()
        {
            if (!ocupado && detector != null)
                Buscar();
        }

        async void Buscar()
        {
            ocupado = true;
            try
            {
                if (!fotografiar(imagen, Ampliacion))
                    return;

                var inicio = Time.unscaledTime;
                var persona = await detector.BuscarEnCentroAsync(imagen, MargenDePulso * Ampliacion);
                if (this == null)
                    return;
                var duracion = Time.unscaledTime - inicio;
                Milisegundos = Mathf.RoundToInt(duracion * 1000f);
                nivel = SiguienteNivel(nivel, persona?.height / DetectorPersonas.Lado);

                if (persona == null)
                {
                    parecidos.Clear();
                    return;
                }
                var rival = Reconocer(imagen, persona.Value, leerSala(), yoId, parecidos);
                if (rival == null)
                {
                    validoHasta = 0f;
                    return;
                }

                rivalId = rival.id;
                // En teléfonos lentos el acierto dura hasta que llegue el siguiente análisis.
                validoHasta = Time.unscaledTime + Mathf.Max(SegundosMinimosValido, duracion * 2f);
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

            // Pecho: el centro del recuadro, por debajo de la cabeza y por encima de la cintura.
            var pecho = new RectInt(
                (int)(persona.x + persona.width * 0.3f), (int)(persona.y + persona.height * 0.22f),
                Mathf.Max((int)(persona.width * 0.4f), 2), Mathf.Max((int)(persona.height * 0.25f), 2));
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
    }
}
