using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Suaviza el movimiento de un rival: llega unas diez veces por segundo y a destiempo, y se dibuja en cada fotograma.
    /// Se muestra un poco atrasado para tener siempre dos posiciones reales entre las que moverse.
    /// </summary>
    public sealed class RastroRival
    {
        const float Atraso = 0.15f;

        // Sin noticias, sigue un momento en la misma dirección y luego se para.
        const float SeguirSinNoticias = 0.25f;
        const int Vuelta = 65536;

        readonly List<(float hora, Movimiento m)> puntos = new();
        ushort ultimoReloj;
        float horaDeEnvio;
        float desfase;

        public bool Hay => puntos.Count > 0;

        /// <summary>Cuándo llegó lo último, para esconder a quien perdió la conexión.</summary>
        public float UltimaNoticia { get; private set; }

        public void Anotar(Movimiento m, float ahora)
        {
            var paso = Hay ? (ushort)(m.reloj - ultimoReloj) : 0;
            // Más de media vuelta es un mensaje viejo que llegó tarde.
            if (Hay && (paso == 0 || paso > Vuelta / 2) && ahora - UltimaNoticia < 5f)
                return;

            // Tras un corte largo o una reaparición no hay que verlo cruzar el mapa.
            var corte = !Hay || ahora - UltimaNoticia > 1f || puntos[^1].m.reapariciones != m.reapariciones;
            horaDeEnvio += paso / 1000f;
            if (corte)
            {
                puntos.Clear();
                desfase = ahora - horaDeEnvio;
            }
            // El mensaje que menos tardó marca el ritmo; si la red empeora, se adapta despacio.
            desfase = Mathf.Min(desfase + 0.002f, ahora - horaDeEnvio);
            ultimoReloj = m.reloj;
            UltimaNoticia = ahora;
            puntos.Add((horaDeEnvio, m));
            if (puntos.Count > 12)
                puntos.RemoveAt(0);
        }

        /// <summary>Dónde dibujarlo ahora.</summary>
        /// <param name="velocidad">En metros por segundo, para elegir la animación.</param>
        public Movimiento Ver(float ahora, out Vector3 velocidad)
        {
            velocidad = Vector3.zero;
            var hora = ahora - desfase - Atraso;
            var i = puntos.Count - 1;
            while (i > 0 && puntos[i].hora > hora)
                i--;
            if (puntos.Count == 1 || hora <= puntos[0].hora)
                return puntos[i].m;

            // Entre dos posiciones reales, o más allá de la última si aún no llega la siguiente.
            var desde = Mathf.Min(i, puntos.Count - 2);
            var ((h0, a), (h1, b)) = (puntos[desde], puntos[desde + 1]);
            var tope = i == desde ? h1 : h1 + SeguirSinNoticias;
            var parte = (Mathf.Min(hora, tope) - h0) / Mathf.Max(h1 - h0, 0.001f);
            if (hora < tope)
                velocidad = (b.posicion - a.posicion) / Mathf.Max(h1 - h0, 0.001f);

            var visto = i == desde ? a : b;
            visto.posicion = Vector3.LerpUnclamped(a.posicion, b.posicion, parte);
            visto.giro = a.giro + Mathf.DeltaAngle(a.giro, b.giro) * Mathf.Clamp01(parte);
            visto.altura = Mathf.Lerp(a.altura, b.altura, parte);
            return visto;
        }
    }
}
