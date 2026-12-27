using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Decide si de verdad hay una persona en la mira. El detector se equivoca a veces, sobre todo con poca luz,
    /// y tarda: cuando contesta, el jugador ya puede estar apuntando a otro sitio. Por eso se exige verla con claridad
    /// o dos veces seguidas, siempre con sitio alrededor, y se descuenta lo que se movió la cámara desde la foto.
    /// </summary>
    public sealed class PersonaEnMira
    {
        // Con esta confianza basta verla una vez. Si no llega, la de dos veces seguidas debe sumar la otra.
        const float ConfianzaSegura = 0.6f;
        const float ConfianzaDeDos = 1f;

        // De muy cerca no cabe entera ni alejándose, así que se admite más grande, pero vista con claridad y dos veces.
        const float AmpliacionDeCerca = 0.6f;
        const float TamanoDeCerca = 0.9f;

        // Lo que sigue contando aunque no llegue otro análisis, y si ya no se la ve o se perdió la cuenta del movimiento.
        const float SegundosMinimos = 0.5f;
        const float SegundosDeDuda = 0.25f;

        // Entre dos análisis seguidos una persona no cambia mucho de tamaño. Un error del detector, sí.
        const float CambioDeTamano = 1.7f;

        // Igual que LectorYolox: se admite rozar el borde del cuerpo. En partes de su ancho y de la imagen.
        const float Margen = 0.12f;
        const float MargenDePulso = 0.03f;

        // Todo en partes del cuadrado central de la cámara, con la mira en (0, 0), y hacia arriba en positivo.
        Rect cuerpo;
        Vector2 recorridoDeCuerpo;
        Vector2 recorrido;
        Vector2 recorridoDeFoto;
        bool perdidoDesdeFoto;
        float altoAnterior;
        float confianzaAnterior;
        float valeHasta;

        /// <summary>True mientras la mira esté sobre alguien.</summary>
        public bool Hay(float ahora)
        {
            if (ahora >= valeHasta)
                return false;
            var movido = recorrido - recorridoDeCuerpo;
            var margen = Mathf.Max(cuerpo.width * Margen, MargenDePulso);
            return movido.x + cuerpo.xMin - margen <= 0f && movido.x + cuerpo.xMax + margen >= 0f
                && movido.y + cuerpo.yMin - MargenDePulso <= 0f && movido.y + cuerpo.yMax + MargenDePulso >= 0f;
        }

        /// <summary>Anota cuánto se movió la imagen desde la última vez, o null si no se pudo saber.</summary>
        public void Mover(Vector2? avance, float ahora)
        {
            if (avance != null)
            {
                recorrido += avance.Value;
                return;
            }
            perdidoDesdeFoto = true;
            valeHasta = Mathf.Min(valeHasta, ahora + SegundosDeDuda);
        }

        /// <summary>Llamar al hacer la foto que se va a analizar, después de <see cref="Mover"/>.</summary>
        public void Fotografiar()
        {
            recorridoDeFoto = recorrido;
            perdidoDesdeFoto = false;
        }

        /// <summary>El detector no vio a nadie en la foto.</summary>
        public void NoVer(float ahora)
        {
            altoAnterior = 0f;
            valeHasta = Mathf.Min(valeHasta, ahora + SegundosDeDuda);
        }

        /// <summary>El detector vio a alguien en la foto. Devuelve si se le da por bueno.</summary>
        /// <param name="caja">Recuadro en la foto, en píxeles y desde arriba a la izquierda.</param>
        /// <param name="lado">Lado de la foto en píxeles.</param>
        /// <param name="deSuColor">False si la ropa no es del color que eligió el jugador. Puede ser que no lo respetara,
        /// así que no se descarta, pero se exige verla con claridad y dos veces.</param>
        /// <param name="duracion">Segundos que tardó el análisis.</param>
        public bool Ver(Rect caja, float confianza, int lado, float ampliacion, bool deSuColor, float duracion, float ahora)
        {
            var escala = 1f / (lado * ampliacion);
            // No se ve más alto que la cámara: lo que sobra es el reflejo.
            var alto = Mathf.Min(caja.height * escala, 1f);
            var repetida = altoAnterior > 0f && Mathf.Max(alto, altoAnterior) < Mathf.Min(alto, altoAnterior) * CambioDeTamano
                && confianza + confianzaAnterior >= ConfianzaDeDos;
            (altoAnterior, confianzaAnterior) = (alto, confianza);

            var clara = confianza >= ConfianzaSegura;
            var tamano = Mathf.Max(caja.width, caja.height) / lado;
            var deCerca = ampliacion < AmpliacionDeCerca;
            // Si llena la imagen no se sabe aún: BuscadorRival la reduce y vuelve a mirar.
            if (tamano > LectorYolox.TamanoFiable && (!deCerca || !clara || tamano > TamanoDeCerca))
                return false;
            var basta = deSuColor && !deCerca ? clara || repetida : repetida && (clara || deSuColor);
            if (!basta)
                return false;

            cuerpo = new Rect((caja.x - lado * 0.5f) * escala, (lado * 0.5f - caja.yMax) * escala,
                caja.width * escala, caja.height * escala);
            recorridoDeCuerpo = recorridoDeFoto;
            // En teléfonos lentos el acierto dura hasta que llegue el siguiente análisis.
            valeHasta = ahora + (perdidoDesdeFoto ? SegundosDeDuda : Mathf.Max(SegundosMinimos, duracion * 1.5f));
            return true;
        }

        public void Olvidar()
        {
            altoAnterior = 0f;
            valeHasta = 0f;
        }
    }
}
