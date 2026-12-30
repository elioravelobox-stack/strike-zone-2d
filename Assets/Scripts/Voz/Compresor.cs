using System;

namespace LightWars.Voz
{
    /// <summary>
    /// Voz a la cuarta parte de su tamaño (IMA ADPCM, 4 bits por muestra). Cada paquete lleva lo que hace falta para empezar a leerlo:
    /// si se pierde uno, el siguiente se oye bien.
    /// </summary>
    public static class Compresor
    {
        static readonly int[] Pasos =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173,
            190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066,
            2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818,
            18500, 20350, 22385, 24623, 27086, 29794, 32767
        };

        static readonly int[] Cambios = { -1, -1, -1, -1, 2, 4, 6, 8 };

        /// <summary>Por dónde va la voz: la última muestra y el tamaño del paso.</summary>
        public struct Estado
        {
            public short Muestra;
            public byte Paso;
        }

        /// <param name="voz">Un número par de muestras.</param>
        /// <param name="destino">Un byte por cada dos muestras.</param>
        public static void Comprimir(ReadOnlySpan<short> voz, Span<byte> destino, ref Estado estado)
        {
            for (var i = 0; i < voz.Length; i++)
            {
                var paso = Pasos[estado.Paso];
                var falta = voz[i] - estado.Muestra;
                var codigo = falta < 0 ? 8 : 0;
                falta = Math.Abs(falta);
                for (var bit = 4; bit > 0; bit >>= 1, paso >>= 1)
                {
                    if (falta < paso)
                        continue;
                    codigo |= bit;
                    falta -= paso;
                }
                Avanzar(codigo, ref estado);
                destino[i / 2] = (byte)(i % 2 == 0 ? codigo : destino[i / 2] | codigo << 4);
            }
        }

        public static void Descomprimir(ReadOnlySpan<byte> origen, Span<short> voz, Estado estado)
        {
            for (var i = 0; i < voz.Length; i++)
            {
                Avanzar(origen[i / 2] >> (i % 2 * 4) & 15, ref estado);
                voz[i] = estado.Muestra;
            }
        }

        static void Avanzar(int codigo, ref Estado estado)
        {
            var paso = Pasos[estado.Paso];
            var cambio = paso >> 3;
            if ((codigo & 4) != 0)
                cambio += paso;
            if ((codigo & 2) != 0)
                cambio += paso >> 1;
            if ((codigo & 1) != 0)
                cambio += paso >> 2;
            estado.Muestra = (short)Math.Clamp(estado.Muestra + ((codigo & 8) != 0 ? -cambio : cambio), short.MinValue, short.MaxValue);
            estado.Paso = (byte)Math.Clamp(estado.Paso + Cambios[codigo & 7], 0, Pasos.Length - 1);
        }
    }

    /// <summary>Una décima de segundo de la voz de alguien.</summary>
    public readonly struct PaqueteDeVoz
    {
        public const int Hercios = 16000;
        public const int Muestras = Hercios / 10;
        const int Cabecera = 8;
        public const int Bytes = Cabecera + Muestras / 2;
        const byte Version = 1;

        /// <summary>La <see cref="Firma"/> de quien habla.</summary>
        public readonly int Quien;
        /// <summary>Para quién es: 0 para todos, o el número de su escuadra.</summary>
        public readonly byte Canal;
        public readonly short[] Voz;

        PaqueteDeVoz(int quien, byte canal, short[] voz) => (Quien, Canal, Voz) = (quien, canal, voz);

        /// <summary>El principio del identificador de la cuenta: basta para distinguir a los de una sala, y en la espera todavía no hay puestos.</summary>
        public static int Firma(string jugador) => Convert.ToInt32(jugador[..6], 16);

        public static byte[] Escribir(int quien, byte canal, ReadOnlySpan<short> voz, ref Compresor.Estado estado)
        {
            var datos = new byte[Bytes];
            (datos[0], datos[1]) = (Version, canal);
            (datos[2], datos[3], datos[4]) = ((byte)(quien >> 16), (byte)(quien >> 8), (byte)quien);
            (datos[5], datos[6], datos[7]) = ((byte)estado.Muestra, (byte)(estado.Muestra >> 8), estado.Paso);
            Compresor.Comprimir(voz, datos.AsSpan(Cabecera), ref estado);
            return datos;
        }

        /// <summary>False si no es un paquete de voz de esta versión.</summary>
        public static bool Leer(ReadOnlySpan<byte> datos, out PaqueteDeVoz paquete)
        {
            paquete = default;
            if (datos.Length != Bytes || datos[0] != Version || datos[7] > 88)
                return false;
            var voz = new short[Muestras];
            Compresor.Descomprimir(datos[Cabecera..], voz, new Compresor.Estado { Muestra = (short)(datos[5] | datos[6] << 8), Paso = datos[7] });
            paquete = new PaqueteDeVoz(datos[2] << 16 | datos[3] << 8 | datos[4], datos[1], voz);
            return true;
        }
    }
}
