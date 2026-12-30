using System;
using System.Threading.Tasks;
using LightWars.AR;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace LightWars.Voz
{
    /// <summary>De dónde sale la voz de quien habla, a <see cref="PaqueteDeVoz.Hercios"/>.</summary>
    public interface IFuenteVoz : IDisposable
    {
        /// <summary>Las siguientes muestras, o null si todavía no hay tantas.</summary>
        short[] Leer(int cuantas);
    }

    /// <summary>El micrófono del teléfono, con Microfono.java.</summary>
    public sealed class MicrofonoAndroid : IFuenteVoz
    {
        const float SegundosSinRespuesta = 8f;

        /// <summary>Sustituye al micrófono en las pruebas del PC.</summary>
        public static Func<IFuenteVoz> DePrueba { get; set; }

        /// <summary>Qué decirle al jugador cuando no da el permiso.</summary>
        public static string Aviso => "Para hablar hace falta el micrófono. Da el permiso en Ajustes > Aplicaciones > " + Application.productName + " > Permisos.";

        readonly AndroidJavaObject microfono;

        MicrofonoAndroid(AndroidJavaObject microfono) => this.microfono = microfono;

        /// <summary>Null si el teléfono no deja usarlo ahora.</summary>
        public static IFuenteVoz Abrir()
        {
            if (DePrueba != null)
                return DePrueba();
#if UNITY_ANDROID && !UNITY_EDITOR
            using var clase = new AndroidJavaClass("com.elioravelobox.juegoar.Microfono");
            var abierto = clase.CallStatic<AndroidJavaObject>("abrir");
            return abierto == null ? null : new MicrofonoAndroid(abierto);
#else
            return null;
#endif
        }

        public static Task<bool> PedirPermisoAsync()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            static bool Concedido() => Permission.HasUserAuthorizedPermission(Permission.Microphone);
            if (Concedido())
                return Task.FromResult(true);

            // Android contesta desde otro hilo.
            var respuesta = 0;
            var avisos = new PermissionCallbacks();
            avisos.PermissionGranted += _ => respuesta = 1;
            avisos.PermissionDenied += _ => respuesta = -1;
            avisos.PermissionRequestDismissed += _ => respuesta = -1;
            Permission.RequestUserPermission(Permission.Microphone, avisos);
            return PermisoCamara.EsperarAsync(Concedido, () => respuesta, SegundosSinRespuesta);
#else
            return Task.FromResult(true);
#endif
        }

        public short[] Leer(int cuantas) => microfono.Call<short[]>("leer", cuantas);

        public void Dispose()
        {
            microfono.Call("cerrar");
            microfono.Dispose();
        }
    }
}
