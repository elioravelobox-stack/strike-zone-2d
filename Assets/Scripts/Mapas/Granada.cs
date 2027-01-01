using System;
using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Una granada que alguien acaba de lanzar. Con esto cada teléfono dibuja el mismo vuelo.</summary>
    public struct Lanzamiento
    {
        /// <summary>Distinto del de <see cref="Movimiento"/>: por el tamaño se sabe qué llega.</summary>
        public const int Bytes = 14;
        const float PorMetro = 100f;

        /// <summary>De quién es: su sitio en la sala.</summary>
        public byte puesto;
        /// <summary>Cuántas ha lanzado ya, para que no salgan dos iguales.</summary>
        public byte numero;
        public Vector3 desde;
        public Vector3 velocidad;

        /// <summary>La misma, como la van a recibir los demás: redondeada al centímetro.</summary>
        public readonly Lanzamiento Redondeado
        {
            get
            {
                var datos = new byte[Bytes];
                Escribir(datos);
                Leer(datos, out var igual);
                return igual;
            }
        }

        public readonly void Escribir(byte[] destino)
        {
            (destino[0], destino[1]) = (puesto, numero);
            for (var i = 0; i < 3; i++)
            {
                Poner(destino, 2 + i * 2, desde[i]);
                Poner(destino, 8 + i * 2, velocidad[i]);
            }
        }

        /// <summary>False si los datos no son una granada.</summary>
        public static bool Leer(ReadOnlySpan<byte> origen, out Lanzamiento leido)
        {
            leido = default;
            if (origen.Length != Bytes || origen[0] >= Movimiento.Puestos)
                return false;
            (leido.puesto, leido.numero) = (origen[0], origen[1]);
            for (var i = 0; i < 3; i++)
            {
                leido.desde[i] = Corto(origen, 2 + i * 2) / PorMetro;
                leido.velocidad[i] = Corto(origen, 8 + i * 2) / PorMetro;
            }
            // Nadie la lanza más fuerte que esto: lo demás son datos estropeados.
            return leido.velocidad.sqrMagnitude < 40f * 40f;
        }

        static void Poner(byte[] destino, int en, float metros)
        {
            var valor = Mathf.Clamp(Mathf.RoundToInt(metros * PorMetro), short.MinValue, short.MaxValue);
            (destino[en], destino[en + 1]) = ((byte)valor, (byte)(valor >> 8));
        }

        static short Corto(ReadOnlySpan<byte> origen, int en) => (short)(origen[en] | origen[en + 1] << 8);
    }

    /// <summary>
    /// El vuelo de una granada, a pasos iguales en todos los teléfonos: cae, rebota en el mapa y rueda hasta pararse. Sirve también para
    /// dibujar por dónde irá antes de soltarla.
    /// </summary>
    public struct VueloGranada
    {
        public const float Paso = 1f / 60f;
        const float Gravedad = 15f;
        const float Grosor = 0.06f;

        public Vector3 lugar;
        public Vector3 velocidad;
        public bool quieta;

        public VueloGranada(Lanzamiento l) => (lugar, velocidad, quieta) = (l.desde, l.velocidad, false);

        /// <returns>La fuerza del golpe si acaba de chocar con algo, o cero.</returns>
        public float Avanzar(out Vector3 normal)
        {
            normal = Vector3.up;
            if (quieta)
                return 0f;
            velocidad += Vector3.down * (Gravedad * Paso);
            var tramo = velocidad * Paso;
            var largo = tramo.magnitude;
            if (!Physics.SphereCast(lugar, Grosor, tramo / largo, out var golpe, largo + 0.004f, Capas.Mapa))
            {
                lugar += tramo;
                return 0f;
            }
            normal = golpe.normal;
            lugar += tramo / largo * Mathf.Max(0f, golpe.distance - 0.004f);
            var contra = Vector3.Project(velocidad, golpe.normal);
            var fuerza = contra.magnitude;
            // Se lleva casi todo el golpe la pared; en el suelo, además, roza.
            velocidad = (velocidad - contra) * (golpe.normal.y > 0.6f ? 0.66f : 0.8f) - contra * 0.36f;
            quieta = golpe.normal.y > 0.6f && velocidad.sqrMagnitude < 0.35f;
            return fuerza;
        }
    }

    /// <summary>
    /// Una granada en el aire o en el suelo. Al acabarse la mecha estalla: el dibujo y el sonido salen en todos los teléfonos, y a quién
    /// alcanza lo decide solo el de quien la lanzó.
    /// </summary>
    public sealed class Granada : MonoBehaviour
    {
        /// <summary>Debe coincidir con estallar_granada en el SQL.</summary>
        public const int Dano = 50;
        /// <summary>En la práctica no acaba nunca la partida: se reponen al volver.</summary>
        public const int PorVida = 3;
        /// <summary>Metros a los que llega.</summary>
        public const float Alcance = 5f;
        /// <summary>Segundos desde que se suelta hasta que estalla.</summary>
        public const float Mecha = 2.4f;
        const float Rapidez = 15.5f;
        // Sale algo por encima de hacia donde se mira, como al lanzar de verdad.
        const float SubeAlLanzar = 9f;
        // De dejarla caer a unos pasos a tirarla lo más lejos que se puede. Cuanto más lejos, más arriba sale.
        const float RapidezFloja = 5f, RapidezFuerte = 21f;
        const float SubeFloja = 6f, SubeFuerte = 18f;

        static GameObject modelo;
        static AudioClip rebote;

        VueloGranada vuelo;
        float inicio;
        int pasos;
        float ultimoBote = float.MinValue;
        Vector3 vueltas;
        Action<Vector3> alEstallar;
        AudioSource altavoz;
        bool peligrosa;
        static readonly System.Collections.Generic.List<Granada> vivas = new();

        /// <summary>Si hay una de un rival tan cerca que conviene correr.</summary>
        public static bool Peligro(Vector3 lugar) => vivas.Exists(g => g.peligrosa && (g.vuelo.lugar - lugar).sqrMagnitude < (Alcance + 1.5f) * (Alcance + 1.5f));

        void OnEnable() => vivas.Add(this);

        void OnDisable() => vivas.Remove(this);

        /// <summary>El modelo, para llevarlo en la mano o por el aire.</summary>
        public static GameObject Modelo(Transform padre) =>
            Instantiate(modelo != null ? modelo : modelo = Resources.Load<GameObject>("Equipo/granada"), padre, false);

        /// <summary>Cómo sale de la mano de quien mira hacia un sitio.</summary>
        /// <param name="ojos">Desde dónde mira.</param>
        /// <param name="mira">Hacia dónde.</param>
        /// <param name="marcha">Lo que lleva andado se suma al tiro.</param>
        public static Lanzamiento Preparar(Vector3 ojos, Quaternion mira, Vector3 marcha) => Preparar(ojos, mira, marcha, Rapidez, SubeAlLanzar);

        /// <param name="fuerza">De 0 a 1. Cada poco que sube la lleva más o menos los mismos metros más allá.</param>
        public static Lanzamiento Preparar(Vector3 ojos, Quaternion mira, Vector3 marcha, float fuerza) => Preparar(ojos, mira, marcha,
            Mathf.Sqrt(Mathf.Lerp(RapidezFloja * RapidezFloja, RapidezFuerte * RapidezFuerte, fuerza)), Mathf.Lerp(SubeFloja, SubeFuerte, fuerza));

        static Lanzamiento Preparar(Vector3 ojos, Quaternion mira, Vector3 marcha, float rapidez, float sube)
        {
            var mano = ojos + mira * new Vector3(0.16f, 0.02f, 0.3f);
            // Pegado a una pared, la mano no pasa al otro lado.
            if (Physics.Linecast(ojos, mano, Capas.Mapa) || Physics.CheckSphere(mano, 0.07f, Capas.Mapa))
                mano = ojos;
            return new Lanzamiento { desde = mano, velocidad = mira * Quaternion.Euler(-sube, 0f, 0f) * Vector3.forward * rapidez + marcha * 0.5f }.Redondeado;
        }

        /// <summary>Si una explosión le da a alguien: a su alcance y sin una pared por medio.</summary>
        /// <param name="pies">Dónde está.</param>
        /// <param name="alto">Lo que levanta del suelo.</param>
        public static bool Alcanza(Vector3 centro, Vector3 pies, float alto)
        {
            var cerca = new Vector3(pies.x, Mathf.Clamp(centro.y, pies.y, pies.y + alto), pies.z);
            if ((cerca - centro).sqrMagnitude > Alcance * Alcance)
                return false;
            // Rebota en el suelo: se mira desde un poco más arriba.
            var desde = Physics.Raycast(centro, Vector3.up, 0.35f, Capas.Vista) ? centro : centro + Vector3.up * 0.3f;
            foreach (var parte in new[] { 0.7f, 0.95f, 0.2f })
            {
                if (!Physics.Linecast(desde, pies + Vector3.up * (alto * parte), Capas.Vista))
                    return true;
            }
            return false;
        }

        /// <param name="alEstallar">Dónde estalló. Null si la lanzó otro.</param>
        /// <param name="peligrosa">Es de un rival.</param>
        public static Granada Lanzar(Lanzamiento l, Action<Vector3> alEstallar, bool peligrosa = false)
        {
            var granada = new GameObject("Granada").AddComponent<Granada>();
            Mapa.Dejar(granada.transform);
            granada.transform.position = l.desde;
            // Algo más grande que en la mano: en la pantalla de un teléfono, de lejos, no se vería venir.
            Modelo(granada.transform).transform.localScale *= 1.6f;
            (granada.vuelo, granada.inicio, granada.alEstallar, granada.peligrosa) = (new VueloGranada(l), Time.time, alEstallar, peligrosa);
            granada.vueltas = new Vector3(520f, 40f, 130f);
            granada.altavoz = Explosion.Altavoz(granada.gameObject, 2f, 26f);
            if (rebote == null)
                rebote = Resources.Load<AudioClip>("Sonidos/granada_rebote");
            return granada;
        }

        void Update()
        {
            // Los que falten desde el último fotograma: el vuelo es el mismo vaya el teléfono a 30 o a 60.
            var toca = Mathf.Min(Mathf.FloorToInt((Time.time - inicio) / VueloGranada.Paso), Mathf.RoundToInt(Mecha / VueloGranada.Paso));
            for (; pasos < toca; pasos++)
            {
                var golpe = vuelo.Avanzar(out _);
                if (golpe <= 0f)
                    continue;
                vueltas *= vuelo.quieta ? 0f : 0.55f;
                if (golpe < 0.9f || Time.time < ultimoBote + 0.07f)
                    continue;
                ultimoBote = Time.time;
                altavoz.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
                altavoz.PlayOneShot(rebote, Mathf.Clamp01(golpe / 7f));
            }
            transform.position = vuelo.lugar;
            transform.Rotate(vueltas * Time.deltaTime, Space.Self);
            if (Time.time < inicio + Mecha)
                return;
            Explosion.Crear(vuelo.lugar);
            alEstallar?.Invoke(vuelo.lugar);
            Destroy(gameObject);
        }
    }
}
