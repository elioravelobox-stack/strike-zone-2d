using System;

namespace LightWars.Combate
{
    /// <summary>Un personaje jugable. Solo cambia el aspecto: todos juegan igual.</summary>
    public sealed class DatosPersonaje
    {
        public string Clave { get; }
        public string Nombre { get; }
        public string Historia { get; }

        public DatosPersonaje(string clave, string nombre, string historia)
        {
            Clave = clave;
            Nombre = nombre;
            Historia = historia;
        }
    }

    /// <summary>Las claves deben coincidir con la tabla privado.personajes del SQL.</summary>
    public static class CatalogoPersonajes
    {
        // El primero es el que tienen todos desde el principio.
        public static readonly DatosPersonaje[] Todos =
        {
            new("jaguar", "Jaguar", "Guerrero de la selva. Nadie lo oye llegar."),
            new("kitsune", "Kitsune", "Espíritu zorro de seis colas. Rápido y burlón."),
            new("minotauro", "Minotauro", "Bestia del laberinto. Avanza y no pregunta."),
            new("anubis", "Anubis", "Guardián de las arenas. Pesa cada alma."),
            new("valquiria", "Valquiria", "Alas de hielo. Elige quién sale vivo."),
            new("oni", "Oni", "Demonio samurái. Su furia arde despacio."),
            new("kraken", "Kraken", "Buzo de las profundidades. Algo lo acompaña."),
            new("parca", "Parca", "Llega al final de todas las partidas."),
            new("gorgona", "Gorgona", "Reina de las serpientes. No la mires a los ojos."),
            new("golem", "Gólem", "Montaña despierta. Las balas le hacen cosquillas."),
            new("fenix", "Fénix", "Cae, arde y vuelve a levantarse."),
            new("comando", "Comando", "Barro en las botas y polvo en la cara. Abre el camino."),
            new("sargento", "Sargento", "Gorra calada y veinte campañas. No deja a nadie atrás."),
            new("ranger", "Ranger", "Hijo del desierto. Conoce cada duna."),
            new("artica", "Ártica", "Se crió en la nieve. El frío es suyo."),
            new("cazadora", "Cazadora", "Un disparo, una presa. No falla dos veces."),
            new("espectro", "Espectro", "De negro y sin nombre. Oficialmente no existe.")
        };

        /// <summary>Si la clave no existe, devuelve el personaje inicial.</summary>
        public static DatosPersonaje Buscar(string clave) =>
            Array.Find(Todos, p => p.Clave == clave) ?? Todos[0];
    }
}
