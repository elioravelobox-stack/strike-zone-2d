using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Backend;
using LightWars.Mapas;
using LightWars.Partida;
using UnityEngine;

namespace LightWars.Voz
{
    /// <summary>
    /// Hablar en las salas de Multijugador. El micrófono empieza apagado en cada sala y solo se envía sonido cuando alguien habla. En la
    /// sala se oyen todos; en una partida por escuadras, solo los compañeros.
    /// </summary>
    public sealed class ControlVoz : MonoBehaviour
    {
        readonly Dictionary<int, Altavoz> altavoces = new();
        SalidaDeVoces salida;
        ControlSala sala;
        CanalVoz canal;
        string salaDelCanal;
        IFuenteVoz microfono;
        Compresor.Estado estado;
        EntradaDeVoz entrada = new();
        readonly List<short[]> salen = new();
        bool abriendo;

        public static ControlVoz Actual { get; private set; }

        /// <summary>Si está en una sala donde se puede hablar.</summary>
        public bool Disponible => sala != null && sala.Sala is { EnMapa: true } && sala.Yo != null;
        public bool Encendido => microfono != null;
        /// <summary>Ahora mismo lo están oyendo.</summary>
        public bool Hablando => Encendido && entrada.Habla && canal is { Conectado: true };
        public bool Conectado => canal is { Conectado: true };
        /// <summary>No se oye a nadie.</summary>
        public bool Silenciados { get; private set; }
        public event Action AlCambiar;

        public void Iniciar(ControlSala sala)
        {
            (this.sala, Actual) = (sala, this);
            sala.AlCambiar += Revisar;
        }

        void OnDestroy() => Cerrar();

        // Si se va de la aplicación, que no se quede escuchando.
        void OnApplicationPause(bool pausado)
        {
            if (pausado && Encendido)
                Apagar();
        }

        void Revisar()
        {
            // Solo hace falta si hay alguien con quien hablar.
            var toca = Disponible && sala.Sala.jugadores.Length > 1 ? sala.Sala.id : null;
            if (toca == salaDelCanal)
                return;
            canal?.Dispose();
            canal = null;
            altavoces.Clear();
            if (salida != null)
                salida.Poner(Array.Empty<ColaDeVoz>());
            salaDelCanal = toca;
            if (toca != null)
                canal = new CanalVoz(ServidorMovimiento.Direccion, toca, sala.YoId);
            if (Disponible)
                return;
            // En la próxima sala se empieza de nuevo: sin hablar y oyendo a todos.
            Silenciados = false;
            if (Encendido)
                Apagar();
        }

        void Cerrar()
        {
            canal?.Dispose();
            microfono?.Dispose();
            (canal, microfono, salaDelCanal) = (null, null, null);
        }

        /// <summary>Enciende o apaga el micrófono. La primera vez, Android pregunta si se le deja.</summary>
        /// <returns>Por qué no se pudo encender, o null.</returns>
        public async Task<string> CambiarMicrofonoAsync()
        {
            if (Encendido)
            {
                Apagar();
                return null;
            }
            if (abriendo)
                return null;
            abriendo = true;
            try
            {
                if (!await MicrofonoAndroid.PedirPermisoAsync())
                    return MicrofonoAndroid.Aviso;
                if (this == null || !Disponible)
                    return null;
                microfono = MicrofonoAndroid.Abrir();
                (estado, entrada) = (default, new EntradaDeVoz());
                AlCambiar?.Invoke();
                return microfono == null ? "Otra aplicación está usando el micrófono." : null;
            }
            finally
            {
                abriendo = false;
            }
        }

        void Apagar()
        {
            microfono.Dispose();
            microfono = null;
            AlCambiar?.Invoke();
        }

        public void Silenciar(bool silenciados)
        {
            Silenciados = silenciados;
            AlCambiar?.Invoke();
        }

        /// <summary>Si se está oyendo a quien ocupa ese sitio de la sala. Vale también para uno mismo.</summary>
        public bool Habla(JugadorSala jugador) => jugador.id == sala.YoId ? Hablando : altavoces.TryGetValue(PaqueteDeVoz.Firma(jugador.id), out var suyo) && suyo.Habla;

        /// <summary>Los que se están oyendo ahora, sin contarse uno mismo.</summary>
        public IEnumerable<JugadorSala> Hablan() =>
            Disponible ? Array.FindAll(sala.Sala.jugadores, j => j.id != sala.YoId && Habla(j)) : Array.Empty<JugadorSala>();

        // En plena partida por escuadras, el rival no debe oír los planes.
        byte Canal => sala.Sala is { Jugando: true, PorEscuadras: true } ? (byte)(1 + Array.FindIndex(Escuadra.Todas, e => e.Clave == sala.Yo.equipo)) : (byte)0;

        void Update()
        {
            if (!Disponible)
            {
                SonidoDelJuego.Atender(false);
                return;
            }
            while (canal != null && canal.Recibir(out var paquete))
            {
                if (Silenciados || paquete.Canal != 0 && paquete.Canal != Canal)
                    continue;
                // Solo se oye a quien está en la sala.
                var quien = Array.Find(sala.Sala.jugadores, j => j.id != sala.YoId && PaqueteDeVoz.Firma(j.id) == paquete.Quien);
                if (quien == null)
                    continue;
                if (!altavoces.TryGetValue(paquete.Quien, out var altavoz))
                {
                    altavoces[paquete.Quien] = altavoz = new Altavoz(quien.gamertag);
                    if (salida == null)
                        salida = SalidaDeVoces.Crear(transform);
                    salida.Poner(altavoces.Values.Select(a => a.Cola).ToArray());
                }
                altavoz.Anadir(paquete.Voz);
            }
            while (microfono != null && microfono.Leer(PaqueteDeVoz.Muestras) is { Length: PaqueteDeVoz.Muestras } voz)
                Mandar(voz);
            SonidoDelJuego.Atender(altavoces.Values.Any(a => a.Habla));
        }

        void Mandar(short[] voz)
        {
            salen.Clear();
            entrada.Tratar(voz, salen, salida == null ? 0f : salida.Nivel);
            if (canal == null)
                return;
            foreach (var paquete in salen)
                canal.Enviar(PaqueteDeVoz.Escribir(PaqueteDeVoz.Firma(sala.YoId), Canal, paquete, ref estado));
        }
    }
}
