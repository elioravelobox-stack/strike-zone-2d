using System;
using UnityEngine;
using Object = UnityEngine.Object;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Collections;
#endif

namespace LightWars.AR
{
    /// <summary>Una manera de recibir la imagen de la cámara trasera. Los píxeles empiezan por la fila de abajo.</summary>
    public interface IFuenteCamara
    {
        Texture Textura { get; }

        /// <summary>0 mientras no haya llegado ninguna imagen.</summary>
        int Ancho { get; }
        int Alto { get; }

        /// <summary>Grados que hay que girar la imagen a la derecha para verla derecha en la pantalla.</summary>
        int Giro { get; }
        bool EspejoVertical { get; }

        /// <summary>True si la imagen cambió en este fotograma.</summary>
        bool HayNueva { get; }

        /// <summary>Por qué no llega imagen, si se sabe, o "".</summary>
        string Error { get; }

        /// <summary>Llamar una vez en cada fotograma.</summary>
        void Actualizar();
        void Copiar(Color32[] destino);

        /// <summary>Pide dejar entrar más luz, aunque la imagen vaya menos fluida. No todas las cámaras pueden.</summary>
        void PocaLuz(bool si);
        void Pausar();
        void Reanudar();
        void Cerrar();
    }

    /// <summary>Ocupa el sitio de una cámara que falló al abrirse o en marcha: nunca da imagen.</summary>
    public sealed class FuenteNula : IFuenteCamara
    {
        public FuenteNula(string error) => Error = error;

        public string Error { get; }
        public Texture Textura => null;
        public int Ancho => 0;
        public int Alto => 0;
        public int Giro => 0;
        public bool EspejoVertical => false;
        public bool HayNueva => false;

        public void Actualizar() { }
        public void Copiar(Color32[] destino) { }
        public void PocaLuz(bool si) { }
        public void Pausar() { }
        public void Reanudar() { }
        public void Cerrar() { }
    }

    /// <summary>
    /// La cámara de Unity. Va bien en la mayoría de los teléfonos, pero la obliga a dar siempre las mismas imágenes
    /// por segundo: dentro de casa, las cámaras sencillas no tienen tiempo de recoger luz y se ven casi negras.
    /// Además para el juego entero mientras la cámara no contesta: hasta 8 segundos al abrirla y 12 al cerrarla.
    /// </summary>
    public sealed class FuenteUnity : IFuenteCamara
    {
        readonly WebCamTexture video;
        int? orientacion;

        /// <param name="tamano">Cero para que el teléfono elija el suyo.</param>
        public FuenteUnity(string nombre, Vector2Int tamano)
        {
            video = tamano == Vector2Int.zero
                ? new WebCamTexture(nombre)
                : new WebCamTexture(nombre, tamano.x, tamano.y, 30);
            video.Play();
        }

        // Hasta el primer fotograma, Unity informa un tamaño provisional de 16x16.
        bool Lista => video.width >= 100;

        public Texture Textura => video;
        public int Ancho => Lista ? video.width : 0;
        public int Alto => Lista ? video.height : 0;
        public bool EspejoVertical => video.videoVerticallyMirrored;
        public bool HayNueva => Lista && video.didUpdateThisFrame;
        public string Error => "";

        // Se guarda cómo está puesta la cámara en el teléfono, y lo que gire la pantalla se descuenta aquí.
        public int Giro
        {
            get
            {
                if (!Lista)
                    return 0;
                var pantalla = GradosDePantalla(Screen.orientation);
                orientacion ??= video.videoRotationAngle + pantalla;
                return ((orientacion.Value - pantalla) % 360 + 360) % 360;
            }
        }

        /// <summary>Lo que Android gira el dibujo de la pantalla según cómo se sujete el teléfono.</summary>
        public static int GradosDePantalla(ScreenOrientation postura) => postura switch
        {
            ScreenOrientation.LandscapeLeft => 90,
            ScreenOrientation.PortraitUpsideDown => 180,
            ScreenOrientation.LandscapeRight => 270,
            _ => 0
        };

        public void Actualizar() { }
        public void Copiar(Color32[] destino) => video.GetPixels32(destino);
        public void PocaLuz(bool si) { }
        public void Pausar() { }
        public void Reanudar() => video.Play();

        public void Cerrar()
        {
            video.Stop();
            Object.Destroy(video);
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// La API antigua de cámara de Android, con CamaraClasica.java. Trabaja en su propio hilo: si la cámara no contesta,
    /// el juego sigue respondiendo.
    /// </summary>
    public sealed class FuenteAndroid : IFuenteCamara
    {
        readonly AndroidJavaObject camara;
        readonly NativeArray<byte>[] imagenes = new NativeArray<byte>[3];
        Texture2D textura;
        int ultima = -1;

        public FuenteAndroid(Vector2Int tamano)
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var actividad = unity.GetStatic<AndroidJavaObject>("currentActivity");
            camara = new AndroidJavaObject("com.elioravelobox.juegoar.CamaraClasica", actividad, tamano.x, tamano.y);
            camara.Call("abrir");
        }

        public Texture Textura => textura;
        public int Ancho { get; private set; }
        public int Alto { get; private set; }
        public int Giro { get; private set; }
        public bool EspejoVertical => false;
        public bool HayNueva { get; private set; }
        public string Error => Ancho > 0 ? "" : camara.Call<string>("error");

        public void Actualizar()
        {
            var indice = camara.Call<int>("tomar");
            HayNueva = indice >= 0;
            if (HayNueva)
            {
                if (textura == null)
                    Preparar();
                ultima = indice;
                textura.LoadRawTextureData(imagenes[indice]);
                textura.Apply(false);
            }
            if (Ancho > 0)
                Giro = camara.Call<int>("giro");
        }

        void Preparar()
        {
            Ancho = camara.Call<int>("ancho");
            Alto = camara.Call<int>("alto");
            textura = new Texture2D(Ancho, Alto, TextureFormat.RGBA32, false);
            for (var i = 0; i < imagenes.Length; i++)
            {
                using var imagen = camara.Call<AndroidJavaObject>("imagen", i);
                imagenes[i] = AndroidJNI.GetDirectByteBuffer(imagen.GetRawObject());
            }
        }

        public void Copiar(Color32[] destino) => imagenes[ultima].Reinterpret<Color32>(1).CopyTo(destino);
        public void PocaLuz(bool si) => camara.Call("pocaLuz", si);

        // Android quita la cámara a las apps que no se ven.
        public void Pausar() => camara.Call("cerrar");
        public void Reanudar() => camara.Call("abrir");

        public void Cerrar()
        {
            camara.Call("terminar");
            camara.Dispose();
            Object.Destroy(textura);
        }
    }
#endif
}
