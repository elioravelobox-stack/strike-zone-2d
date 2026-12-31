using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LightWars.Combate;
using LightWars.UI;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightWars.Mapas
{
    /// <summary>
    /// Quien juega dentro de un mapa: carga el mapa, camina, salta, se agacha, mira, dispara y cambia de vista. No sabe de vidas ni de red:
    /// eso lo ponen <see cref="PartidaMapa"/> y <see cref="PracticaMapa"/>.
    /// </summary>
    public sealed class JugadorMapa : MonoBehaviour
    {
        const string PrefTercera = "lightwars_tercera_persona";
        const float Alcance = 90f;
        // El arma se dibuja pequeña y muy cerca del ojo: se ve igual y no se mete en las paredes.
        const float EscalaDeArma = 0.36f;
        const float SubeAlDisparar = 0.14f;
        // Lo que tarda en poder volver a correr después de disparar.
        const float SegundosSinCorrer = 0.35f;
        // Con el ojo en la mira, la vista gira más despacio y el arma sube menos: es para afinar.
        const float GiroAlApuntar = 0.55f;
        const float SubidaAlApuntar = 0.6f;
        const float AnguloCorriente = 40f;
        const float EnElCristal = 0.86f;
        // Lo que hay que mover el dedo, en altos de pantalla, para pasar de la granada más floja a la más fuerte.
        const float RecorridoDeFuerza = 0.45f;
        const float FuerzaAlSacar = 0.5f;
        // Un toque tan corto y sin mover el dedo fue sin querer: no gasta una granada.
        const float SegundosDeToque = 0.18f;
        const float MovidoEnUnToque = 0.02f;

        // Lo que se apaga mientras se está en el mapa.
        readonly List<Behaviour> apagados = new();
        Mapa mapa;
        Caminante caminante;
        Camera camara;
        // La suya y, si la tomó del piso, otra. Solo una va en la mano.
        readonly Arma[] armas = new Arma[2];
        int enMano;
        Transform mano;
        DatosPersonaje personaje;
        Muneco muneco;
        MandosMapa mandos;
        BalasMapa balas;
        Transform inicio;
        float finEspera;
        float finSinCorrer;
        bool espectador;
        bool telescopio;
        byte disparos;
        PunteriaGranada punteria;
        AudioSource altavoz;
        AudioClip sonidoAnilla, sonidoCambio, sonidoRecoger;
        bool granadaLista;
        // Desde cuándo tiene pulsado el botón de la granada, cuánto ha movido el dedo y la fuerza que le está dando.
        bool pulsandoGranada;
        float inicioGranada;
        float movidoGranada;
        float fuerza;

        public Mapa Mapa => mapa;
        public HudCombate Hud { get; private set; }
        Arma arma => armas[enMano];

        /// <summary>La que lleva en la mano.</summary>
        public Arma Arma => arma;
        /// <summary>La suya, con la que empezó.</summary>
        public Arma Primera => armas[0];
        /// <summary>La que tomó del piso, o null.</summary>
        public Arma Segunda => armas[1];
        /// <summary>Tiene en la mano la que tomó del piso.</summary>
        public bool EnSegunda => enMano == 1;
        /// <summary>Las que le quedan.</summary>
        public int Granadas { get; private set; }
        /// <summary>Tiene una en la mano: saldrá al levantar el dedo.</summary>
        public bool GranadaLista => granadaLista;
        /// <summary>Con cuánta fuerza saldría ahora, de 0 a 1.</summary>
        public float Fuerza => fuerza;
        public Caminante Caminante => caminante;
        public MandosMapa Mandos => mandos;
        public BalasMapa Balas => balas;
        /// <summary>Le dio a un rival.</summary>
        public event Action<Rival> AlImpactar;
        public event Action AlDisparar;
        /// <summary>Soltó una granada. Quien escucha la pone a volar y avisa a los demás.</summary>
        public event Action<Lanzamiento> AlLanzar;

        /// <summary>Carga el mapa sin congelar la pantalla y deja al jugador en su sitio.</summary>
        /// <param name="puesto">Dónde empieza: ver <see cref="Mapa.Inicio"/>.</param>
        public static async Task<JugadorMapa> EntrarAsync(DatosMapa datos, int puesto, DatosPersonaje personaje, DatosArma arma, DatosCamuflaje camuflaje,
            Color color, bool porEscuadras = false)
        {
            var telon = TelonMapa.Bajar(datos);
            JugadorMapa jugador = null;
            try
            {
                Pasos.Suelo = datos.Suelo;
                // Los del menú ya no se ven: que dejen sitio en la memoria.
                Maniqui.Vaciar();
                var carga = Resources.LoadAsync<GameObject>("Mapas/" + datos.Clave);
                await carga;
                jugador = new GameObject("JugadorMapa").AddComponent<JugadorMapa>();
                jugador.Entrar(Instantiate((GameObject)carga.asset).GetComponent<Mapa>(), puesto, porEscuadras, personaje, arma, camuflaje, color);
                return jugador;
            }
            catch
            {
                if (jugador != null)
                    jugador.Salir();
                throw;
            }
            finally
            {
                telon.Subir();
            }
        }

        void Entrar(Mapa mapa, int puesto, bool porEscuadras, DatosPersonaje personaje, DatosArma datos, DatosCamuflaje camuflaje, Color color)
        {
            this.mapa = mapa;
            // Las demás cámaras, luces y oídos vuelven al salir.
            foreach (var otra in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                Apagar(otra);
            foreach (var otro in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                Apagar(otro);
            foreach (var otra in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!otra.transform.IsChildOf(mapa.transform))
                    Apagar(otra);
            }
            Physics.SyncTransforms();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = Preferencias.Cuadros;

            camara = new GameObject("CamaraMapa", typeof(AudioListener)).AddComponent<Camera>();
            camara.transform.SetParent(transform, false);
            camara.nearClipPlane = 0.04f;
            camara.farClipPlane = 130f;
            Muneco.Vista = camara;
            camara.clearFlags = CameraClearFlags.SolidColor;
            // Los bordes suaves los pone o los quita AjusteDeNitidez.
            camara.allowMSAA = true;
            // Los colores ya salen terminados de cada material: guardar más precisión solo gastaría fuerza del teléfono.
            camara.allowHDR = false;
            // La luz del mapa ya está calculada: nada proyecta sombras en vivo.
            camara.GetUniversalAdditionalCameraData().renderShadows = false;
            gameObject.AddComponent<AjusteDeNitidez>();

            inicio = mapa.Inicio(puesto, porEscuadras);
            caminante = Caminante.Crear(camara);
            caminante.transform.SetParent(transform, false);
            caminante.Colocar(inicio);
            balas = gameObject.AddComponent<BalasMapa>();

            this.personaje = personaje;
            mano = new GameObject("Mano").transform;
            mano.SetParent(camara.transform, false);
            mano.localScale = Vector3.one * EscalaDeArma;
            armas[0] = Arma.Crear(mano, datos, camuflaje, personaje);
            altavoz = gameObject.AddComponent<AudioSource>();
            (altavoz.spatialBlend, altavoz.playOnAwake, altavoz.volume) = (0f, false, Preferencias.Efectos);
            (sonidoAnilla, sonidoCambio, sonidoRecoger) = (Resources.Load<AudioClip>("Sonidos/granada_anilla"), Resources.Load<AudioClip>("Sonidos/arma_cambiar"),
                Resources.Load<AudioClip>("Sonidos/arma_recoger"));
            punteria = PunteriaGranada.Crear(transform);
            muneco = Muneco.Crear(personaje.Modelo, datos, camuflaje, color, true);
            caminante.AnguloDeMira = datos.AnguloDeMira;

            Hud = new GameObject("HudCombate").AddComponent<HudCombate>();
            Hud.PonerGranadas(ApuntarGranada);
            Hud.AlRecargar = () => arma.Recargar();
            mandos = MandosMapa.Crear(Hud);
            Hud.PonerBotonesDeCuerpo(caminante.Saltar, caminante.PulsarAgachar, () => Ver(!caminante.TerceraPersona),
                () => caminante.Apuntando = !caminante.Apuntando && !granadaLista);
            Hud.PonerBotonesDeEquipo(CambiarArma);
            PonerGranadas(0);
            MostrarArmas();
            Ver(PlayerPrefs.GetInt(PrefTercera, 0) == 1);
        }

        void Apagar(Behaviour pieza)
        {
            if (!pieza.enabled)
                return;
            pieza.enabled = false;
            apagados.Add(pieza);
        }

        void Ver(bool tercera)
        {
            caminante.TerceraPersona = tercera;
            Mostrarse();
            PlayerPrefs.SetInt(PrefTercera, tercera ? 1 : 0);
        }

        // Con el ojo en el telescopio no se ve ni el arma ni a sí mismo.
        void Mostrarse()
        {
            arma.Visible = !caminante.TerceraPersona && !telescopio;
            muneco.Visible = caminante.TerceraPersona && !telescopio;
        }

        // --- Dos armas ------------------------------------------------------------

        /// <summary>El arma que tomó del piso, en lugar de la que hubiera tomado antes. Null para quitársela.</summary>
        public void PonerSegunda(DatosArma datos, DatosCamuflaje camuflaje)
        {
            if (espectador || armas[1] == null && datos == null || armas[1] != null && armas[1].Datos == datos && armas[1].Camuflaje == camuflaje)
                return;
            var estaba = enMano == 1;
            if (armas[1] != null)
            {
                Destroy(armas[1].gameObject);
                armas[1] = null;
            }
            enMano = 0;
            if (datos != null)
            {
                armas[1] = Arma.Crear(mano, datos, camuflaje, personaje);
                armas[1].Guardar();
                altavoz.PlayOneShot(sonidoRecoger);
            }
            if (estaba)
                Empunar(datos == null ? 0 : 1);
            MostrarArmas();
        }

        /// <summary>Guarda la que lleva y saca la otra.</summary>
        public void CambiarArma()
        {
            if (espectador || armas[1] == null)
                return;
            Empunar(1 - enMano);
            altavoz.PlayOneShot(sonidoCambio);
            MostrarArmas();
        }

        void Empunar(int cual)
        {
            SoltarGranada();
            if (cual != enMano)
                arma.Guardar();
            enMano = cual;
            (caminante.Apuntando, caminante.Telescopio, telescopio) = (false, false, false);
            caminante.AnguloDeMira = arma.Datos.AnguloDeMira;
            arma.Sacar();
            muneco.Empunar(arma.Datos, arma.Camuflaje);
            Mostrarse();
        }

        void MostrarArmas()
        {
            var otra = armas[1 - enMano];
            Hud.MostrarArmas(arma.Datos, otra == null ? null : otra.Datos, otra == null ? 0 : otra.Balas);
        }

        // --- Granadas -------------------------------------------------------------

        /// <summary>Las que le quedan. Con ninguna, el botón se apaga.</summary>
        public void PonerGranadas(int cuantas)
        {
            Granadas = Mathf.Max(0, cuantas);
            if (Hud != null)
                Hud.MostrarGranadas(Granadas, granadaLista);
            if (Granadas == 0)
                SoltarGranada();
        }

        // Todo con el mismo dedo: se saca al pulsar el botón, sin soltarlo se apunta y se mide la fuerza, y sale al levantarlo.
        void LlevarGranada()
        {
            var pulsa = Hud.TomandoGranada;
            if (pulsa && !pulsandoGranada && Granadas > 0)
                TomarGranada();
            else if (!pulsa && pulsandoGranada && granadaLista)
            {
                var deToque = Time.time < inicioGranada + SegundosDeToque && movidoGranada < MovidoEnUnToque;
                if (deToque)
                    Hud.ExplicarGranada();
                if (deToque || Hud.CancelaGranada)
                    SoltarGranada();
                else
                    LanzarGranada();
            }
            pulsandoGranada = pulsa;
            if (!pulsa)
                movidoGranada = 0f;
            if (!granadaLista || Hud.CancelaGranada)
            {
                punteria.Esconder();
                return;
            }
            var cae = punteria.Mostrar(Tiro, caminante.TerceraPersona ? muneco.ManoDerecha : null) - caminante.transform.position;
            Hud.MostrarFuerza(fuerza, new Vector2(cae.x, cae.z).magnitude);
        }

        Lanzamiento Tiro => Granada.Preparar(caminante.Ojos, camara.transform.rotation, caminante.Marcha, fuerza);

        // Hacia los lados gira la vista; hacia arriba la manda más lejos y hacia abajo, más cerca. Lo que pase de los topes sube o baja la vista.
        void ApuntarGranada(Vector2 pixeles)
        {
            movidoGranada += pixeles.magnitude / Screen.height;
            if (!granadaLista)
            {
                mandos.Girar(pixeles);
                return;
            }
            var recorrido = RecorridoDeFuerza * Screen.height;
            var pedida = fuerza + pixeles.y / recorrido;
            fuerza = Mathf.Clamp01(pedida);
            mandos.Girar(new Vector2(pixeles.x, (pedida - fuerza) * recorrido));
        }

        // Si entra una llamada, el teléfono levanta el dedo por su cuenta: que no la tire.
        void OnApplicationFocus(bool enUso)
        {
            if (!enUso && !espectador && Hud != null)
                SoltarGranada();
        }

        void TomarGranada()
        {
            granadaLista = true;
            (inicioGranada, fuerza) = (Time.time, FuerzaAlSacar);
            caminante.Apuntando = false;
            arma.ConGranada = muneco.ConGranada = true;
            altavoz.PlayOneShot(sonidoAnilla);
            Hud.MostrarGranadas(Granadas, true);
        }

        void SoltarGranada()
        {
            if (!granadaLista)
                return;
            granadaLista = false;
            arma.ConGranada = muneco.ConGranada = false;
            punteria.Esconder();
            if (Hud != null)
                Hud.MostrarGranadas(Granadas, false);
        }

        void LanzarGranada()
        {
            var sale = Tiro;
            granadaLista = false;
            arma.Lanzar();
            muneco.Lanzar();
            punteria.Esconder();
            PonerGranadas(Granadas - 1);
            AlLanzar?.Invoke(sale);
        }

        /// <summary>El contorno de su personaje, el que se ve en tercera persona, del color de su escuadra.</summary>
        public void DeEscuadra(Color color) => muneco.DeEscuadra(color);

        /// <summary>Dónde se ve un punto del mapa, en píxeles. Con la z negativa, queda a la espalda.</summary>
        public Vector3 EnPantalla(Vector3 punto) => camara.WorldToScreenPoint(punto);

        /// <summary>Lo eliminaron y le quedan vidas: vuelve a su sitio, o a otro, con el arma llena.</summary>
        public void Reaparecer(Transform otro = null)
        {
            SoltarGranada();
            Muneco.Crear(muneco).Caer();
            caminante.Colocar(otro != null ? otro : inicio);
            // Vuelve solo con la suya: la otra se queda donde cayó.
            PonerSegunda(null, null);
            arma.Rellenar();
            // Un instante sin disparar, para que nadie gaste balas sin darse cuenta de que ha vuelto.
            finEspera = Time.time + 0.35f;
        }

        /// <summary>Se quedó sin vidas: cae y mira el resto de la partida desde arriba.</summary>
        public void Espectar()
        {
            if (espectador)
                return;
            SoltarGranada();
            espectador = true;
            muneco.Visible = true;
            muneco.Caer();
            Destroy(punteria.gameObject);
            foreach (var una in armas)
            {
                if (una != null)
                    Destroy(una.gameObject);
            }
            Destroy(Hud.gameObject);
            Destroy(mandos.gameObject);
            Destroy(caminante.gameObject);
        }

        /// <summary>Lo que ven los demás de este jugador.</summary>
        public Movimiento Estado(int puesto, int caidas) => new()
        {
            puesto = (byte)puesto, segunda = enMano == 1, recargando = arma.Recargando, postura = caminante.Postura, corriendo = caminante.Corriendo, enElAire = caminante.EnElAire, apuntando = caminante.Apuntando, posicion = caminante.transform.position, giro = caminante.Giro,
            altura = caminante.Altura, disparos = disparos, reapariciones = (byte)caidas,
            reloj = (ushort)((long)(Time.realtimeSinceStartupAsDouble * 1000.0) & 0xFFFF)
        };

        void Update()
        {
            if (espectador)
            {
                // Una vuelta lenta por encima del mapa.
                var lugar = Quaternion.Euler(0f, Time.time * 5f, 0f) * new Vector3(0f, 0.55f, -0.74f) * Mapa.Medio;
                camara.transform.SetPositionAndRotation(lugar, Quaternion.LookRotation(new Vector3(0f, 2f, 0f) - lugar));
                return;
            }

            // Cuanto más aumento, más despacio gira.
            var alApuntar = GiroAlApuntar * Mathf.Min(1f, arma.Datos.AnguloDeMira * 1.4f / AnguloCorriente) * Preferencias.Veces(Preferencias.SensibilidadMira);
            var giro = mandos.TomarGiro() * Mathf.Lerp(1f, alApuntar, caminante.Enfoque);
            caminante.SinMira = arma.Datos.Telescopica && arma.Recargando;
            var mira = arma.Datos.Telescopica && caminante.Enfoque > EnElCristal;
            if (mira != telescopio)
            {
                caminante.Telescopio = telescopio = mira;
                Mostrarse();
            }
            if (Hud.Disparando)
                finSinCorrer = Time.time + SegundosSinCorrer;
            caminante.Ocupado = Time.time < finSinCorrer;
            caminante.MantenerAgachar(Hud.Agachando);
            caminante.Mover(mandos.Paso, giro, mandos.Correr);
            Temblar();
            LlevarGranada();
            Hud.MostrarPeligro(Granada.Peligro(caminante.transform.position));
            arma.Acompanar(giro, caminante.Marcha.magnitude, caminante.EnElAire, caminante.Enfoque, caminante.Corriendo, caminante.Postura);
            muneco.transform.SetPositionAndRotation(caminante.transform.position, caminante.transform.rotation);
            muneco.Mover(caminante.Marcha, caminante.Altura);
            muneco.Ponerse(caminante.Postura, caminante.EnElAire, caminante.Apuntando);
            Hud.MostrarPostura(caminante.Postura);
            Hud.MostrarEnfoque(caminante.Apuntando, caminante.Enfoque, telescopio);
            arma.PonerSombra(muneco.EnSombra);
            if (arma.Recargando)
                muneco.Recargar();
            if (Hud.Disparando && !granadaLista && Time.time >= finEspera && arma.IntentarDisparar())
                Disparar();
        }

        // Una explosión cercana sacude la vista. La cámara vuelve a su sitio en el próximo fotograma.
        void Temblar()
        {
            var fuerza = Explosion.Temblor(caminante.Ojos);
            if (fuerza <= 0f)
                return;
            float Azar(float fila) => Mathf.PerlinNoise(Time.time * 27f, fila) - 0.5f;
            camara.transform.rotation *= Quaternion.Euler(new Vector3(Azar(1f), Azar(5f), Azar(9f)) * (7f * fuerza));
        }

        void Disparar()
        {
            disparos++;
            AlDisparar?.Invoke();
            muneco.Disparar();
            var rival = EnLaMira(out var punto, out var normal);
            balas.Trazar(caminante.TerceraPersona ? muneco.Boca : arma.Boca, punto, normal, rival != null);
            caminante.Girar(new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), 1f) * (arma.Datos.Retroceso * SubeAlDisparar * Mathf.Lerp(1f, SubidaAlApuntar, caminante.Enfoque)));
            if (rival == null)
                return;
            Hud.MarcarImpacto();
            if (!rival.Protegido)
                rival.Herir();
            AlImpactar?.Invoke(rival);
        }

        /// <summary>El rival al que daría un disparo ahora mismo, o null.</summary>
        /// <param name="normal">Hacia dónde mira lo que golpea, o cero si no golpea nada.</param>
        public Rival EnLaMira(out Vector3 punto, out Vector3 normal)
        {
            var rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            // En tercera persona no cuenta lo que hay entre la cámara y el jugador.
            rayo.origin += rayo.direction * Mathf.Max(0f, Vector3.Dot(caminante.Ojos - rayo.origin, rayo.direction));
            normal = Vector3.zero;
            punto = rayo.GetPoint(Alcance);
            Rival rival = null;
            if (Physics.Raycast(rayo, out var golpe, Alcance, Capas.Mapa | Capas.Jugadores))
            {
                (punto, normal) = (golpe.point, golpe.normal);
                rival = golpe.collider.GetComponentInParent<Rival>();
            }
            // Ni se dispara a través de la esquina que la cámara sí ve por encima.
            var camino = punto - caminante.Ojos;
            if (!Physics.Raycast(caminante.Ojos, camino, out var pared, camino.magnitude - 0.1f, Capas.Mapa))
                return rival;
            (punto, normal) = (pared.point, pared.normal);
            return null;
        }

        public void Salir()
        {
            foreach (var pieza in apagados)
            {
                if (pieza != null)
                    pieza.enabled = true;
            }
            // Un espectador ya no tiene mandos, y si el mapa no llegó a abrirse puede faltar cualquiera.
            foreach (var pieza in new Component[] { Hud, mandos, muneco, mapa })
            {
                if (pieza != null)
                    Destroy(pieza.gameObject);
            }
            Destroy(gameObject);
            Application.targetFrameRate = -1;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;
            // Las texturas del mapa ocupan mucho para dejarlas cargadas en el menú.
            Resources.UnloadUnusedAssets();
        }
    }
}
