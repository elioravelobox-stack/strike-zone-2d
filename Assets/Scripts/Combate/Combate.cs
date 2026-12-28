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
        const float SegundosDeAyuda = 8f;
        const float Alcance = 100f;
        // Sin giroscopio no se puede apuntar tan fino: vale pasar cerca del dron.
        const float AyudaAlApuntar = 0.4f;

        readonly List<Dron> drones = new();
        Camera camara;
        Material materialBase;
        Arma arma;
        HudCombate hud;
        System.Action alDerribar;
        int derribados;
        float finAyuda;

        /// <summary>Datos de cámara que se muestran en pequeño durante las pruebas.</summary>
        public System.Func<string> Diagnostico { get; set; }

        /// <summary>Mensaje mientras la cámara no dé imagen, o "".</summary>
        public System.Func<string> AvisoDeCamara { get; set; }

        /// <summary>Dice si el teléfono no tiene giroscopio y hay que ayudar al jugador a apuntar.</summary>
        public System.Func<bool> SinSensorDeGiro { get; set; }

        /// <param name="materialBase">Material de la escena que se copia para el arma y los drones.</param>
        public void Iniciar(Camera camara, Material materialBase, DatosArma datosArma, DatosCamuflaje camuflaje, DatosPersonaje personaje, System.Action alDerribar)
        {
            this.camara = camara;
            this.materialBase = materialBase;
            this.alDerribar = alDerribar;
            derribados = 0;
            finAyuda = 0f;

            arma = Arma.Crear(camara.transform, datosArma, camuflaje, personaje, null);
            hud = new GameObject("HudCombate").AddComponent<HudCombate>();
            hud.MostrarArma(datosArma.Nombre);
            hud.AlRecargar = arma.Recargar;
            StartCoroutine(Repartir());
        }

        /// <summary>Añade el botón de brillo de la cámara. Al pulsarlo se muestra lo que devuelva <paramref name="subir"/>.</summary>
        public void PonerBrillo(string nivel, System.Func<string> subir) => hud.PonerBrillo(nivel, subir);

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
            hud.MostrarRival(EnLaMira() == null ? null : "Dron");
            hud.Mostrar(arma.Balas, arma.Datos.Cargador, arma.Recargando, $"Drones: {derribados}");
            MostrarAyuda();
        }

        void MostrarAyuda()
        {
            var aviso = AvisoDeCamara?.Invoke() ?? "";
            if (aviso != "" || SinSensorDeGiro?.Invoke() != true)
            {
                hud.MostrarAyuda(aviso);
                return;
            }
            // Puede saberse un rato después de empezar, al comprobar que el sensor no responde.
            if (finAyuda == 0f)
                finAyuda = Time.time + SegundosDeAyuda;
            hud.MostrarAyuda(Time.time < finAyuda
                ? "Este teléfono apunta con la cámara.\nGira despacio o arrastra el dedo."
                : "");
        }

        /// <summary>El dron al que daría un disparo ahora mismo, o null.</summary>
        Dron EnLaMira()
        {
            var rayo = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            var hay = Physics.Raycast(rayo, out var golpe, Alcance)
                || SinSensorDeGiro?.Invoke() == true && Physics.SphereCast(rayo, AyudaAlApuntar, out golpe, Alcance);
            return hay ? golpe.collider.GetComponentInParent<Dron>() : null;
        }

        void ResolverDisparo()
        {
            var dron = EnLaMira();
            if (dron == null)
                return;

            hud.MarcarImpacto();
            if (!dron.RecibirImpacto(arma.Datos.Dano))
                return;

            derribados++;
            alDerribar?.Invoke();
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
            drones.Add(Dron.Crear(posicion, camara.transform, materialBase, SinSensorDeGiro?.Invoke() == true ? 0.4f : 1f));
        }
    }
}
