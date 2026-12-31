using System;

namespace LightWars.Voz
{
    /// <summary>
    /// Lo que ha llegado de la voz de alguien y aún no ha sonado. Con buena red suena casi al momento; si llega a tirones, espera un poco
    /// más antes de cada frase para no cortarla, y si se le acumula habla algo más deprisa hasta ponerse al día.
    /// </summary>
    public sealed class ColaDeVoz
    {
        const int Hz = PaqueteDeVoz.Hercios;
        const int ReservaMinima = Hz * 16 / 100, ReservaMaxima = Hz * 60 / 100;
        const int SubeReserva = Hz * 7 / 100, BajaReserva = Hz * 2 / 100;
        // A partir de aquí ya no merece la pena oírlo: se salta al final.
        const int Demasiado = Hz * 16 / 10;
        // Sin noticias durante este tiempo, lo siguiente es otra frase y no un tirón de la red.
        const float SegundosEntreFrases = 0.6f;
        const float DeprisaComoMucho = 0.08f;
        // Entra y sale en unas milésimas: de golpe se oiría un chasquido.
        const int Fundido = Hz * 8 / 1000;
        const float Ganancia = 1.7f;

        // Para pasar de una frecuencia a la del teléfono sin el sonido metálico de unir los puntos con rectas.
        const int Fases = 64, Vecinos = 12;
        static readonly float[] Mezcla = Preparar();

        const int Hueco = 1 << 16;
        readonly float[] cola = new float[Hueco];
        readonly object candado = new();
        long escritas;
        double leidas;
        int reserva = Hz * 20 / 100;
        bool suena;
        bool seco;
        double callado = 99.0;
        float fundido;

        /// <summary>Cuánto se junta antes de empezar a sonar, en segundos.</summary>
        public float Espera => reserva / (float)Hz;
        public double Leidas => leidas;
        public long Escritas => escritas;
        /// <summary>Veces que se quedó sin nada en mitad de una frase.</summary>
        public int Cortes { get; private set; }

        static float[] Preparar()
        {
            var tabla = new float[(Fases + 1) * Vecinos];
            for (var f = 0; f <= Fases; f++)
            {
                var suma = 0.0;
                for (var v = 0; v < Vecinos; v++)
                {
                    var x = v - (Vecinos / 2 - 1) - f / (double)Fases;
                    var seno = Math.Abs(x) < 1e-6 ? 0.94 : Math.Sin(Math.PI * x * 0.94) / (Math.PI * x);
                    var peso = seno * (0.5 + 0.5 * Math.Cos(Math.PI * x / (Vecinos / 2.0)));
                    tabla[f * Vecinos + v] = (float)peso;
                    suma += peso;
                }
                for (var v = 0; v < Vecinos; v++)
                    tabla[f * Vecinos + v] /= (float)suma;
            }
            return tabla;
        }

        public void Meter(short[] voz)
        {
            lock (candado)
            {
                if (callado > SegundosEntreFrases)
                    reserva = Math.Max(ReservaMinima, reserva - BajaReserva);
                else if (seco)
                {
                    // Se quedó sin nada y la frase seguía: a esta red hay que darle más margen.
                    reserva = Math.Min(ReservaMaxima, reserva + SubeReserva);
                    Cortes++;
                }
                (seco, callado) = (false, 0.0);
                if (escritas - leidas > Demasiado)
                    (leidas, fundido) = (escritas - reserva, 0f);
                for (var i = 0; i < voz.Length; i++)
                    cola[(escritas + i) % Hueco] = voz[i] / 32768f;
                escritas += voz.Length;
            }
        }

        /// <summary>Suma la voz a lo que ya hubiera. Se llama desde el hilo del sonido.</summary>
        /// <param name="hercios">Los del altavoz del teléfono.</param>
        public void Sacar(float[] datos, int canales, int hercios, float volumen)
        {
            lock (candado)
            {
                callado += datos.Length / canales / (double)hercios;
                // Una palabra corta que no llega a llenar la reserva suena igual, un poco después.
                if (!suena && (escritas - leidas >= reserva || escritas - leidas > Vecinos && callado > Espera))
                    suena = true;
                if (!suena)
                    return;
                var sobra = (escritas - leidas - reserva) / Hz - 0.15;
                var paso = Hz / (double)hercios * (1.0 + Math.Clamp(sobra * 0.3, 0.0, DeprisaComoMucho));
                var sube = 1f / Math.Max(1f, Fundido * (hercios / (float)Hz));
                for (var i = 0; i < datos.Length; i += canales)
                {
                    var quedan = escritas - leidas - Vecinos / 2 - 1;
                    if (quedan <= 0.0)
                    {
                        // Se acabó lo que había: a esperar a juntar otro poco.
                        (suena, seco, fundido) = (false, true, 0f);
                        return;
                    }
                    fundido = Math.Min(Math.Min(1f, fundido + sube), (float)(quedan / Fundido));
                    var aqui = (long)leidas;
                    var fase = (int)((leidas - aqui) * Fases + 0.5) * Vecinos;
                    var muestra = 0f;
                    for (var v = 0; v < Vecinos; v++)
                        muestra += Mezcla[fase + v] * cola[(aqui + v - (Vecinos / 2 - 1) + Hueco) % Hueco];
                    muestra *= Ganancia * volumen * fundido;
                    // Los gritos se redondean en vez de chirriar.
                    muestra /= 1f + Math.Max(0f, Math.Abs(muestra) - 0.7f);
                    for (var c = 0; c < canales; c++)
                        datos[i + c] += muestra;
                    leidas += paso;
                }
            }
        }
    }
}
