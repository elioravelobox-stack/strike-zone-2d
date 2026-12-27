using System;
using System.Threading.Tasks;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.UI
{
    /// <summary>Lanza las acciones de red de los botones: evita toques dobles y muestra el error si lo hay.</summary>
    public sealed class EjecutorUI
    {
        readonly CanvasGroup grupo;
        readonly Action<string> avisar;

        public bool Ocupado { get; private set; }

        /// <param name="avisar">Muestra un mensaje al jugador. Recibe "" para limpiarlo.</param>
        public EjecutorUI(CanvasGroup grupo, Action<string> avisar)
        {
            this.grupo = grupo;
            this.avisar = avisar;
        }

        public async void Ejecutar(Func<Task> accion)
        {
            if (Ocupado)
                return;
            Ocupado = true;
            grupo.interactable = false;
            avisar("");

            try
            {
                await accion();
            }
            catch (SupabaseError e)
            {
                Debug.LogWarning(e.Message);
                if (grupo != null)
                    avisar(e.MensajeJugador);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (grupo != null)
                    avisar("Algo salió mal. Inténtalo otra vez.");
            }
            finally
            {
                Ocupado = false;
                if (grupo != null)
                    grupo.interactable = true;
            }
        }
    }
}
