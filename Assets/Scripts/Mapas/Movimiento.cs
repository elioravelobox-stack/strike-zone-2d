using System;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Dónde está un jugador y qué hace en un instante. Es lo único que viaja en vivo entre teléfonos.</summary>
    public struct Movimiento
    {
        public const int Bytes = 16;
        /// <summary>Dos escuadras de cinco.</summary>
        public const int Puestos = 10;

        // Centímetros en 16 bits: hasta 327 metros del centro del mapa.
        const float PorMetro = 100f;
        const float PorGrado = 100f;

        /// <summary>Sitio de inicio en la sala, de 0 a 9. Dice de quién es el movimiento.</summary>
        public byte puesto;
        public bool recargando;
        /// <summary>En versiones anteriores a la 0.20 solo se ve agachado a quien se desliza o está tumbado.</summary>
        public Postura postura;
        public bool enElAire;
        /// <summary>Con el ojo en la mira.</summary>
        public bool apuntando;
        public bool corriendo;
        /// <summary>Lleva en la mano el arma que tomó del piso.</summary>
        public bool segunda;
        public Vector3 posicion;
        /// <summary>Hacia dónde mira, en grados: girar a los lados y levantar la vista.</summary>
        public float giro;
        public float altura;
        /// <summary>Cuentan desde 0 y dan la vuelta en 255: si cambian, hubo un disparo o una reaparición.</summary>
        public byte disparos;
        public byte reapariciones;
        /// <summary>Reloj de quien lo envía, en milisegundos. Da la vuelta cada 65 segundos.</summary>
        public ushort reloj;

        public readonly void Escribir(byte[] destino)
        {
            destino[0] = puesto;
            destino[1] = (byte)((recargando ? 1 : 0) | (postura != Postura.DePie ? 2 : 0) | (enElAire ? 4 : 0) | (apuntando ? 8 : 0)
                | (corriendo ? 16 : 0) | (postura == Postura.Deslizandose ? 32 : 0) | (postura == Postura.Tumbado ? 64 : 0) | (segunda ? 128 : 0));
            Poner(destino, 2, Entero(posicion.x * PorMetro));
            Poner(destino, 4, Entero(posicion.y * PorMetro));
            Poner(destino, 6, Entero(posicion.z * PorMetro));
            Poner(destino, 8, Entero(Mathf.DeltaAngle(0f, giro) * PorGrado));
            Poner(destino, 10, Entero(altura * PorGrado));
            destino[12] = disparos;
            destino[13] = reapariciones;
            Poner(destino, 14, reloj);
        }

        /// <summary>False si los datos no son un movimiento.</summary>
        public static bool Leer(ReadOnlySpan<byte> origen, out Movimiento leido)
        {
            leido = default;
            if (origen.Length != Bytes || origen[0] >= Puestos)
                return false;
            leido = new Movimiento
            {
                puesto = origen[0],
                recargando = (origen[1] & 1) != 0,
                postura = (origen[1] & 32) != 0 ? Postura.Deslizandose : (origen[1] & 64) != 0 ? Postura.Tumbado
                    : (origen[1] & 2) != 0 ? Postura.Agachado : Postura.DePie,
                enElAire = (origen[1] & 4) != 0,
                apuntando = (origen[1] & 8) != 0,
                corriendo = (origen[1] & 16) != 0,
                segunda = (origen[1] & 128) != 0,
                posicion = new Vector3(Corto(origen, 2), Corto(origen, 4), Corto(origen, 6)) / PorMetro,
                giro = Corto(origen, 8) / PorGrado,
                altura = Corto(origen, 10) / PorGrado,
                disparos = origen[12],
                reapariciones = origen[13],
                reloj = (ushort)Corto(origen, 14)
            };
            return true;
        }

        static int Entero(float valor) => Mathf.Clamp(Mathf.RoundToInt(valor), short.MinValue, short.MaxValue);

        static void Poner(byte[] destino, int en, int valor) =>
            (destino[en], destino[en + 1]) = ((byte)valor, (byte)(valor >> 8));

        static short Corto(ReadOnlySpan<byte> origen, int en) => (short)(origen[en] | origen[en + 1] << 8);
    }
}
