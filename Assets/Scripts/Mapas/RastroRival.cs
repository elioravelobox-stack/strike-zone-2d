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
        const float Atraso = 0.18f;
        // Cuánto se puede corregir el reloj, en segundos por segundo. De golpe, al rival se le vería dar tirones.
        const float CorreccionDelReloj = 0.08f;

        // Sin noticias, sigue un momento en la misma dirección y luego se para.
        const float SeguirSinNoticias = 0.25f;
        const int Vuelta = 65536;

        readonly List<(float hora, Movimiento m)> puntos = new();
        ushort ultimoReloj;
        float horaDeEnvio;
        float desfase;
        // El desfase con el que se dibuja, que persigue al medido poco a poco.
        float desfaseVisto;
        float ultimaVista;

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
                desfase = desfaseVisto = ahora - horaDeEnvio;
                ultimaVista = ahora;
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
            desfaseVisto = Mathf.MoveTowards(desfaseVisto, desfase, (ahora - ultimaVista) * CorreccionDelReloj);
            ultimaVista = ahora;
            var hora = ahora - desfaseVisto - Atraso;
            var i = puntos.Count - 1;
            while (i > 0 && puntos[i].hora > hora)
                i--;
            if (puntos.Count == 1 || hora <= puntos[0].hora)
                return puntos[i].m;

            // Entre dos posiciones reales, o más allá de la última si aún no llega la siguiente.
            var desde = Mathf.Min(i, puntos.Count - 2);
            var ((h0, a), (h1, b)) = (puntos[desde], puntos[desde + 1]);
            var tope = i == desde ? h1 : h1 + SeguirSinNoticias;
            var tramo = Mathf.Max(h1 - h0, 0.001f);
            var parte = (Mathf.Min(hora, tope) - h0) / tramo;
            var recta = (b.posicion - a.posicion) / tramo;
            var visto = i == desde ? a : b;
            if (i == desde)
            {
                // Una curva que pasa por los puntos reales sin esquinas: con rectas se le ve dar tirones al cambiar de rumbo.
                var (va, vb) = (RapidezEn(desde, recta), RapidezEn(desde + 1, recta));
                var (p2, p3) = (parte * parte, parte * parte * parte);
                visto.posicion = (2f * p3 - 3f * p2 + 1f) * a.posicion + (p3 - 2f * p2 + parte) * tramo * va
                    + (3f * p2 - 2f * p3) * b.posicion + (p3 - p2) * tramo * vb;
                velocidad = Vector3.Lerp(va, vb, parte);
            }
            else
            {
                visto.posicion = Vector3.LerpUnclamped(a.posicion, b.posicion, parte);
                if (hora < tope)
                    velocidad = recta;
            }
            visto.giro = a.giro + Mathf.DeltaAngle(a.giro, b.giro) * Mathf.Clamp01(parte);
            visto.altura = Mathf.Lerp(a.altura, b.altura, parte);
            return visto;
        }

        // La que llevaba en un punto, según el anterior y el siguiente.
        Vector3 RapidezEn(int i, Vector3 recta)
        {
            if (i == 0 || i == puntos.Count - 1)
                return recta;
            var ((h0, a), (h1, b)) = (puntos[i - 1], puntos[i + 1]);
            var media = (b.posicion - a.posicion) / Mathf.Max(h1 - h0, 0.001f);
            // Si frenó en seco o chocó, que la curva no se pase de largo.
            return Vector3.ClampMagnitude(media, recta.magnitude * 2f);
        }
    }
}
