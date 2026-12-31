using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Otro jugador dentro del mapa: se mueve con lo que llega por la red y recibe los disparos. Si es de la misma escuadra, las balas
    /// lo atraviesan.
    /// </summary>
    public sealed class Rival : MonoBehaviour
    {
        const float SegundosProtegido = 2f;
        // Algo más que el cuerpo: en un teléfono apuntar fino cuesta.
        const float Margen = 0.14f;
        const float Grosor = 0.42f;

        readonly RastroRival rastro = new();
        string personaje;
        DatosArma arma;
        DatosCamuflaje camuflaje;
        Color color;
        Color escuadra;
        Transform inicio;
        Muneco muneco;
        CapsuleCollider cuerpo;
        DatosArma segunda;
        DatosCamuflaje camuflajeDeSegunda;
        float proximoApoyo;
        BalasMapa balas;
        byte disparos;
        int caidas;
        float finProteccion;
        float altura;
        Postura postura;

        public string Id { get; private set; }
        public Color Color => color;
        public bool Companero { get; private set; }
        /// <summary>Un punto algo por encima de la cabeza.</summary>
        public Vector3 SobreLaCabeza => transform.position + Vector3.up * (Medidas.Alto(postura) + 0.39f);
        public bool Vivo { get; private set; } = true;
        /// <summary>Tiene en la mano el arma que tomó del piso.</summary>
        public bool EnSegunda { get; private set; }
        public Postura Postura => postura;
        public bool Protegido => Time.time < finProteccion;
        /// <summary>Cuándo y dónde disparó por última vez: disparar lo delata en el plano de los demás.</summary>
        public float UltimoDisparo { get; private set; } = float.MinValue;
        public Vector3 LugarDelDisparo { get; private set; }

        /// <param name="caidas">Vidas que ya perdió, si se entra con la partida empezada.</param>
        public static Rival Crear(string id, string personaje, DatosArma arma, DatosCamuflaje camuflaje, Color color, Transform inicio, int caidas,
            BalasMapa balas)
        {
            var rival = new GameObject("Rival " + id) { layer = Capas.NumeroJugadores }.AddComponent<Rival>();
            (rival.Id, rival.personaje, rival.arma, rival.camuflaje, rival.color) = (id, personaje, arma, camuflaje, color);
            (rival.inicio, rival.caidas, rival.balas) = (inicio, caidas, balas);
            // Aparte, para poder inclinarlo cuando se tumba en una escalera.
            var alcance = new GameObject("Cuerpo") { layer = Capas.NumeroJugadores };
            alcance.transform.SetParent(rival.transform, false);
            rival.cuerpo = alcance.AddComponent<CapsuleCollider>();
            rival.cuerpo.radius = Grosor;
            rival.Ponerse(Postura.DePie);
            rival.transform.SetPositionAndRotation(inicio.position, inicio.rotation);
            rival.Aparecer();
            return rival;
        }

        /// <summary>Solo en las partidas por escuadras.</summary>
        public void DeEscuadra(Color color, bool companero)
        {
            escuadra = color;
            Companero = companero;
            muneco.DeEscuadra(color);
            // Ni tapa los disparos de los suyos ni les cierra el paso.
            cuerpo.enabled = !companero;
        }

        public void Recibir(Movimiento m)
        {
            if (!rastro.Hay)
                disparos = m.disparos;
            rastro.Anotar(m, Time.time);
        }

        /// <summary>
        /// Vidas que ha perdido. Lo puede decir antes la sala o el propio jugador: vale el primero que llegue.
        /// Si le quedan más, vuelve a aparecer en su sitio.
        /// </summary>
        public void AnotarCaidas(int total, bool vivo)
        {
            if (!Vivo || total <= caidas && vivo)
                return;
            caidas = Mathf.Max(caidas, total);
            Caer(vivo);
        }

        /// <summary>Dónde vuelve a aparecer la próxima vez.</summary>
        public void CambiarInicio(Transform otro) => inicio = otro;

        /// <summary>Le dio una bala.</summary>
        public void Herir() => muneco.Herir();

        /// <summary>El arma que tomó del piso. Null si no lleva.</summary>
        public void PonerSegunda(DatosArma datos, DatosCamuflaje camuflaje)
        {
            (segunda, camuflajeDeSegunda) = (datos, camuflaje);
            if (datos == null)
                Empunar(false);
        }

        void Empunar(bool laSegunda)
        {
            EnSegunda = laSegunda && segunda != null;
            if (EnSegunda)
                muneco.Empunar(segunda, camuflajeDeSegunda);
            else
                muneco.Empunar(arma, camuflaje);
        }

        /// <summary>Acaba de tirar una granada.</summary>
        public void Lanzar() => muneco.Lanzar();

        void Caer(bool vuelve)
        {
            // Al volver a su sitio ya no está donde disparó.
            UltimoDisparo = float.MinValue;
            // Se suelta del rival, que vuelve a su sitio.
            muneco.Soltarse();
            muneco.Caer();
            if (vuelve)
            {
                transform.SetPositionAndRotation(inicio.position, inicio.rotation);
                Aparecer();
                finProteccion = Time.time + SegundosProtegido;
                return;
            }
            Vivo = false;
            cuerpo.enabled = false;
        }

        void Ponerse(Postura postura)
        {
            this.postura = postura;
            (cuerpo.transform.localRotation, cuerpo.transform.localPosition, proximoApoyo) = (Quaternion.identity, Vector3.zero, 0f);
            if (postura == Postura.Tumbado)
            {
                // Tendido hacia atrás, a lo largo del suelo.
                (cuerpo.direction, cuerpo.radius) = (2, Medidas.Alto(postura) / 2f + 0.06f);
                cuerpo.height = Medidas.CabezaTumbado - Medidas.PiesTumbado + 2f * Margen;
                cuerpo.center = new Vector3(0f, cuerpo.radius, (Medidas.CabezaTumbado + Medidas.PiesTumbado) / 2f);
                return;
            }
            (cuerpo.direction, cuerpo.radius, cuerpo.height) = (1, Grosor, Medidas.Alto(postura) + Margen);
            cuerpo.center = Vector3.up * (cuerpo.height / 2f);
        }

        void Aparecer()
        {
            Ponerse(Postura.DePie);
            // Al volver empieza otra vez solo con la suya.
            EnSegunda = false;
            muneco = Muneco.Crear(personaje, arma, camuflaje, color, false);
            muneco.transform.SetParent(transform, false);
            muneco.DeEscuadra(escuadra);
        }

        void Update()
        {
            if (!Vivo)
                return;
            muneco.Proteger(Protegido);
            if (!rastro.Hay)
                return;

            var visto = rastro.Ver(Time.time, out var velocidad);
            // Cuentan de 0 a 255 y vuelven a empezar.
            var nuevas = (sbyte)(byte)(visto.reapariciones - caidas);
            if (nuevas > 0)
                AnotarCaidas(caidas + nuevas, vivo: true);
            else if (nuevas < 0)
            {
                // Todavía no sabe que lo eliminaron: lo que manda es de su vida anterior.
                muneco.Mover(Vector3.zero, 0f);
                disparos = visto.disparos;
                return;
            }
            altura = visto.altura;
            transform.SetPositionAndRotation(visto.posicion, Quaternion.Euler(0f, visto.giro, 0f));
            muneco.Mover(velocidad, altura);
            muneco.Ponerse(visto.postura, visto.enElAire, visto.apuntando);
            if (visto.postura != postura)
                Ponerse(visto.postura);
            if (postura == Postura.Tumbado && Time.time >= proximoApoyo)
            {
                // Tumbado en una escalera, las balas le dan donde se le ve.
                proximoApoyo = Time.time + 0.1f;
                var (grados, alza) = Apoyo.Medir(visto.posicion, visto.giro);
                cuerpo.transform.SetLocalPositionAndRotation(Vector3.up * alza, Quaternion.Euler(-grados, 0f, 0f));
            }
            if (visto.segunda != EnSegunda && (segunda != null || EnSegunda))
                Empunar(visto.segunda);
            if (visto.recargando)
                muneco.Recargar();
            if (visto.disparos == disparos)
                return;
            disparos = visto.disparos;
            (UltimoDisparo, LugarDelDisparo) = (Time.time, visto.posicion);
            muneco.Disparar();
            Trazar(Quaternion.Euler(-altura, visto.giro, 0f) * Vector3.forward);
        }

        // Aproximado: el teléfono de quien dispara es el que sabe a qué le dio.
        void Trazar(Vector3 hacia)
        {
            var ojos = transform.position + Vector3.up * Medidas.Ojos(postura);
            var hay = Physics.Raycast(ojos + hacia * 0.6f, hacia, out var golpe, 90f, Capas.Mapa);
            balas.Trazar(muneco.Boca, hay ? golpe.point : ojos + hacia * 90f, hay ? golpe.normal : Vector3.zero, false);
        }

        void OnDestroy()
        {
            if (muneco != null)
                Destroy(muneco.gameObject);
        }
    }
}
