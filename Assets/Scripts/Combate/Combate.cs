using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Práctica de tiro sobre la cámara: reparte drones alrededor del jugador y resuelve los disparos.
    /// Vale con y sin ARCore, porque solo necesita la cámara activa.
    /// </summary>
    public sealed class Combate : MonoBehaviour
    {
        const int DronesALaVez = 3;
        const float SegundosParaEmpezar = 0.8f;
        const float SegundosParaReaparecer = 1.2f;
        const float Alcance = 100f;

        readonly List<Dron> drones = new();
        Camera camara;
        Material materialBase;
        Arma arma;
        HudCombate hud;
        int derribados;

        /// <summary>Datos de cámara que se muestran en pequeño durante las pruebas.</summary>
        public System.Func<string> Diagnostico { get; set; }

        /// <param name="materialBase">Material de la escena que se copia para el arma y los drones.</param>
        public void Iniciar(Camera camara, Material materialBase)
        {
            this.camara = camara;
            this.materialBase = materialBase;
            derribados = 0;

            arma = Arma.Crear(camara.transform, materialBase);
            hud = new GameObject("HudCombate").AddComponent<HudCombate>();
            hud.AlRecargar = arma.Recargar;
            StartCoroutine(Repartir());
        }

        public void Detener()
        {
            StopAllCoroutines();
            foreach (var dron in drones)
                Destroy(dron.gameObject);
            drones.Clear();

            if (arma != null)
                Destroy(arma.gameObject);
            if (hud != null)
                Destroy(hud.gameObject);
            arma = null;
            hud = null;
        }

        void Update()
        {
            if (arma == null)
                return;

            if (hud.Disparando && arma.IntentarDisparar())
                ResolverDisparo();
            hud.MostrarDiagnostico(Diagnostico?.Invoke() ?? "");
            hud.Mostrar(arma.Balas, arma.Recargando, $"Drones: {derribados}");
        }

        void ResolverDisparo()
        {
            var rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            if (!Physics.Raycast(rayo, out var golpe, Alcance))
                return;

            var dron = golpe.collider.GetComponentInParent<Dron>();
            if (dron == null)
                return;

            hud.MarcarImpacto();
            if (!dron.RecibirImpacto())
                return;

            derribados++;
            drones.Remove(dron);
            Destroy(dron.gameObject);
            StartCoroutine(Reaparecer());
        }

        // Espera a que el sensor o ARCore den la orientación real antes de repartirlos.
        IEnumerator Repartir()
        {
            yield return new WaitForSeconds(SegundosParaEmpezar);
            // El primero sale casi de frente para que se vea sin buscarlo.
            CrearDron(0f, 8f);
            for (var i = 1; i < DronesALaVez; i++)
                CrearDron(25f, 70f);
        }

        IEnumerator Reaparecer()
        {
            yield return new WaitForSeconds(SegundosParaReaparecer);
            CrearDron(25f, 70f);
        }

        // Aparta el dron esos grados a izquierda o derecha, para obligar a girar y buscarlo.
        void CrearDron(float gradosMinimos, float gradosMaximos)
        {
            var lado = Random.value < 0.5f ? -1f : 1f;
            // Solo cuenta hacia dónde mira el jugador, no si apunta al suelo o al techo.
            var rumbo = camara.transform.eulerAngles.y + lado * Random.Range(gradosMinimos, gradosMaximos);
            var posicion = camara.transform.position
                           + Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward * Random.Range(3.5f, 6.5f)
                           + Vector3.up * Random.Range(-0.4f, 1f);
            drones.Add(Dron.Crear(posicion, camara.transform, materialBase));
        }
    }
}
