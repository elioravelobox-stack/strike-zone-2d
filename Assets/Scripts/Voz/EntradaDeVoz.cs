using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Voz
{
    /// <summary>
    /// Prepara lo que oye el micrófono antes de enviarlo: quita los golpes graves, iguala el volumen de quien habla bajo con el de quien
    /// grita y decide qué es voz. Guarda lo justo de antes de cada frase para que no se pierda la primera sílaba. No espera a que callen los
    /// demás: se puede hablar encima de otro igual que en persona.
    /// </summary>
    public sealed class EntradaDeVoz
    {
        // Se mira por trozos de dos centésimas: un paquete entero es demasiado para acertar dónde empieza una palabra.
        const int Trozo = PaqueteDeVoz.Hercios / 50;
        const float SegundosPorTrozo = 0.02f;
        // Lo que sube el sonido sobre el ruido del sitio para que cuente como voz. Para seguir hablando basta con menos.
        const float VecesParaEmpezar = 2.8f, VecesParaSeguir = 1.8f;
        const float VozMinima = 70f, SeguirMinimo = 45f;
        // Lo que vuelve a entrar del altavoz cuando el teléfono quita el eco, respecto a lo que suena. Con los demás callados o el volumen
        // bajo casi no cuenta, y en medio de otras voces basta con hablar normal.
        const float SeCuela = 0.035f * short.MaxValue;
        // Entre palabra y palabra no se corta.
        const float SegundosDeCola = 0.7f;
        const int PaquetesDeAntes = 2;
        // El volumen al que se lleva a todo el mundo, y lo que se le puede subir a quien habla bajo o lejos.
        const float Objetivo = 3600f;
        const float SubeComoMucho = 12f, BajaComoMucho = 0.3f;
        // Entre palabras no se sube el ruido de la habitación.
        const float EntrePalabras = 0.35f;
        const float Techo = 24000f;

        readonly Queue<short[]> antes = new();
        // Filtro que deja fuera lo que hay por debajo de la voz: golpes, viento y el roce de la mano.
        float x1, x2, y1, y2;
        readonly float b0, b1, b2, a1, a2;
        float ruido = 60f;
        float nivel = Objetivo / 4f;
        float ganancia = 1f;
        float cola;
        int seguidos;

        /// <summary>Ahora mismo está diciendo algo.</summary>
        public bool Habla => cola > 0f;
        /// <summary>Por cuánto está multiplicando el volumen.</summary>
        public float Ganancia => ganancia;

        public EntradaDeVoz(float corte = 110f)
        {
            var w = 2f * Mathf.PI * corte / PaqueteDeVoz.Hercios;
            var (cos, alfa) = (Mathf.Cos(w), Mathf.Sin(w) / (2f * 0.707f));
            var a0 = 1f + alfa;
            (b0, b1, b2) = ((1f + cos) / 2f / a0, -(1f + cos) / a0, (1f + cos) / 2f / a0);
            (a1, a2) = (-2f * cos / a0, (1f - alfa) / a0);
        }

        /// <param name="voz">Un paquete recién salido del micrófono. Se cambia por dentro.</param>
        /// <param name="salen">Aquí se añaden los que hay que enviar ahora: ninguno, este, o este y los de antes.</param>
        /// <param name="otros">Lo fuerte que suenan las voces de los demás por el altavoz del teléfono, de 0 a 1.</param>
        public void Tratar(short[] voz, List<short[]> salen, float otros = 0f)
        {
            var hablaba = Habla;
            for (var i = 0; i + Trozo <= voz.Length; i += Trozo)
                TratarTrozo(voz, i, otros * SeCuela);
            if (!Habla && !hablaba)
            {
                antes.Enqueue(voz);
                if (antes.Count > PaquetesDeAntes)
                    antes.Dequeue();
                return;
            }
            salen.AddRange(antes);
            antes.Clear();
            salen.Add(voz);
        }

        void TratarTrozo(short[] voz, int desde, float eco)
        {
            var fuerza = 0f;
            for (var i = desde; i < desde + Trozo; i++)
            {
                float x = voz[i];
                var y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                (x2, x1, y2, y1) = (x1, x, y1, y);
                fuerza += y * y;
                voz[i] = (short)Mathf.Clamp(y, short.MinValue, short.MaxValue);
            }
            fuerza = Mathf.Sqrt(fuerza / Trozo);

            var suenanOtros = eco > SeguirMinimo;
            var suena = fuerza > (Habla ? Mathf.Max(SeguirMinimo, ruido * VecesParaSeguir, eco * 0.7f) : Mathf.Max(VozMinima, ruido * VecesParaEmpezar, eco));
            // Un chasquido suelto no es una palabra.
            seguidos = suena ? seguidos + 1 : 0;
            cola = suena && (Habla || seguidos >= 2) ? SegundosDeCola : Mathf.Max(0f, cola - SegundosPorTrozo);
            // El ruido del sitio es lo más bajo que se oye: baja deprisa y sube despacio, más todavía mientras se habla. Las voces de los demás
            // no cuentan como ruido del sitio.
            ruido = Mathf.Clamp(fuerza < ruido ? Mathf.Lerp(ruido, fuerza, 0.2f) : ruido * (suenanOtros ? 1f : Habla ? 1.002f : 1.012f), 4f, 1500f);

            // Con otros sonando se sube con más calma, para no agrandar lo que se cuela del altavoz.
            if (suena)
                nivel = Mathf.Lerp(nivel, fuerza, fuerza > nivel ? 0.35f : suenanOtros ? 0.01f : 0.03f);
            var destino = Mathf.Clamp(Objetivo / Mathf.Max(nivel, 1f), BajaComoMucho, SubeComoMucho) * (suena ? 1f : EntrePalabras);
            // Baja en un trozo, para que un grito no sature, y sube con más calma.
            var antesDe = ganancia;
            ganancia = destino < ganancia && suena ? destino : Mathf.Lerp(ganancia, destino, suena ? 0.5f : 0.15f);
            for (var i = 0; i < Trozo; i++)
                voz[desde + i] = Redondear(voz[desde + i] * Mathf.Lerp(antesDe, ganancia, (i + 1f) / Trozo));
        }

        // Lo que se pasa del techo se dobla en vez de cortarse en seco.
        static short Redondear(float muestra)
        {
            var alto = Mathf.Abs(muestra);
            if (alto > Techo)
                muestra = Mathf.Sign(muestra) * (Techo + (alto - Techo) / (1f + (alto - Techo) / (short.MaxValue - Techo)));
            return (short)Mathf.Clamp(muestra, short.MinValue, short.MaxValue);
        }
    }
}
