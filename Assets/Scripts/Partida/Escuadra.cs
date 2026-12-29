using System;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Partida
{
    /// <summary>Los dos bandos de una partida por escuadras. Las claves coinciden con 07_escuadras.sql.</summary>
    public sealed class Escuadra
    {
        public const int Cupo = 5;

        public static readonly Escuadra Azul = new("azul", "azul", new Color(0.25f, 0.55f, 1f));
        public static readonly Escuadra Roja = new("rojo", "roja", new Color(1f, 0.27f, 0.22f));
        public static readonly Escuadra[] Todas = { Azul, Roja };

        public string Clave { get; }
        /// <summary>Para decir "la escuadra azul" o "la escuadra roja".</summary>
        public string Nombre { get; }
        public Color Color { get; }

        Escuadra(string clave, string nombre, Color color) => (Clave, Nombre, Color) = (clave, nombre, color);

        /// <summary>Null si van todos contra todos.</summary>
        public static Escuadra Buscar(string clave) => Array.Find(Todas, e => e.Clave == clave);

        /// <summary>Un nombre pintado del color de su escuadra, para los textos que admiten colores.</summary>
        public static string Pintar(string texto, JugadorSala jugador)
        {
            var escuadra = Buscar(jugador?.equipo);
            return escuadra == null ? texto : $"<color=#{ColorUtility.ToHtmlStringRGB(escuadra.Color)}>{texto}</color>";
        }
    }
}
