using System;
using UnityEngine;

namespace LightWars.Backend
{
    /// <summary>
    /// Punto de acceso al backend. Sobrevive a los cambios de escena y avisa
    /// periódicamente que el jugador sigue conectado.
    /// </summary>
    public sealed class BackendJuego : MonoBehaviour
    {
        // mis_amigos() considera desconectado a quien lleva 90 s sin latido.
        const float SegundosEntreLatidos = 30f;

        SupabaseCliente cliente;
        float proximoLatido;

        public ServicioCuenta Cuenta { get; private set; }
        public ServicioAmigos Amigos { get; private set; }
        public ServicioSala Salas { get; private set; }
        public ServicioProgreso Progreso { get; private set; }
        public string UsuarioId => cliente.UsuarioId;
        public bool HaySesion => cliente.HaySesion;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            cliente = new SupabaseCliente(SupabaseConfig.Url, SupabaseConfig.ClavePublicable);
            Cuenta = new ServicioCuenta(cliente);
            Amigos = new ServicioAmigos(cliente);
            Salas = new ServicioSala(cliente);
            Progreso = new ServicioProgreso(cliente);
        }

        void Update()
        {
            if (!HaySesion || Time.unscaledTime < proximoLatido)
                return;
            proximoLatido = Time.unscaledTime + SegundosEntreLatidos;
            EnviarLatido(true);
        }

        void OnApplicationPause(bool enPausa)
        {
            if (cliente == null || !HaySesion)
                return;
            if (enPausa)
                EnviarLatido(false);
            else
                proximoLatido = 0f;
        }

        async void EnviarLatido(bool conectado)
        {
            try
            {
                await Amigos.LatidoAsync(conectado);
            }
            catch (Exception e)
            {
                // Un latido perdido no molesta al jugador: el siguiente lo corrige.
                Debug.LogWarning("Latido fallido: " + e.Message);
            }
        }
    }
}
