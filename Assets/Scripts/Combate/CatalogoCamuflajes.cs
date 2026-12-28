using System;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Un camuflaje mítico. Solo cambia el aspecto del arma: dispara igual.</summary>
    public sealed class DatosCamuflaje
    {
        public string Clave { get; }
        public string Nombre { get; }
        public string Historia { get; }

        public DatosCamuflaje(string clave, string nombre, string historia)
        {
            Clave = clave;
            Nombre = nombre;
            Historia = historia;
        }

        /// <summary>Lo crea el menú LightWars > Preparar camuflajes.</summary>
        public Material Material => Resources.Load<Material>("Camuflajes/" + Clave);
    }

    /// <summary>Las claves deben coincidir con la tabla privado.camuflajes del SQL.</summary>
    public static class CatalogoCamuflajes
    {
        public static readonly DatosCamuflaje[] Todos =
        {
            new("jade", "Jade imperial", "Piedra de reyes con grecas de oro."),
            new("obsidiana", "Obsidiana", "Cristal de volcán, reparado con oro."),
            new("hielo", "Hielo eterno", "Tallado en un glaciar que nunca se derrite."),
            new("magma", "Corazón de magma", "La lava late por dentro. Quema al mirarla."),
            new("dragon", "Escamas de dragón", "Cada escama, un rival que no volvió."),
            new("galaxia", "Galaxia", "Un cielo entero, con sus estrellas, en tus manos.")
        };

        /// <summary>Null si no lleva ninguno o la clave no existe: el arma va con su aspecto original.</summary>
        public static DatosCamuflaje Buscar(string clave) => Array.Find(Todos, c => c.Clave == clave);
    }
}
