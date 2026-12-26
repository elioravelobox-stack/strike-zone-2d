using System.Collections.Generic;
using UnityEngine;

namespace LightWars.AR
{
    /// <summary>
    /// Abre la cámara trasera y comprueba que llega imagen. Algunos teléfonos entregan negro con ciertas
    /// cámaras o tamaños; en ese caso prueba la siguiente combinación y recuerda la que funciona.
    /// </summary>
    public sealed class CamaraTrasera
    {
        const string PrefUltima = "lightwars_camara";
        const string PrefSinDetalle = "lightwars_camara_sin_detalle";
        const float SegundosPorIntento = 2.5f;

        // Una imagen de verdad, aunque sea de noche, tiene algo de ruido. El negro defectuoso no.
        const float LuzMinima = 3f;

        // El último deja que el teléfono elija su propio tamaño.
        static readonly Vector2Int[] Tamanos = { new(1280, 720), new(640, 480), Vector2Int.zero };
        static readonly Vector2Int TamanoDetallado = new(1920, 1080);

        readonly List<(string nombre, Vector2Int tamano)> intentos;
        Color32[] pixeles;
        int intento;
        float revisarEn;
        int luz;
        bool confirmada;

        public WebCamTexture Video { get; private set; }

        /// <summary>Texto corto para saber qué cámara se usa cuando algo falla.</summary>
        public string Descripcion =>
            $"Cámara {intento + 1}/{intentos.Count} {Video.width}x{Video.height} giro {Video.videoRotationAngle} luz {luz}";

        CamaraTrasera(List<(string, Vector2Int)> intentos) => this.intentos = intentos;

        /// <summary>Null si el teléfono no tiene cámara trasera.</summary>
        /// <param name="masDetalle">Prueba primero en Full HD, salvo que ya se sepa que este teléfono no puede.</param>
        public static CamaraTrasera Abrir(bool masDetalle)
        {
            var nombres = new List<string>();
            foreach (var dispositivo in WebCamTexture.devices)
            {
                if (!dispositivo.isFrontFacing)
                    nombres.Add(dispositivo.name);
            }
            if (nombres.Count == 0)
                return null;

            var intentos = Ordenar(nombres, PlayerPrefs.GetString(PrefUltima, ""));
            if (masDetalle && PlayerPrefs.GetInt(PrefSinDetalle, 0) == 0)
                intentos.Insert(0, (intentos[0].nombre, TamanoDetallado));
            var camara = new CamaraTrasera(intentos);
            camara.Encender();
            return camara;
        }

        /// <summary>Primero la que funcionó la última vez; luego cada tamaño en todas las cámaras.</summary>
        public static List<(string nombre, Vector2Int tamano)> Ordenar(List<string> nombres, string ultima)
        {
            var lista = new List<(string nombre, Vector2Int tamano)>();
            foreach (var tamano in Tamanos)
            {
                foreach (var nombre in nombres)
                    lista.Add((nombre, tamano));
            }

            var recordada = lista.FindIndex(i => Clave(i) == ultima);
            if (recordada > 0)
            {
                var buena = lista[recordada];
                lista.RemoveAt(recordada);
                lista.Insert(0, buena);
            }
            return lista;
        }

        /// <summary>Llamar en cada fotograma. Devuelve true si cambió de cámara y hay que usar el nuevo Video.</summary>
        public bool Vigilar()
        {
            if (confirmada || Time.unscaledTime < revisarEn)
                return false;

            luz = LeerPixeles() ? Luz(pixeles) : 0;
            if (luz >= LuzMinima)
            {
                confirmada = true;
                if (intentos[intento].tamano != TamanoDetallado)
                {
                    PlayerPrefs.SetString(PrefUltima, Clave(intentos[intento]));
                    if (intentos[0].tamano == TamanoDetallado)
                        PlayerPrefs.SetInt(PrefSinDetalle, 1);
                    PlayerPrefs.Save();
                }
                return false;
            }

            Debug.LogWarning("Cámara sin imagen: " + Descripcion);
            // Tras probarlas todas se vuelve a empezar: quizá solo estaba tapada.
            intento = (intento + 1) % intentos.Count;
            Cerrar();
            Encender();
            return true;
        }

        /// <summary>Copia la imagen actual. Devuelve false si aún no ha llegado ninguna.</summary>
        public bool Leer(out Color32[] imagen)
        {
            var hay = LeerPixeles();
            imagen = pixeles;
            return hay;
        }

        public void Reanudar() => Video.Play();

        public void Cerrar()
        {
            Video.Stop();
            Object.Destroy(Video);
        }

        void Encender()
        {
            var (nombre, tamano) = intentos[intento];
            Video = tamano == Vector2Int.zero
                ? new WebCamTexture(nombre)
                : new WebCamTexture(nombre, tamano.x, tamano.y, 30);
            Video.Play();
            revisarEn = Time.unscaledTime + SegundosPorIntento;
        }

        bool LeerPixeles()
        {
            // Hasta el primer fotograma, Unity informa un tamaño provisional de 16x16.
            if (Video.width < 100)
                return false;
            if (pixeles == null || pixeles.Length != Video.width * Video.height)
                pixeles = new Color32[Video.width * Video.height];
            Video.GetPixels32(pixeles);
            return true;
        }

        /// <summary>Brillo medio de 0 a 255, tomando uno de cada 997 píxeles.</summary>
        public static int Luz(Color32[] imagen)
        {
            long suma = 0;
            var total = 0;
            for (var i = 0; i < imagen.Length; i += 997)
            {
                suma += Mathf.Max(imagen[i].r, Mathf.Max(imagen[i].g, imagen[i].b));
                total++;
            }
            return total == 0 ? 0 : (int)(suma / total);
        }

        static string Clave((string nombre, Vector2Int tamano) i) => $"{i.nombre}|{i.tamano.x}x{i.tamano.y}";
    }
}
