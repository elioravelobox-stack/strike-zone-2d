using System;
using System.Threading.Tasks;
using Unity.InferenceEngine;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>Encuentra a la persona que está en el centro de una imagen cuadrada.</summary>
    public interface IDetectorPersonas : IDisposable
    {
        /// <summary>Recuadro en píxeles, con el origen arriba a la izquierda, o null si no hay nadie en el centro.</summary>
        Task<Rect?> BuscarEnCentroAsync(Color32[] imagen);
    }

    /// <summary>Detector YOLOX-nano dentro del teléfono: las imágenes no salen de él.</summary>
    public sealed class DetectorPersonas : IDetectorPersonas
    {
        /// <summary>Lado, en píxeles, de la imagen que espera el modelo.</summary>
        public const int Lado = 416;

        readonly Worker trabajador;
        readonly Tensor<float> entrada = new(new TensorShape(1, 3, Lado, Lado));
        readonly float[] canales = new float[3 * Lado * Lado];

        public DetectorPersonas()
        {
            var modelo = ModelLoader.Load(Resources.Load<ModelAsset>("Modelos/yolox_nano"));
            trabajador = new Worker(modelo, BackendType.CPU);
        }

        public async Task<Rect?> BuscarEnCentroAsync(Color32[] imagen)
        {
            using var salida = await AnalizarAsync(imagen);
            return LectorYolox.PersonaEnCentro(salida.AsReadOnlySpan(), Lado);
        }

        internal async Task<Tensor<float>> AnalizarAsync(Color32[] imagen)
        {
            // El modelo espera azul, verde y rojo por separado, con valores de 0 a 255.
            const int plano = Lado * Lado;
            for (var i = 0; i < plano; i++)
            {
                var pixel = imagen[i];
                canales[i] = pixel.b;
                canales[plano + i] = pixel.g;
                canales[2 * plano + i] = pixel.r;
            }

            entrada.Upload(canales);
            trabajador.Schedule(entrada);
            return await ((Tensor<float>)trabajador.PeekOutput()).ReadbackAndCloneAsync();
        }

        public void Dispose()
        {
            trabajador.Dispose();
            entrada.Dispose();
        }
    }
}
