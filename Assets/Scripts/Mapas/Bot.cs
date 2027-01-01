using System.Collections.Generic;
using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Contrincante de práctica que juega como una persona: solo sabe lo que ve y lo que oye, tarda en reaccionar, apunta con pulso
    /// humano, se mueve mientras dispara, se cubre para recargar o si le queda poca vida y busca a quien se le escapó.
    /// </summary>
    public sealed class Bot : Combatiente
    {
        const float VelocidadMaxima = 4.4f;
        const float Carrera = 6.1f;
        const float VelocidadTumbado = 1.4f;
        // Deslizándose sale así de rápido y acaba así de lento.
        const float DeslizaAlEmpezar = 8.4f, DeslizaAlAcabar = 3.4f;
        const float SegundosDeslizando = 0.75f;
        const float Aceleracion = 26f;
        const float FrenoAgachado = 0.5f;
        const float FrenoAlApuntar = 0.62f;
        const float Impulso = 7.1f;
        const float Gravedad = 20f;
        // Grados a cada lado que abarca la vista, tranquilo y peleando.
        const float VistaTranquila = 58f;
        const float VistaAlerta = 85f;
        const float SeOyenDisparos = 34f;
        const float SeOyenPasos = 9f;
        const float SeOyeCorrer = 15f;
        const float SegundosDeMemoria = 9f;
        // Muy poca vida: antes de seguir, a cubierto.
        const int VidaBaja = 35;

        /// <summary>Lo que recuerda de cada uno.</summary>
        sealed class Recuerdo
        {
            public Vector3 lugar;
            public float hora = float.MinValue;
            /// <summary>Segundos seguidos que lleva viéndolo.</summary>
            public float viendo;
            public bool visible;
            /// <summary>Lo que asoma: la cabeza, si el pecho queda tapado.</summary>
            public Vector3 blanco;
        }

        enum Plan { Rondar, Buscar, Cubrirse }

        readonly Dictionary<Combatiente, Recuerdo> recuerdos = new();
        readonly RejillaMapa rejilla;
        float habilidad;
        readonly float osadia;
        List<Vector3> ruta = new();
        Plan plan;
        Combatiente rival;
        float finPlan;
        float pausa;
        float finPausa;
        // Hacia dónde esquiva al pelear, y hasta cuándo.
        float lado = 1f;
        float finLado;
        float finAgachado;
        float finTumbado;
        Vector3 rumboAlDeslizarse;
        float finDeslizarse, proximoDeslizarse;
        // Los pies en el suelo, y lo que lo levanta el salto.
        Vector3 pie;
        float salto;
        float giroPorSegundo;
        float alturaPorSegundo;
        // Lo que se va la puntería, en grados: el pulso.
        Vector2 temblor;
        Vector2 retroceso;
        int enRafaga;
        float proximoDisparo;
        float finRecarga;
        float subida;
        float atascado, finAtasco;
        bool replanteado;
        // Hacia qué punto camina, cuánto se le ha acercado y por qué lado rodea lo que le estorba.
        Vector3 meta;
        float cerca, rodeo = 1f;
        const float GiroMaximo = 620f;
        float proximoSalto;

        public DatosArma Arma { get; }
        public float Altura { get; private set; }
        public int Balas { get; private set; }
        public bool Apuntando { get; private set; }
        public bool Recargando => Time.time < finRecarga;
        public bool EnElAire { get; private set; }
        public bool Corriendo { get; private set; }
        /// <summary>Los que lleva dados: cuentan hasta 255 y vuelven a empezar.</summary>
        public byte Disparos { get; private set; }
        /// <summary>De 0, torpe, a 1, muy fino.</summary>
        public float Habilidad { set => habilidad = value; }
        /// <summary>A quién tiene a tiro, para las pruebas.</summary>
        public Combatiente Rival => rival;

        /// <param name="habilidad">De 0, torpe, a 1, muy fino.</param>
        public Bot(string nombre, DatosArma arma, RejillaMapa rejilla, float habilidad)
        {
            (Nombre, Arma, this.rejilla, this.habilidad) = (nombre, arma, rejilla, Mathf.Clamp01(habilidad));
            osadia = Random.Range(0.25f, 0.9f);
            Balas = arma.Cargador;
        }

        /// <summary>Empieza de cero en otro sitio, sin acordarse de nadie.</summary>
        public void Aparecer(Vector3 lugar, float giro)
        {
            Lugar = pie = rejilla.AlCamino(lugar);
            (Giro, Altura, Velocidad, Postura, EnElAire, subida, salto) = (giro, 0f, Vector3.zero, Postura.DePie, false, 0f, 0f);
            (finAgachado, finTumbado, finDeslizarse, Corriendo) = (0f, 0f, 0f, false);
            (Balas, finRecarga, plan, rival, pausa) = (Arma.Cargador, 0f, Plan.Rondar, null, 0f);
            (giroPorSegundo, alturaPorSegundo, temblor, retroceso) = (0f, 0f, Vector2.zero, Vector2.zero);
            Esperar(Random.Range(0.1f, 0.6f));
            recuerdos.Clear();
            ruta.Clear();
        }

        /// <param name="t">Segundos desde la última vez, unas veinte veces por segundo.</param>
        /// <param name="disparar">Lo llama con cada bala: desde dónde y hacia dónde.</param>
        public void Pensar(float t, IReadOnlyList<Combatiente> todos, System.Action<Bot, Vector3, Vector3> disparar)
        {
            foreach (var otro in todos)
            {
                if (otro != this)
                    Percibir(otro, t);
            }
            var antes = rival;
            rival = Elegir();
            if (rival != null && rival != antes)
                (enRafaga, finLado) = (0, 0f);

            if (Balas == 0 && !Recargando && proximoDisparo < Time.time)
                Recargar();
            Decidir();
            Mover(t);
            Apuntar(t);
            if (rival != null)
                Disparar(disparar);
        }

        // --- Lo que sabe ----------------------------------------------------------------

        void Percibir(Combatiente otro, float t)
        {
            if (!recuerdos.TryGetValue(otro, out var r))
                recuerdos[otro] = r = new Recuerdo();
            var hacia = otro.Pecho - Ojos;
            var lejos = hacia.magnitude;
            var vista = rival != null || Time.time < UltimaHerida + 2f ? VistaAlerta : VistaTranquila;
            var angulo = Mathf.Abs(Mathf.DeltaAngle(Giro, Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg));
            r.visible = angulo < vista && !otro.Protegido && (Asoma(otro.Pecho, r) || Asoma(otro.Cabeza, r));
            if (r.visible)
            {
                r.viendo += t;
                (r.lugar, r.hora) = (otro.Lugar, Time.time);
                return;
            }
            r.viendo = Mathf.Max(0f, r.viendo - t * 2f);
            // Lo que oye le dice más o menos dónde está: peor cuanto más lejos.
            var suena = Time.time < otro.UltimoDisparo + 0.15f && lejos < SeOyenDisparos
                || otro.Postura is Postura.DePie or Postura.Deslizandose
                    && (lejos < SeOyenPasos && otro.Velocidad.sqrMagnitude > 9f || lejos < SeOyeCorrer && otro.Velocidad.sqrMagnitude > 27f);
            var leDio = Agresor == otro && Time.time < UltimaHerida + 0.15f;
            if (!suena && !leDio || Time.time < r.hora + 0.5f)
                return;
            var duda = Random.insideUnitCircle * (lejos * (leDio ? 0.05f : 0.12f));
            (r.lugar, r.hora) = (otro.Lugar + new Vector3(duda.x, 0f, duda.y), Time.time);
        }

        bool Asoma(Vector3 punto, Recuerdo r)
        {
            if (Physics.Linecast(Ojos, punto, Capas.Vista))
                return false;
            r.blanco = punto;
            return true;
        }

        // El que más cerca tenga, con preferencia por el que ya tenía y por quien le está dando.
        Combatiente Elegir()
        {
            var (mejor, nota) = ((Combatiente)null, float.MaxValue);
            foreach (var (otro, r) in recuerdos)
            {
                if (!r.visible)
                    continue;
                // De lejos o de reojo se tarda más en darse cuenta.
                var lejos = Vector3.Distance(otro.Lugar, Lugar);
                var reaccion = Mathf.Lerp(0.5f, 0.2f, habilidad) * (Time.time < UltimaHerida + 1.5f || rival != null ? 0.7f : 1f) + lejos * 0.004f;
                if (r.viendo < reaccion)
                    continue;
                var suya = lejos * (otro == rival ? 0.6f : 1f) * (otro == Agresor && Time.time < UltimaHerida + 3f ? 0.6f : 1f);
                if (suya < nota)
                    (mejor, nota) = (otro, suya);
            }
            return mejor;
        }

        /// <summary>El rastro más fresco de alguien a quien no ve.</summary>
        Recuerdo Rastro()
        {
            Recuerdo mejor = null;
            foreach (var r in recuerdos.Values)
            {
                if (!r.visible && Time.time < r.hora + SegundosDeMemoria && (mejor == null || r.hora > mejor.hora))
                    mejor = r;
            }
            return mejor;
        }

        // --- Lo que hace ----------------------------------------------------------------

        void Decidir()
        {
            var apurado = Vida <= VidaBaja && Time.time < UltimaHerida + 2.5f && osadia < 0.75f;
            var sinBalas = Recargando && rival != null && Arma.SegundosDeRecarga > 1f;
            if ((apurado || sinBalas) && plan != Plan.Cubrirse)
            {
                var peligro = rival ?? Agresor;
                if (peligro != null && rejilla.Escondite(pie, peligro.Ojos) is { } sitio)
                {
                    (plan, ruta, finPlan) = (Plan.Cubrirse, rejilla.Camino(pie, sitio), Time.time + Random.Range(1.6f, 3.4f));
                    return;
                }
            }
            if (plan == Plan.Cubrirse)
            {
                // A cubierto aprovecha para recargar; luego vuelve a por él.
                if (ruta.Count == 0 && rival == null && Balas < Arma.Cargador && !Recargando)
                    Recargar();
                if (Time.time < finPlan && (rival == null || ruta.Count > 0 || Recargando))
                    return;
                plan = Plan.Rondar;
                ruta.Clear();
            }
            if (rival != null)
            {
                ruta.Clear();
                plan = Plan.Rondar;
                return;
            }

            var rastro = Rastro();
            if (rastro != null && plan != Plan.Buscar)
            {
                (plan, ruta) = (Plan.Buscar, rejilla.Camino(pie, rastro.lugar));
                finPlan = Time.time + 7f;
            }
            else if (plan == Plan.Buscar && (ruta.Count == 0 || Time.time > finPlan))
            {
                // Llegó y no hay nadie: mira alrededor y sigue su ronda.
                foreach (var r in recuerdos.Values)
                    r.hora = float.MinValue;
                plan = Plan.Rondar;
                ruta.Clear();
                Esperar(Random.Range(0.3f, 1.2f));
            }
            if (Balas < Arma.Cargador * 0.6f && !Recargando && rastro == null)
                Recargar();
            if (plan != Plan.Rondar || ruta.Count > 0 || Time.time < finPausa)
                return;
            ruta = rejilla.Camino(pie, rejilla.LugarLibre());
            // A veces, al llegar, se queda un momento mirando.
            pausa = Random.value < 0.3f ? Random.Range(0.4f, 1.6f) : 0f;
        }

        void Esperar(float segundos) => finPausa = Time.time + segundos;

        void Recargar()
        {
            finRecarga = Time.time + Arma.SegundosDeRecarga;
            (Balas, enRafaga) = (Arma.Cargador, 0);
        }

        void Mover(float t)
        {
            var quiere = Vector3.zero;
            if (ruta.Count > 0)
            {
                var falta = Vector3.ProjectOnPlane(ruta[0] - Lugar, Vector3.up);
                if (falta.magnitude < 0.35f)
                {
                    ruta.RemoveAt(0);
                    if (ruta.Count == 0 && plan == Plan.Rondar)
                        Esperar(pausa);
                }
                quiere = falta.normalized;
                // Huyendo salta para que cueste darle, y de camino lo hace alguna vez, como cualquiera.
                if (falta.magnitude > 2f && Random.value < t * (plan == Plan.Cubrirse ? 0.5f : plan == Plan.Buscar ? 0.15f : 0.06f))
                    Saltar();
            }
            else if (rival != null && !Protegido)
                quiere = Pelear();
            Postura = EnElAire ? Postura.DePie : Time.time < finDeslizarse ? Postura.Deslizandose : Time.time < finTumbado ? Postura.Tumbado
                : Time.time < finAgachado ? Postura.Agachado : Postura.DePie;
            Apuntando = rival != null && !Recargando && Postura != Postura.Deslizandose && (rival.Lugar - Lugar).magnitude > Mathf.Lerp(13f, 7f, habilidad);

            // De espaldas y de lado se va más despacio, como quien juega. Yendo a un sitio lejano, corre.
            var frente = Quaternion.Euler(0f, Giro, 0f) * Vector3.forward;
            Corriendo = Postura == Postura.DePie && rival == null && ruta.Count > 0 && Vector3.Dot(quiere, frente) > 0.7f
                && (plan != Plan.Rondar || ruta.Count > 1 || Llano(ruta[0] - pie).magnitude > 3f);
            if (Corriendo && plan == Plan.Cubrirse && Velocidad.magnitude > 5f && Random.value < t * 1.6f)
                Deslizarse(quiere);
            var rapidez = Postura == Postura.Tumbado ? VelocidadTumbado : Corriendo ? Carrera
                : VelocidadMaxima * Mathf.Lerp(0.8f, 1f, Mathf.InverseLerp(-0.2f, 0.7f, Vector3.Dot(quiere, frente))) * (Postura == Postura.Agachado ? FrenoAgachado : 1f);
            Velocidad = Postura == Postura.Deslizandose
                ? rumboAlDeslizarse * Mathf.Lerp(DeslizaAlAcabar, DeslizaAlEmpezar, (finDeslizarse - Time.time) / SegundosDeslizando)
                : Vector3.MoveTowards(Velocidad, quiere * (rapidez * (Apuntando ? FrenoAlApuntar : 1f)), Aceleracion * t * (EnElAire ? 0.4f : 1f));
            var antes = pie;
            pie = rejilla.Paso(pie, Velocidad * t, ref rodeo);
            if (Llano(pie - antes - Velocidad * t).sqrMagnitude > 1e-6f)
                // Contra un muro no se sigue deslizando ni esquivando hacia él.
                finLado = finDeslizarse = 0f;
            if (antes.y - pie.y > 0.4f)
            {
                // Se ha bajado de algo: que caiga, en vez de aparecer abajo.
                salto += antes.y - pie.y;
                if (!EnElAire)
                    (EnElAire, subida) = (true, 0f);
            }

            if (EnElAire)
            {
                subida -= Gravedad * t;
                salto += subida * t;
                if (salto <= 0f)
                    (salto, EnElAire) = (0f, false);
            }
            Lugar = pie + Vector3.up * salto;

            // Si algo lo frena un rato, cambia de camino. Yendo a un sitio, lo que cuenta es acercarse.
            bool avanza;
            if (ruta.Count > 0)
            {
                var queda = Vector3.ProjectOnPlane(ruta[0] - Lugar, Vector3.up).magnitude;
                if (ruta[0] != meta)
                    (meta, cerca) = (ruta[0], float.MaxValue);
                avanza = queda < cerca - 0.05f;
                if (avanza)
                    cerca = queda;
            }
            else
                avanza = quiere == Vector3.zero || Llano(pie - antes).magnitude >= 0.6f * t;
            atascado = avanza ? 0f : atascado + t;
            if (avanza)
                replanteado = false;
            if (atascado >= 0.3f && !replanteado && ruta.Count > 0 && !EnElAire)
            {
                // Lo primero es volver a buscar por dónde se llega al mismo sitio desde donde está.
                replanteado = true;
                ruta = rejilla.Camino(pie, ruta[^1]);
                if (ruta.Count > 0)
                    (meta, cerca) = (ruta[0], Vector3.ProjectOnPlane(ruta[0] - Lugar, Vector3.up).magnitude);
                return;
            }
            if (atascado < 0.8f)
                return;
            (atascado, replanteado) = (0f, false);
            // Si acaba de pasarle, cambiar de camino no bastó: se aparta de lo que tenga al lado.
            if (!EnElAire)
                Lugar = pie = rejilla.AlCamino(pie, Time.time < finAtasco);
            finAtasco = Time.time + 4f;
            ruta = rejilla.Camino(pie, rejilla.LugarLibre());
        }

        static Vector3 Llano(Vector3 v) => new(v.x, 0f, v.z);

        void Deslizarse(Vector3 rumbo)
        {
            if (EnElAire || Time.time < proximoDeslizarse || rumbo.sqrMagnitude < 0.1f)
                return;
            (rumboAlDeslizarse, finDeslizarse, proximoDeslizarse) = (rumbo.normalized, Time.time + SegundosDeslizando, Time.time + Random.Range(3f, 7f));
        }

        // Esquiva de lado sin perderlo de vista y busca la distancia a la que su arma rinde más.
        Vector3 Pelear()
        {
            var hacia = Vector3.ProjectOnPlane(rival.Lugar - Lugar, Vector3.up);
            var lejos = hacia.magnitude;
            hacia.Normalize();
            if (Time.time > finLado)
            {
                lado = Random.value < 0.75f ? -lado : Random.value < 0.5f ? 0f : lado;
                finLado = Time.time + Random.Range(0.35f, 1.1f);
                if (lejos > 20f && Random.value < 0.16f)
                    finTumbado = Time.time + Random.Range(1.4f, 3f);
                else if (lejos > 9f && Random.value < 0.22f)
                    finAgachado = Time.time + Random.Range(0.6f, 1.6f);
                else if (lejos < 13f && lado != 0f && Random.value < 0.1f + 0.16f * habilidad)
                    Deslizarse(Vector3.Cross(Vector3.up, hacia) * lado + hacia * 0.4f);
                else if (lejos < 18f && Random.value < 0.25f * habilidad + 0.06f)
                    Saltar();
            }
            // Tumbado y con alguien encima se pone de pie.
            if (lejos < 11f)
                finTumbado = 0f;
            var cerca = Mathf.Clamp((lejos - Arma.Distancia) / 5f, -1f, 1f);
            // Uno osado se echa encima; otro guarda la distancia.
            if (cerca > 0f)
                cerca *= Mathf.Lerp(0.35f, 1f, osadia);
            var rumbo = hacia * cerca + Vector3.Cross(Vector3.up, hacia) * (lado * Mathf.Lerp(0.6f, 1f, habilidad));
            return Vector3.ClampMagnitude(rumbo, 1f);
        }

        void Saltar()
        {
            if (EnElAire || Time.time < proximoSalto)
                return;
            (EnElAire, subida, proximoSalto) = (true, Impulso, Time.time + Random.Range(1.5f, 4f));
            finTumbado = finDeslizarse = 0f;
        }

        void Apuntar(float t)
        {
            Vector3 punto;
            var rapido = 0.17f;
            if (rival != null)
            {
                var r = recuerdos[rival];
                // Apunta al pecho; los buenos suben a la cabeza de vez en cuando.
                punto = r.blanco;
                rapido = Mathf.Lerp(0.13f, 0.065f, habilidad);
                // El pulso mejora cuanto más lo sigue y empeora si alguno de los dos se mueve.
                var cruza = Vector3.ProjectOnPlane(rival.Velocidad - Velocidad, (punto - Ojos).normalized).magnitude;
                var pulso = Mathf.Lerp(2.9f, 0.95f, habilidad) * (1f + 1.3f * Mathf.Exp(-r.viendo / 0.45f)) * (0.8f + 0.09f * cruza)
                    * (Apuntando ? 0.6f : 1f) * (EnElAire ? 1.8f : Postura == Postura.Tumbado ? 0.75f : Postura == Postura.Deslizandose ? 1.4f : 1f);
                temblor += (-temblor * 5f + Random.insideUnitCircle * (pulso * 11f)) * t;
                temblor = Vector2.ClampMagnitude(temblor, pulso * 2.4f);
            }
            else
            {
                temblor = Vector2.zero;
                if (Time.time < UltimaHerida + 1.2f && Agresor != null && recuerdos.TryGetValue(Agresor, out var quien))
                    (punto, rapido) = (quien.lugar + Vector3.up * 1.3f, 0.1f);
                else if (plan == Plan.Buscar && Rastro() is { } rastro && (rastro.lugar - Lugar).sqrMagnitude > 4f)
                    punto = rastro.lugar + Vector3.up * 1.3f;
                else if (ruta.Count > 0)
                {
                    // Mira hacia donde va y, de paso, un poco a los lados.
                    var adelante = Vector3.ProjectOnPlane(ruta[Mathf.Min(1, ruta.Count - 1)] - Lugar, Vector3.up).normalized;
                    punto = Ojos + Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.9f + osadia * 20f) * 24f, 0f) * adelante * 6f;
                }
                else
                    punto = Ojos + Quaternion.Euler(0f, Giro + Mathf.Sin(Time.time * 1.3f + osadia * 20f) * 40f, 0f) * Vector3.forward * 6f;
            }

            var hacia = punto - Ojos;
            retroceso = Vector2.Lerp(retroceso, Vector2.zero, 1f - Mathf.Exp(-7f * t));
            var giro = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg + temblor.x + retroceso.x;
            var altura = Mathf.Atan2(hacia.y, new Vector2(hacia.x, hacia.z).magnitude) * Mathf.Rad2Deg + temblor.y + retroceso.y;
            // Si el teléfono da un tirón, el cálculo se pasaría de rápido: nadie se gira de un salto.
            Giro = Mathf.MoveTowardsAngle(Giro, Mathf.SmoothDampAngle(Giro, giro, ref giroPorSegundo, rapido, GiroMaximo, t), GiroMaximo * t);
            Altura = Mathf.Clamp(Mathf.SmoothDampAngle(Altura, altura, ref alturaPorSegundo, rapido, 400f, t), -70f, 70f);
        }

        void Disparar(System.Action<Bot, Vector3, Vector3> disparar)
        {
            if (Recargando || Protegido || Balas == 0 || Time.time < proximoDisparo || plan == Plan.Cubrirse && Vida <= VidaBaja)
                return;
            var r = recuerdos[rival];
            var hacia = r.blanco - Ojos;
            var lejos = hacia.magnitude;
            var mira = Quaternion.Euler(-Altura, Giro, 0f) * Vector3.forward;
            // Aprieta cuando cree tenerlo en la mira, no cuando seguro que le da.
            if (Vector3.Angle(mira, hacia) > Mathf.Atan2(0.55f, lejos) * Mathf.Rad2Deg + 1.6f || lejos > 60f)
                return;
            UltimoDisparo = Time.time;
            Disparos++;
            Balas--;
            var abre = Random.insideUnitCircle * (Apuntando ? 0.25f : 0.7f);
            disparar(this, Ojos, Quaternion.Euler(-Altura + abre.y, Giro + abre.x, 0f) * Vector3.forward);
            retroceso += new Vector2(Random.Range(-0.4f, 0.4f), Arma.Retroceso * Mathf.Lerp(0.8f, 0.35f, habilidad));

            // De lejos dispara en ráfagas cortas; de cerca, sin soltar el gatillo.
            var tiros = lejos < 8f ? 40 : lejos < 18f ? 7 : 4;
            var suelta = ++enRafaga >= tiros && Arma.SegundosEntreDisparos < 0.3f;
            proximoDisparo = Time.time + Arma.SegundosEntreDisparos * Random.Range(1f, 1.12f) + (suelta ? Random.Range(0.18f, 0.5f) : 0f);
            if (suelta)
                enRafaga = 0;
        }
    }
}
