using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>La curva que seguirá la granada si se suelta ahora, y un aro donde acabará.</summary>
    public sealed class PunteriaGranada : MonoBehaviour
    {
        // Un punto de la curva cada tantos pasos del vuelo.
        const int PasosPorPunto = 3;
        static readonly int Tinte = Shader.PropertyToID("_Tinte");
        // Un filo oscuro: solo con luz, sobre la arena no se vería.
        static readonly int Borde = Shader.PropertyToID("_Borde");
        static readonly Color Luz = new(1f, 0.78f, 0.35f);

        readonly Vector3[] puntos = new Vector3[Mathf.CeilToInt(Granada.Mecha / VueloGranada.Paso) / PasosPorPunto + 2];
        LineRenderer curva;
        Transform aro;
        Material pinturaCurva, pinturaAro;

        public static PunteriaGranada Crear(Transform padre)
        {
            var punteria = new GameObject("Punteria").AddComponent<PunteriaGranada>();
            punteria.transform.SetParent(padre, false);
            punteria.Construir();
            punteria.Esconder();
            return punteria;
        }

        void Construir()
        {
            pinturaCurva = new Material(Resources.Load<Shader>("Mapas/MapaTrazo"));
            pinturaCurva.SetColor(Tinte, Luz);
            pinturaCurva.SetFloat(Borde, 0.75f);
            curva = gameObject.AddComponent<LineRenderer>();
            curva.sharedMaterial = pinturaCurva;
            curva.useWorldSpace = true;
            (curva.startWidth, curva.endWidth) = (0.045f, 0.13f);
            (curva.shadowCastingMode, curva.receiveShadows) = (UnityEngine.Rendering.ShadowCastingMode.Off, false);
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(suelo.GetComponent<Collider>());
            suelo.name = "Aro";
            pinturaAro = new Material(Resources.Load<Shader>("Mapas/MapaAro"));
            pinturaAro.SetColor(Tinte, Luz);
            pinturaAro.SetFloat(Borde, 0.7f);
            suelo.GetComponent<Renderer>().sharedMaterial = pinturaAro;
            aro = suelo.transform;
            aro.SetParent(transform, false);
            aro.localScale = Vector3.one * 1.5f;
        }

        /// <param name="mano">De dónde sale el dibujo, o null para que salga de la vista. El vuelo es el mismo.</param>
        /// <returns>Dónde acabará.</returns>
        public Vector3 Mostrar(Lanzamiento l, Vector3? mano)
        {
            gameObject.SetActive(true);
            var vuelo = new VueloGranada(l);
            var (cuantos, dibuja, suelo) = (0, true, Vector3.up);
            // Lo primero va pegado al ojo: se empieza un poco más allá.
            var salto = mano == null ? 4 : 1;
            if (mano != null)
                puntos[cuantos++] = mano.Value;
            for (var i = 1; i * VueloGranada.Paso <= Granada.Mecha && !vuelo.quieta; i++)
            {
                var golpe = vuelo.Avanzar(out var normal);
                if (golpe > 0f)
                    suelo = normal;
                if (dibuja && (golpe > 0f || i % PasosPorPunto == 0 && i > salto) && cuantos < puntos.Length)
                    puntos[cuantos++] = vuelo.lugar;
                // Después del primer rebote solo importa dónde se para.
                dibuja &= golpe <= 0f;
            }
            curva.positionCount = cuantos;
            curva.SetPositions(puntos);
            var debajo = Physics.Raycast(vuelo.lugar, Vector3.down, out var piso, 3f, Capas.Mapa);
            var (lugar, arriba) = debajo ? (piso.point, piso.normal) : (vuelo.lugar, suelo);
            aro.SetPositionAndRotation(lugar + arriba * 0.03f, Quaternion.LookRotation(-arriba, Mathf.Abs(arriba.y) > 0.9f ? Vector3.forward : Vector3.up));
            return lugar;
        }

        public void Esconder() => gameObject.SetActive(false);

        void OnDestroy()
        {
            Destroy(pinturaCurva);
            Destroy(pinturaAro);
        }
    }
}
