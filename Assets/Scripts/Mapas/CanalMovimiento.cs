using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace LightWars.Mapas
{
    /// <summary>
    /// Conexión en vivo con los demás de la sala. Si se corta, se reconecta sola.
    /// Se usa desde el hilo de Unity; la red va por su cuenta y nunca lo hace esperar.
    /// </summary>
    public sealed class CanalMovimiento : IDisposable
    {
        const int EsperaMinima = 500;
        const int EsperaMaxima = 5000;

        readonly Uri direccion;
        readonly CancellationTokenSource fin = new();
        readonly ConcurrentQueue<Movimiento> recibidos = new();
        readonly ConcurrentQueue<Lanzamiento> granadas = new();
        readonly ConcurrentQueue<Lanzamiento> granadasPorEnviar = new();
        readonly SemaphoreSlim hayEnvio = new(0, 1);
        readonly object candado = new();
        Movimiento porEnviar;
        bool hayMovimiento;
        bool pendiente;

        public bool Conectado { get; private set; }

        public CanalMovimiento(string servidor, string sala, string jugador)
        {
            direccion = new Uri($"{servidor}/sala/{sala}/{jugador}");
            Task.Run(MantenerAsync);
        }

        /// <summary>Si la red va lenta solo sale el más reciente: los viejos ya no sirven.</summary>
        public void Enviar(Movimiento movimiento)
        {
            lock (candado)
            {
                (porEnviar, hayMovimiento) = (movimiento, true);
                if (pendiente)
                    return;
                pendiente = true;
            }
            hayEnvio.Release();
        }

        /// <summary>Estas salen todas: no hay otra más nueva que la sustituya.</summary>
        public void Enviar(Lanzamiento granada)
        {
            // Sin conexión, al volver ya habría estallado.
            if (!Conectado)
                return;
            granadasPorEnviar.Enqueue(granada);
            lock (candado)
            {
                if (pendiente)
                    return;
                pendiente = true;
            }
            hayEnvio.Release();
        }

        public bool Recibir(out Movimiento movimiento) => recibidos.TryDequeue(out movimiento);

        public bool RecibirGranada(out Lanzamiento granada) => granadas.TryDequeue(out granada);

        async Task MantenerAsync()
        {
            var espera = EsperaMinima;
            while (!fin.IsCancellationRequested)
            {
                using var red = new ClientWebSocket();
                using var corte = CancellationTokenSource.CreateLinkedTokenSource(fin.Token);
                try
                {
                    red.Options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                    await red.ConnectAsync(direccion, corte.Token);
                    Conectado = true;
                    espera = EsperaMinima;
                    // Al fallar cualquiera de los dos sentidos se corta también el otro.
                    await await Task.WhenAny(EnviarAsync(red, corte.Token), RecibirAsync(red, corte.Token));
                }
                catch (Exception)
                {
                    // Sin red, o el servidor cerró: se vuelve a intentar abajo.
                }
                Conectado = false;
                corte.Cancel();
                try
                {
                    await Task.Delay(espera, fin.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                espera = Math.Min(espera * 2, EsperaMaxima);
            }
        }

        async Task EnviarAsync(WebSocket red, CancellationToken corte)
        {
            var datos = new byte[Movimiento.Bytes];
            var granada = new byte[Lanzamiento.Bytes];
            while (true)
            {
                await hayEnvio.WaitAsync(corte);
                bool toca;
                lock (candado)
                {
                    toca = hayMovimiento;
                    if (toca)
                        porEnviar.Escribir(datos);
                    pendiente = hayMovimiento = false;
                }
                if (toca)
                    await red.SendAsync(new ArraySegment<byte>(datos), WebSocketMessageType.Binary, true, corte);
                while (granadasPorEnviar.TryDequeue(out var lanzada))
                {
                    lanzada.Escribir(granada);
                    await red.SendAsync(new ArraySegment<byte>(granada), WebSocketMessageType.Binary, true, corte);
                }
            }
        }

        async Task RecibirAsync(WebSocket red, CancellationToken corte)
        {
            var datos = new byte[256];
            while (true)
            {
                var llegada = await red.ReceiveAsync(new ArraySegment<byte>(datos), corte);
                if (llegada.MessageType == WebSocketMessageType.Close)
                    return;
                if (!llegada.EndOfMessage)
                    continue;
                if (Movimiento.Leer(datos.AsSpan(0, llegada.Count), out var movimiento))
                    recibidos.Enqueue(movimiento);
                else if (Lanzamiento.Leer(datos.AsSpan(0, llegada.Count), out var granada))
                    granadas.Enqueue(granada);
            }
        }

        public void Dispose() => fin.Cancel();
    }
}
