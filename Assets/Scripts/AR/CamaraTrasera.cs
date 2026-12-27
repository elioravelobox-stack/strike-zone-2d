using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightWars.AR
{
    /// <summary>
    /// Abre la cámara trasera y comprueba que llega imagen y que tiene luz. Algunos teléfonos, como varios Tecno,
    /// entregan negro o casi negro con ciertas cámaras o tamaños: se prueba otra manera de abrirla y se recuerda
    /// la mejor. Si una manera falla o congela el teléfono, se sigue con otra.
    /// </summary>
    public sealed class CamaraTrasera
    {
        /// <summary>Clave de la cámara que se abre con la API antigua de Android.</summary>
        public const string Clasica = "clasica";

        const string PrefUltima = "lightwars_camara";
        const string PrefDetalleFalla = "lightwars_camara_detalle_falla";
        const string PrefLuzComparada = "lightwars_camara_luz_comparada";
        const string PrefUnityFalla = "lightwars_camara_unity_falla";
        const string PrefSinClasica = "lightwars_camara_sin_clasica";
        const float SegundosSinImagen = 3.5f;
        const float SegundosEnNegro = 2f;
        const float SegundosDeDescanso = 6f;
        const float SegundosEntreRevisiones = 0.2f;

        // Al cargar el arma o el detector el teléfono se para un momento. Eso no es culpa de la cámara.
        const float MaximoPorFotograma = 0.1f;

        // Si abrir o cerrar la cámara para el juego más que esto, no se vuelve a usar esa manera.
        const float SegundosDeParon = 2.5f;

        // Una imagen de verdad, aunque sea de noche, tiene algo de luz y de ruido. El negro defectuoso no.
        const int LuzMinima = 3;
        const int ContrasteMinimo = 4;

        // Tono medio por debajo del cual falta luz, y por encima del cual ya sobra.
        const float TonoOscuro = 0.17f;
        const float TonoClaro = 0.5f;
        const float SegundosEntreMedidas = 0.5f;

        // Lo que tarda una cámara recién abierta en acostumbrarse a la luz que hay.
        const float SegundosDeAjuste = 1.8f;

        // Algunas tardan más: mientras la imagen siga aclarándose se espera, pero no para siempre.
        const float MaximoDeAjuste = 5f;
        const float SubidaMinima = 1.08f;

        // Cambiar de cámara solo merece la pena si se nota mucho: lo demás ya lo arregla Claridad.
        const float MejoraMinima = 1.3f;

        // Con menos, la cámara está tapada o no se ve nada, y comparar no dice cuál es mejor.
        const float TonoComparable = 0.02f;

        // Procesar imágenes grandes pide un teléfono con memoria de sobra.
        const int MemoriaParaDetalle = 5000;

        static readonly Vector2Int Normal = new(1280, 720);
        static readonly Vector2Int Pequeno = new(640, 480);
        static readonly Vector2Int Detallado = new(1920, 1080);

        readonly List<(string nombre, Vector2Int tamano)> intentos;
        IFuenteCamara fuente;
        Color32[] pixeles;
        int intento;
        int probados;
        int mejorIntento;
        int mejorLuz = -1;
        int luz = -1;
        float espera;
        float conImagenDesde;
        float proximaRevision;
        bool descansando;
        bool paron;
        bool clasicaProbada;
        bool faltanLasDeUnity;

        readonly Claridad claridad = new();
        float ajusteDesde;
        float tonoAntes;
        float proximaMedida;
        float leidaEn;
        int fotogramaLeido = -1;
        bool conPocaLuz;
        bool luzComparada = PlayerPrefs.GetInt(PrefLuzComparada, 0) == 1;

        // La cámara que se dejó, y su tono, mientras se mira si otra recoge más luz.
        (int intento, float tono)? anterior;

        /// <summary>True cuando ya se comprobó que la imagen es buena.</summary>
        public bool Confirmada { get; private set; }

        public Texture Textura => fuente.Textura;
        public int Ancho => fuente.Ancho;
        public int Alto => fuente.Alto;
        public int Giro => fuente.Giro;
        public bool EspejoVertical => fuente.EspejoVertical;
        public bool HayNueva => fuente.HayNueva;
        public Claridad Claridad => claridad;

        /// <summary>Texto corto para saber qué cámara se usa cuando algo falla.</summary>
        public string Descripcion => $"{SystemInfo.deviceModel} · Cámara {intento + 1}/{intentos.Count}"
            + $" {(intentos[intento].nombre == Clasica ? "clásica " : "")}{Ancho}x{Alto} giro {Giro} luz {Mathf.Max(luz, 0)}"
            + $" tono {Mathf.Max(claridad.Tono, 0f) * 100f:F0} x{claridad.Ganancia:F1}{(conPocaLuz ? " +luz" : "")}{(paron ? " parón" : "")}"
            + (fuente.Error == "" ? "" : " · " + fuente.Error);

        /// <summary>Mensaje para el jugador mientras no haya imagen. "" si todo va bien.</summary>
        public string Aviso => Confirmada ? ""
            : anterior != null ? "Buscando más luz para la cámara..."
            : descansando ? "La cámara no da imagen.\nApunta a un sitio con luz y destapa la cámara."
            : probados == 0 ? "Abriendo la cámara..."
            : $"Este teléfono tarda en dar imagen.\nProbando otra manera ({probados + 1} de {intentos.Count})...";

        CamaraTrasera(List<(string, Vector2Int)> intentos) => this.intentos = intentos;

        /// <summary>Null si el teléfono no tiene cámara trasera.</summary>
        /// <param name="masDetalle">Usa Full HD si este teléfono ya funcionó antes y tiene memoria de sobra.</param>
        public static CamaraTrasera Abrir(bool masDetalle)
        {
            var android = Application.platform == RuntimePlatform.Android;
            var ultima = Recordada(android, SystemInfo.systemMemorySize);
            // Hasta preguntar a Unity qué cámaras hay puede parar el juego: si se empieza por la clásica, se deja para
            // cuando haga falta.
            var soloClasica = android && (ultima == "" || ultima.StartsWith(Clasica));
            var intentos = Ordenar(soloClasica ? new List<string>() : DeUnity(), ultima, android);
            if (intentos.Count == 0)
                return null;

            // Nunca la primera vez: si fallara, el jugador empezaría la partida mirando una pantalla negra.
            if (masDetalle && Clave(intentos[0]) == ultima
                && SystemInfo.systemMemorySize >= MemoriaParaDetalle && PlayerPrefs.GetInt(PrefDetalleFalla, 0) == 0)
            {
                intentos.Insert(0, (intentos[0].nombre, Detallado));
                // Se da por malo hasta ver que funciona, por si el jugador cierra la app antes.
                PlayerPrefs.SetInt(PrefDetalleFalla, 1);
                PlayerPrefs.Save();
            }

            var camara = new CamaraTrasera(intentos) { faltanLasDeUnity = soloClasica };
            camara.Encender();
            return camara;
        }

        // Las cámaras traseras que ve Unity.
        static List<string> DeUnity()
        {
            var nombres = new List<string>();
            foreach (var dispositivo in WebCamTexture.devices)
            {
                if (!dispositivo.isFrontFacing)
                    nombres.Add(dispositivo.name);
            }
            return nombres;
        }

        /// <summary>
        /// La cámara que funcionó la última vez, o "". La de Unity puede congelar el juego, así que en Android solo se
        /// recuerda si nunca lo hizo y además da más detalle o la clásica no sirve en este teléfono.
        /// </summary>
        public static string Recordada(bool android, int memoria)
        {
            var ultima = PlayerPrefs.GetString(PrefUltima, "");
            if (!android || ultima.StartsWith(Clasica))
                return ultima;
            var sirve = PlayerPrefs.GetInt(PrefUnityFalla, 0) == 0
                && (memoria >= MemoriaParaDetalle || PlayerPrefs.GetInt(PrefSinClasica, 0) == 1);
            return sirve ? ultima : "";
        }

        /// <summary>
        /// Primero la que funcionó la última vez; luego la API antigua, que nunca congela el juego;
        /// y después las de Unity, con todos los tamaños.
        /// </summary>
        public static List<(string nombre, Vector2Int tamano)> Ordenar(List<string> nombres, string ultima, bool conClasica)
        {
            var lista = new List<(string nombre, Vector2Int tamano)>();
            void Anadir(string nombre, Vector2Int tamano)
            {
                if (!lista.Contains((nombre, tamano)))
                    lista.Add((nombre, tamano));
            }

            if (conClasica)
            {
                Anadir(Clasica, Normal);
                Anadir(Clasica, Pequeno);
            }
            if (nombres.Count > 0)
                Anadir(nombres[0], Normal);
            foreach (var tamano in new[] { Pequeno, Normal, Vector2Int.zero })
            {
                foreach (var nombre in nombres)
                    Anadir(nombre, tamano);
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

        /// <summary>Llamar en cada fotograma. Devuelve true si cambió de cámara y hay que usar la nueva Textura.</summary>
        public bool Vigilar()
        {
            try
            {
                return Revisar();
            }
            catch (Exception e)
            {
                // Un fallo de la cámara no puede dejar la pantalla negra para siempre: se sigue con otra manera.
                Debug.LogException(e);
                CerrarFuente();
                fuente = new FuenteNula(e.Message);
                Confirmada = false;
                Reiniciar();
                return true;
            }
        }

        bool Revisar()
        {
            fuente.Actualizar();
            if (Confirmada)
                return VigilarLuz();

            espera += Mathf.Min(Time.unscaledDeltaTime, MaximoPorFotograma);
            if (Time.unscaledTime < proximaRevision)
                return false;
            proximaRevision = Time.unscaledTime + SegundosEntreRevisiones;

            var habiaImagen = luz >= 0;
            luz = LeerPixeles() ? Luz(pixeles) : -1;
            if (luz >= LuzMinima)
            {
                Confirmar();
                return false;
            }
            if (luz >= 0 && !habiaImagen)
                conImagenDesde = espera;
            if (luz > mejorLuz)
                (mejorLuz, mejorIntento) = (luz, intento);

            var limite = descansando ? SegundosDeDescanso
                : luz >= 0 ? conImagenDesde + SegundosEnNegro
                : SegundosSinImagen;
            if (espera < limite)
                return false;

            Debug.LogWarning("Cámara sin imagen: " + Descripcion);
            if (anterior != null)
                Volver();
            else
                Siguiente();
            return true;
        }

        // Aclara la imagen y, si la cámara recoge poca luz, prueba una vez en cada teléfono si la otra recoge más.
        bool VigilarLuz()
        {
            claridad.Actualizar(Time.unscaledDeltaTime);
            if (Time.unscaledTime < proximaMedida)
                return false;
            proximaMedida = Time.unscaledTime + SegundosEntreMedidas;
            // El detector ya copia la imagen varias veces por segundo: si hay una reciente, vale esa.
            if (Time.unscaledTime > leidaEn + SegundosEntreMedidas && !LeerPixeles())
                return false;
            luz = Luz(pixeles);
            claridad.Medir(pixeles);

            // Juzgarla antes de tiempo dejaría al teléfono para siempre con la peor de las dos.
            var sigueSubiendo = claridad.Tono > tonoAntes * SubidaMinima;
            tonoAntes = claridad.Tono;
            var ajuste = Time.unscaledTime - ajusteDesde;
            if (ajuste < SegundosDeAjuste || sigueSubiendo && ajuste < MaximoDeAjuste)
                return false;
            if (anterior != null)
                return Comparar();

            if (conPocaLuz ? claridad.Tono > TonoClaro : claridad.Tono < TonoOscuro)
                PocaLuz(!conPocaLuz);

            // La clásica es la que puede dar tiempo a recoger luz. Si ya es la que se usa, no hay otra mejor que probar.
            var clasica = intentos.FindIndex(EsClasica);
            if (!conPocaLuz || luzComparada || clasica < 0 || EsClasica(intentos[intento]) || claridad.Tono < TonoComparable)
                return false;

            // Se apunta antes de cambiar: si la otra cámara cerrara la app, no lo haría cada vez.
            luzComparada = true;
            PlayerPrefs.SetInt(PrefLuzComparada, 1);
            PlayerPrefs.Save();
            anterior = (intento, claridad.Tono);
            Cambiar(clasica);
            PocaLuz(true);
            return true;
        }

        // Se queda con la cámara que se está probando solo si recoge bastante más luz que la de antes.
        bool Comparar()
        {
            if (claridad.Tono < anterior.Value.tono * MejoraMinima)
            {
                Volver();
                return true;
            }
            anterior = null;
            Recordar();
            return false;
        }

        void PocaLuz(bool si)
        {
            conPocaLuz = si;
            fuente.PocaLuz(si);
        }

        void Volver()
        {
            var (deAntes, _) = anterior.Value;
            anterior = null;
            Cambiar(deAntes);
        }

        void Cambiar(int nuevo)
        {
            CerrarFuente();
            intento = nuevo;
            Confirmada = false;
            Encender();
        }

        /// <summary>Copia la imagen actual. Devuelve false si aún no ha llegado ninguna.</summary>
        public bool Leer(out Color32[] imagen)
        {
            var hay = LeerPixeles();
            imagen = pixeles;
            return hay;
        }

        public void Pausar() => fuente.Pausar();
        public void Reanudar() => fuente.Reanudar();
        public void Cerrar() => CerrarFuente();

        void Confirmar()
        {
            Confirmada = true;
            ajusteDesde = Time.unscaledTime;
            proximaMedida = ajusteDesde + SegundosEntreMedidas;
            claridad.Olvidar();
            claridad.Medir(pixeles);
            tonoAntes = claridad.Tono;
            if (!paron)
                AnotarUnity(falla: false);
            // Mientras se compara no se sabe aún con cuál quedarse.
            if (anterior == null)
                Recordar();
        }

        void Recordar()
        {
            if (intentos[intento].tamano == Detallado)
                PlayerPrefs.SetInt(PrefDetalleFalla, 0);
            else
            {
                PlayerPrefs.SetString(PrefUltima, Clave(intentos[intento]));
                if (EsClasica(intentos[intento]))
                    PlayerPrefs.SetInt(PrefSinClasica, 0);
                else if (clasicaProbada)
                    PlayerPrefs.SetInt(PrefSinClasica, 1);
            }
            PlayerPrefs.Save();
        }

        void Siguiente()
        {
            CerrarFuente();
            clasicaProbada |= EsClasica(intentos[intento]);
            // Los demás tamaños de una cámara que congela el juego lo congelarían otra vez.
            if (paron && !EsClasica(intentos[intento]) && intentos.Exists(EsClasica))
            {
                intentos.RemoveAll(i => !EsClasica(i));
                (intento, probados, mejorLuz) = (intentos.Count - 1, -1, -1);
            }
            else if (faltanLasDeUnity && probados + 1 >= intentos.Count)
            {
                faltanLasDeUnity = false;
                intentos.AddRange(Ordenar(DeUnity(), "", conClasica: false));
            }
            if (++probados < intentos.Count)
            {
                intento = (intento + 1) % intentos.Count;
                descansando = false;
            }
            else
            {
                // Ninguna va: quizá la cámara está tapada. Se espera un poco en la que dio más luz y se vuelve a empezar.
                descansando = true;
                intento = mejorLuz >= 0 ? mejorIntento : 0;
                probados = -1;
                mejorLuz = -1;
            }
            Encender();
        }

        void Encender()
        {
            var (nombre, tamano) = intentos[intento];
            // Se da por mala hasta ver que funciona, por si congela el juego y el jugador lo cierra a la fuerza.
            if (!EsClasica(intentos[intento]))
                AnotarUnity(falla: true);
            var antes = Time.realtimeSinceStartup;
            try
            {
                fuente = Crear(nombre, tamano);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                fuente = new FuenteNula(e.Message);
            }
            paron = Time.realtimeSinceStartup - antes > SegundosDeParon;
            Reiniciar();
        }

        void Reiniciar()
        {
            luz = -1;
            fotogramaLeido = -1;
            // Cada cámara se abre como siempre; si le falta luz, se vuelve a pedir.
            conPocaLuz = false;
            espera = conImagenDesde = 0f;
            proximaRevision = 0f;
        }

        void CerrarFuente()
        {
            var antes = Time.realtimeSinceStartup;
            try
            {
                fuente.Cerrar();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            paron |= Time.realtimeSinceStartup - antes > SegundosDeParon;
            AnotarUnity(falla: paron);
        }

        // Solo se apunta cuando se está usando la de Unity.
        void AnotarUnity(bool falla)
        {
            var valor = falla ? 1 : 0;
            if (EsClasica(intentos[intento]) || PlayerPrefs.GetInt(PrefUnityFalla, 0) == valor)
                return;
            PlayerPrefs.SetInt(PrefUnityFalla, valor);
            PlayerPrefs.Save();
        }

        static bool EsClasica((string nombre, Vector2Int tamano) i) => i.nombre == Clasica;

        static IFuenteCamara Crear(string nombre, Vector2Int tamano)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (nombre == Clasica)
                return new FuenteAndroid(tamano);
#endif
            return new FuenteUnity(nombre, tamano);
        }

        bool LeerPixeles()
        {
            var total = fuente.Ancho * fuente.Alto;
            if (total == 0)
                return false;
            // En un mismo fotograma la piden el detector, el seguimiento y el brillo.
            if (fotogramaLeido == Time.frameCount)
                return true;
            if (pixeles == null || pixeles.Length != total)
                pixeles = new Color32[total];
            fuente.Copiar(pixeles);
            leidaEn = Time.unscaledTime;
            fotogramaLeido = Time.frameCount;
            return true;
        }

        /// <summary>Brillo medio de 0 a 255, tomando uno de cada 997 píxeles. 0 si toda la imagen es igual.</summary>
        public static int Luz(Color32[] imagen)
        {
            long suma = 0;
            var total = 0;
            var (minimo, maximo) = (255, 0);
            for (var i = 0; i < imagen.Length; i += 997)
            {
                var brillo = Mathf.Max(imagen[i].r, Mathf.Max(imagen[i].g, imagen[i].b));
                suma += brillo;
                total++;
                minimo = Math.Min(minimo, brillo);
                maximo = Math.Max(maximo, brillo);
            }
            return total == 0 || maximo - minimo < ContrasteMinimo ? 0 : (int)(suma / total);
        }

        static string Clave((string nombre, Vector2Int tamano) i) => $"{i.nombre}|{i.tamano.x}x{i.tamano.y}";
    }
}
