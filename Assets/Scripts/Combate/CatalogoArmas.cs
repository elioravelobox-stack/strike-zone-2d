using System;

namespace LightWars.Combate
{
    /// <summary>Cómo se comporta un arma. El daño debe coincidir con la tabla privado.armas del SQL.</summary>
    public sealed class DatosArma
    {
        public string Clave { get; }
        public string Nombre { get; }
        /// <summary>Cómo la sujetan: con las manos separadas ("larga") o juntas ("corta").</summary>
        public string Postura { get; }
        public int Cargador { get; }
        public float SegundosEntreDisparos { get; }
        public float SegundosDeRecarga { get; }
        public int Dano { get; }
        public float Retroceso { get; }

        public DatosArma(string clave, string nombre, string postura, int cargador, float segundosEntreDisparos,
            float segundosDeRecarga, int dano, float retroceso)
        {
            Clave = clave;
            Nombre = nombre;
            Postura = postura;
            Cargador = cargador;
            SegundosEntreDisparos = segundosEntreDisparos;
            SegundosDeRecarga = segundosDeRecarga;
            Dano = dano;
            Retroceso = retroceso;
        }
    }

    public static class CatalogoArmas
    {
        // La primera es la que tienen todos desde el principio.
        public static readonly DatosArma[] Todas =
        {
            new("rifle", "Rifle", "larga", 30, 0.12f, 1.5f, 10, 1f),
            new("uzi", "Mini Uzi", "corta", 32, 0.075f, 1.3f, 8, 0.7f),
            new("escopeta", "Escopeta", "larga", 8, 0.9f, 2.4f, 50, 2.6f),
            new("ak47", "AK-47", "larga", 30, 0.14f, 1.8f, 15, 1.6f),
            new("m4", "M4", "larga", 30, 0.1f, 1.5f, 12, 0.9f)
        };

        /// <summary>Si la clave no existe, devuelve el arma inicial.</summary>
        public static DatosArma Buscar(string clave) =>
            Array.Find(Todas, a => a.Clave == clave) ?? Todas[0];
    }
}
