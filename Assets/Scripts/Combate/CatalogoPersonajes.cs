using System;

namespace LightWars.Combate
{
    /// <summary>Un personaje jugable. Solo cambia el aspecto: todos juegan igual.</summary>
    public sealed class DatosPersonaje
    {
        /// <summary>Con la que se guarda en el servidor.</summary>
        public string Clave { get; }
        /// <summary>De quién es la figura, el retrato y los efectos.</summary>
        public string Modelo { get; }
        public string Nombre { get; }
        public string Historia { get; }

        public DatosPersonaje(string clave, string modelo, string nombre, string historia)
        {
            Clave = clave;
            Modelo = modelo;
            Nombre = nombre;
            Historia = historia;
        }
    }

    /// <summary>
    /// Las claves deben coincidir con la tabla privado.personajes del SQL. Son las de la primera colección: así cada quien conserva lo
    /// que ya había ganado, y las versiones viejas del juego siguen entendiéndose con esta.
    /// </summary>
    public static class CatalogoPersonajes
    {
        // El primero es el que tienen todos desde el principio.
        public static readonly DatosPersonaje[] Todos =
        {
            new("jaguar", "tormenta", "Tormenta", "Se tragó un relámpago y no lo ha devuelto."),
            new("kitsune", "polilla", "Polilla", "Solo sale de noche. Siempre va hacia la luz."),
            new("minotauro", "eclipse", "Eclipse", "Cuando llega, el día se acaba antes de tiempo."),
            new("anubis", "ambar", "Ámbar", "Lleva mil años atrapado en resina. Despertó con hambre."),
            new("valquiria", "vitral", "Vitral", "Se rompió en mil pedazos. Así brilla más."),
            new("oni", "panal", "Panal", "Nunca pelea solo: zumba."),
            new("kraken", "marea", "Marea", "Se hundió con su barco. El barco no volvió."),
            new("parca", "parca", "Parca", "Llega al final de todas las partidas."),
            new("gorgona", "micelio", "Micelio", "Lo enterraron en el bosque. El bosque lo levantó."),
            new("golem", "geoda", "Geoda", "Por fuera, roca. Por dentro, no la mires fijo."),
            new("fenix", "engranaje", "Engranaje", "Un reloj con malas pulgas. Te queda poco tiempo.")
        };

        /// <summary>Si la clave no existe, devuelve el personaje inicial.</summary>
        public static DatosPersonaje Buscar(string clave) =>
            Array.Find(Todos, p => p.Clave == clave) ?? Todos[0];
    }
}
