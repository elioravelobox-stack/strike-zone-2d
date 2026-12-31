using System.Collections.Generic;
using LightWars.Combate;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightWars.Mapas
{
    /// <summary>Las armas de los eliminados, tiradas en el piso durante un minuto. Quien pasa por encima puede tomarlas.</summary>
    public sealed class ArmasSueltas : MonoBehaviour
    {
        public const float Segundos = 60f;
        // Metros a los que se alcanzan, a los lados y de alto.
        const float Cerca = 1.25f, DeAlto = 1.5f;
        // Al final parpadea, para que se sepa que se va.
        const float SegundosDeAviso = 8f;
        static readonly int Tinte = Shader.PropertyToID("_Tinte");
        static readonly int Fuerza = Shader.PropertyToID("_Fuerza");
        static readonly Color Luz = new(0.95f, 0.62f, 0.16f);

        public sealed class Suelta
        {
            public long id;
            public DatosArma arma;
            public DatosCamuflaje camuflaje;
            public Vector3 lugar;
            internal float fin;
            internal GameObject objeto;
            internal Renderer aro;
        }

        readonly Dictionary<long, Suelta> todas = new();
        readonly List<long> viejas = new();
        Material pintura;
        MaterialPropertyBlock bloque;

        public ICollection<Suelta> Todas => todas.Values;

        public bool Hay(long id) => todas.ContainsKey(id);

        /// <param name="lugar">Los pies de quien cayó. Si saltaba, el arma cae hasta el suelo.</param>
        public void Poner(long id, DatosArma arma, DatosCamuflaje camuflaje, Vector3 lugar)
        {
            if (todas.ContainsKey(id))
                return;
            var hay = Physics.Raycast(lugar + Vector3.up * 0.6f, Vector3.down, out var piso, 12f, Capas.Mapa);
            var (sitio, normal) = hay ? (piso.point, piso.normal) : (lugar, Vector3.up);
            var objeto = new GameObject("Arma suelta");
            objeto.transform.SetParent(transform, false);
            objeto.transform.SetPositionAndRotation(sitio, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, id * 137f % 360f, 0f));
            // De costado, con el cañón algo levantado: se reconoce de lejos qué arma es.
            var tumbada = new GameObject("Tumbada").transform;
            tumbada.SetParent(objeto.transform, false);
            var modelo = new ModeloArma(tumbada, arma.Clave, camuflaje);
            modelo.Mover(float.MaxValue, null);
            var largo = modelo.Culata + tumbada.InverseTransformPoint(modelo.Boca).z;
            tumbada.SetLocalPositionAndRotation(new Vector3(0f, 0.09f, -(largo / 2f - modelo.Culata)), Quaternion.Euler(-4f, 0f, 78f));

            var aro = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(aro.GetComponent<Collider>());
            aro.name = "Aro";
            aro.transform.SetParent(objeto.transform, false);
            aro.transform.SetLocalPositionAndRotation(Vector3.up * 0.025f, Quaternion.Euler(90f, 0f, 0f));
            aro.transform.localScale = Vector3.one * 1.5f;
            var pintor = aro.GetComponent<Renderer>();
            if (pintura == null)
            {
                pintura = new Material(Resources.Load<Shader>("Mapas/MapaAro"));
                pintura.SetColor(Tinte, Luz);
            }
            pintor.sharedMaterial = pintura;
            foreach (var pieza in objeto.GetComponentsInChildren<Renderer>(true))
                (pieza.shadowCastingMode, pieza.receiveShadows) = (ShadowCastingMode.Off, false);
            todas[id] = new Suelta { id = id, arma = arma, camuflaje = camuflaje, lugar = sitio, fin = Time.time + Segundos, objeto = objeto, aro = pintor };
        }

        public void Quitar(long id)
        {
            if (!todas.Remove(id, out var suelta))
                return;
            Destroy(suelta.objeto);
        }

        /// <summary>Quita las que ya no están en la lista.</summary>
        public void Dejar(System.Predicate<long> sigue)
        {
            viejas.Clear();
            foreach (var id in todas.Keys)
            {
                if (!sigue(id))
                    viejas.Add(id);
            }
            foreach (var id in viejas)
                Quitar(id);
        }

        /// <summary>La que tiene más cerca de los pies, si alcanza alguna y le sirve.</summary>
        public Suelta Alcanza(Vector3 pies, System.Predicate<Suelta> sirve)
        {
            var (mejor, lejos) = ((Suelta)null, Cerca);
            foreach (var suelta in todas.Values)
            {
                var hasta = suelta.lugar - pies;
                var llano = new Vector2(hasta.x, hasta.z).magnitude;
                if (Mathf.Abs(hasta.y) < DeAlto && llano < lejos && sirve(suelta))
                    (mejor, lejos) = (suelta, llano);
            }
            return mejor;
        }

        /// <summary>
        /// Al pasar por encima de una: si no lleva segunda arma se la queda, aunque sea igual a la suya, y si ya lleva, sale un botón para cambiarla por esa.
        /// </summary>
        public void Ofrecer(JugadorMapa jugador, System.Action<Suelta> tomar)
        {
            var suelta = Alcanza(jugador.Caminante.transform.position, s => jugador.Segunda == null || s.arma != jugador.Primera.Datos && s.arma != jugador.Segunda.Datos);
            if (suelta != null && jugador.Segunda == null)
            {
                jugador.Hud.OfrecerArma(null, null);
                tomar(suelta);
            }
            else
                jugador.Hud.OfrecerArma(suelta?.arma.Nombre, suelta == null ? null : () => tomar(suelta));
        }

        void Update()
        {
            viejas.Clear();
            bloque ??= new MaterialPropertyBlock();
            foreach (var suelta in todas.Values)
            {
                var queda = suelta.fin - Time.time;
                if (queda <= 0f)
                {
                    viejas.Add(suelta.id);
                    continue;
                }
                if (queda > SegundosDeAviso)
                    continue;
                bloque.SetFloat(Fuerza, 0.35f + 0.65f * Mathf.PingPong(queda * 3f, 1f));
                suelta.aro.SetPropertyBlock(bloque);
            }
            foreach (var id in viejas)
                Quitar(id);
        }

        void OnDestroy() => Destroy(pintura);
    }
}
