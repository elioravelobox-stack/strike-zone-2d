using System;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace LightWars.AR
{
    /// <summary>Pide permiso para usar la cámara, sin quedarse esperando para siempre si el teléfono no contesta.</summary>
    public static class PermisoCamara
    {
        const float SegundosSinRespuesta = 6f;

        /// <summary>Qué decirle al jugador cuando no lo da.</summary>
        public static string Aviso => "Hace falta la cámara. Da el permiso en Ajustes > Aplicaciones > "
            + Application.productName + " > Permisos.";

        public static Task<bool> PedirAsync()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            static bool Concedido() => Permission.HasUserAuthorizedPermission(Permission.Camera);
            if (Concedido())
                return Task.FromResult(true);

            // Android contesta desde otro hilo.
            var respuesta = 0;
            var avisos = new PermissionCallbacks();
            avisos.PermissionGranted += _ => respuesta = 1;
            avisos.PermissionDenied += _ => respuesta = -1;
            avisos.PermissionRequestDismissed += _ => respuesta = -1;
            Permission.RequestUserPermission(Permission.Camera, avisos);
            return EsperarAsync(Concedido, () => respuesta, SegundosSinRespuesta);
#else
            return Task.FromResult(true);
#endif
        }

        /// <param name="respuesta">1 si aceptó, -1 si no, y 0 mientras no conteste.</param>
        public static async Task<bool> EsperarAsync(Func<bool> concedido, Func<int> respuesta, float maximo)
        {
            var espera = 0f;
            while (espera < maximo)
            {
                await Awaitable.NextFrameAsync();
                if (concedido())
                    return true;
                if (respuesta() != 0)
                    return respuesta() > 0;
                // Con la pregunta delante el juego está parado. Si no lo está, se da más tiempo para leerla.
                espera += Mathf.Min(Time.unscaledDeltaTime, 0.1f) * (Application.isFocused ? 1f : 0.25f);
            }
            return false;
        }
    }
}
