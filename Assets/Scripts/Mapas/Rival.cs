using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Otro jugador dentro del mapa: se mueve con lo que llega por la red y recibe los disparos.</summary>
    public sealed class Rival : MonoBehaviour
    {
        const float SegundosProtegido = 2f;
        // Algo más que el cuerpo: en un teléfono apuntar fino cuesta.
        const float Alto = 1.95f;
        const float AltoAgachado = 1.4f;

        readonly RastroRival rastro = new();
        string personaje;
        DatosArma arma;
        DatosCamuflaje camuflaje;
        Color color;
        Transform inicio;
        Muneco muneco;
        CapsuleCollider cuerpo;
        BalasMapa balas;
        byte disparos;
        int caidas;
        float finProteccion;
        float altura;
        bool agachado;

        public string Id { get; private set; }
        public Color Color => color;
        public bool Vivo { get; private set; } = true;
        public bool Protegido => Time.time < finProteccion;

        /// <param name="caidas">Vidas que ya perdió, si se entra con la partida empezada.</param>
        public static Rival Crear(string id, string personaje, DatosArma arma, DatosCamuflaje camuflaje, Color color, Transform inicio, int caidas,
            BalasMapa balas)
        {
            var rival = new GameObject("Rival " + id) { layer = Capas.NumeroJugadores }.AddComponent<Rival>();
            (rival.Id, rival.personaje, rival.arma, rival.camuflaje, rival.color) = (id, personaje, arma, camuflaje, color);
            (rival.inicio, rival.caidas, rival.balas) = (inicio, caidas, balas);
            rival.cuerpo = rival.gameObject.AddComponent<CapsuleCollider>();
            rival.cuerpo.radius = 0.42f;
            rival.Agacharse(false);
            rival.transform.SetPositionAndRotation(inicio.position, inicio.rotation);
            rival.Aparecer();
            return rival;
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

        void Caer(bool vuelve)
        {
            muneco.transform.SetParent(null, true);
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

        void Agacharse(bool agachado)
        {
            this.agachado = agachado;
            cuerpo.height = agachado ? AltoAgachado : Alto;
            cuerpo.center = Vector3.up * (cuerpo.height / 2f);
        }

        void Aparecer()
        {
            Agacharse(false);
            muneco = Muneco.Crear(personaje, arma, camuflaje, color, false);
            muneco.transform.SetParent(transform, false);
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
            muneco.Postura(visto.agachado, visto.enElAire);
            if (visto.agachado != agachado)
                Agacharse(visto.agachado);
            if (visto.recargando)
                muneco.Recargar();
            if (visto.disparos == disparos)
                return;
            disparos = visto.disparos;
            muneco.Disparar();
            Trazar(Quaternion.Euler(-altura, visto.giro, 0f) * Vector3.forward);
        }

        // Aproximado: el teléfono de quien dispara es el que sabe a qué le dio.
        void Trazar(Vector3 hacia)
        {
            var ojos = transform.position + Vector3.up * (agachado ? Caminante.OjosAgachado : Caminante.OjosDePie);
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
