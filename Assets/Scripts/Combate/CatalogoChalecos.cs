using System;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Un chaleco: cuánto aguanta antes de que baje la vida. En cada vida vuelve entero.</summary>
    public sealed class DatosChaleco
    {
        public string Clave { get; }
        public string Nombre { get; }
        public string Historia { get; }
        /// <summary>El daño que para.</summary>
        public int Blindaje { get; }
        /// <summary>Qué parte del daño de una granada le llega, de 0 a 1.</summary>
        public float Granadas { get; }

        public DatosChaleco(string clave, string nombre, string historia, int blindaje, float granadas = 1f) =>
            (Clave, Nombre, Historia, Blindaje, Granadas) = (clave, nombre, historia, blindaje, granadas);

        /// <summary>Lo que hace, en palabras del jugador.</summary>
        public string Ventaja => $"Aguanta {Blindaje} de daño" + (Granadas < 1f ? " y las granadas le hacen la mitad" : "");

        /// <summary>Su foto. La hace el menú LightWars > Preparar equipo.</summary>
        public Texture2D Imagen => Resources.Load<Texture2D>("Equipo/chaleco_" + Clave);
    }

    /// <summary>Deben coincidir con la tabla privado.chalecos del SQL.</summary>
    public static class CatalogoChalecos
    {
        // El primero es el que tienen todos desde el principio.
        public static readonly DatosChaleco[] Todos =
        {
            new("basico", "Básico", "Tela balística ligera. Para empezar, sobra.", 20),
            new("reforzado", "Reforzado", "Con placas delante y detrás, y sitio para los cargadores.", 30),
            new("antiexplosivos", "Antiexplosivos", "Cuello alto y faldón grueso: lo llevan quienes desactivan bombas.", 30, 0.5f),
            new("pesado", "Pesado", "Acero de los hombros a la cintura. Se nota al chocar.", 45),
            new("elite", "Élite", "Cerámica y carbono con ribetes de oro. Lo mejor que hay.", 50, 0.5f)
        };

        /// <summary>Si la clave no existe, devuelve el básico.</summary>
        public static DatosChaleco Buscar(string clave) => Array.Find(Todos, c => c.Clave == clave) ?? Todos[0];
    }
}
