using System;
using System.Threading.Tasks;
using Unity.InferenceEngine;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>Encuentra a la persona que está en el centro de una imagen cuadrada.</summary>
    public interface IDetectorPersonas : IDisposable
    {
        /// <summary>
        /// Recuadro en píxeles, con el origen arriba a la izquierda, y lo seguro que está el detector, de 0 a 1.
        /// Null si no hay nadie en el centro.
        /// </summary>
        /// <param name="margen">Píxeles que puede fallar la puntería a los lados del cuerpo.</param>
        Task<(Rect caja, float confianza)?> BuscarEnCentroAsync(Color32[] imagen, float margen);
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

        public async Task<(Rect caja, float confianza)?> BuscarEnCentroAsync(Color32[] imagen, float margen)
        {
            using var salida = await AnalizarAsync(imagen);
            return LectorYolox.PersonaEnCentro(salida.AsReadOnlySpan(), Lado, margen);
        }

        internal async Task<Tensor<float>> AnalizarAsync(Color32[] imagen)
        {
            // El modelo espera azul, verde y rojo por separado, con valores de 0 a 255.
            const int plano = Lado * Lado;
            var aclarado = Recorte.Aclarado(imagen);
            for (var i = 0; i < plano; i++)
            {
                var pixel = imagen[i];
                canales[i] = Mathf.Min(pixel.b * aclarado, 255f);
                canales[plano + i] = Mathf.Min(pixel.g * aclarado, 255f);
                canales[2 * plano + i] = Mathf.Min(pixel.r * aclarado, 255f);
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
