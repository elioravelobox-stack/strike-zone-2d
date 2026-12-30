using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace LightWars.Voz
{
    /// <summary>
    /// Lleva la voz entre los teléfonos de una sala, por un camino aparte del movimiento: si la red va justa, lo que se retrasa es la voz y
    /// no la partida. Si se corta, se reconecta sola.
    /// </summary>
    public sealed class CanalVoz : IDisposable
    {
        const int EsperaMinima = 1000;
        const int EsperaMaxima = 15000;
        // Un segundo de voz sin salir ya no interesa a nadie.
        const int EnColaComoMucho = 10;
        const int PorOirComoMucho = 200;

        readonly Uri direccion;
        readonly CancellationTokenSource fin = new();
        readonly ConcurrentQueue<byte[]> porEnviar = new();
        readonly ConcurrentQueue<PaqueteDeVoz> recibidos = new();
        readonly SemaphoreSlim hayEnvio = new(0);

        public bool Conectado { get; private set; }

        public CanalVoz(string servidor, string sala, string jugador)
        {
            direccion = new Uri($"{servidor}/voz/{sala}/{jugador}");
            Task.Run(MantenerAsync);
        }

        public void Enviar(byte[] paquete)
        {
            if (!Conectado)
                return;
            porEnviar.Enqueue(paquete);
            while (porEnviar.Count > EnColaComoMucho)
                porEnviar.TryDequeue(out _);
            hayEnvio.Release();
        }

        public bool Recibir(out PaqueteDeVoz paquete) => recibidos.TryDequeue(out paquete);

        async Task MantenerAsync()
        {
            var espera = EsperaMinima;
            while (!fin.IsCancellationRequested)
            {
                using var red = new ClientWebSocket();
                using var corte = CancellationTokenSource.CreateLinkedTokenSource(fin.Token);
                try
                {
                    red.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
                    await red.ConnectAsync(direccion, corte.Token);
                    porEnviar.Clear();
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
            while (true)
            {
                await hayEnvio.WaitAsync(corte);
                if (porEnviar.TryDequeue(out var paquete))
                    await red.SendAsync(new ArraySegment<byte>(paquete), WebSocketMessageType.Binary, true, corte);
            }
        }

        async Task RecibirAsync(WebSocket red, CancellationToken corte)
        {
            var datos = new byte[2048];
            var llenos = 0;
            while (true)
            {
                var llegada = await red.ReceiveAsync(new ArraySegment<byte>(datos, llenos, datos.Length - llenos), corte);
                if (llegada.MessageType == WebSocketMessageType.Close)
                    return;
                llenos += llegada.Count;
                // Un paquete puede llegar en varios trozos.
                if (!llegada.EndOfMessage && llenos < datos.Length)
                    continue;
                if (llegada.EndOfMessage && recibidos.Count < PorOirComoMucho && PaqueteDeVoz.Leer(datos.AsSpan(0, llenos), out var paquete))
                    recibidos.Enqueue(paquete);
                llenos = 0;
            }
        }

        public void Dispose() => fin.Cancel();
    }
}
