using System;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Un camuflaje. Se enciende con los disparos, pero solo cambia el aspecto del arma: dispara igual.</summary>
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
            new("jade", "Jade imperial", "La serpiente de piedra que guardaba la tumba de un rey."),
            new("obsidiana", "Obsidiana", "Filos de volcán. Cortan hasta la luz."),
            new("hielo", "Hielo eterno", "Un glaciar entero encerrado en el cañón."),
            new("magma", "Corazón de magma", "El toro que duerme bajo el volcán. Con cada disparo, despierta."),
            new("dragon", "Escamas de dragón", "Sigue ardiendo por dentro, y te mira cuando disparas."),
            new("galaxia", "Galaxia", "El cielo se partió en anillos y ahora gira en tus manos."),
            new("anima", "Ánima", "Guarda las almas de los que cayeron. Abren los ojos cuando disparas."),
            new("rayo", "Ira del trueno", "La tormenta quedó atrapada y recorre el arma buscando salida."),
            new("nucleo", "Núcleo", "Late como un corazón. Con los disparos se acelera."),
            new("huesos", "Osario", "Huesos viejos con la brasa todavía viva."),
            new("vacio", "Vacío", "Se traga la luz, el polvo y a quien se acerque."),
            new("eclipse", "Eclipse rojo", "La noche en que la luna sangró.")
        };

        /// <summary>Null si no lleva ninguno o la clave no existe: el arma va con su aspecto original.</summary>
        public static DatosCamuflaje Buscar(string clave) => Array.Find(Todos, c => c.Clave == clave);
    }
}
