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
        /// <summary>A cuántos metros rinde mejor. La usan los contrincantes de práctica para elegir desde dónde pelear.</summary>
        public float Distancia { get; }
        /// <summary>Grados que abarca la vista con el ojo en la mira: cuantos menos, más aumento.</summary>
        public float AnguloDeMira { get; }
        /// <summary>Al apuntar, el ojo se pega al cristal y se ve todo por él.</summary>
        public bool Telescopica => AnguloDeMira < 25f;

        public DatosArma(string clave, string nombre, string postura, int cargador, float segundosEntreDisparos,
            float segundosDeRecarga, int dano, float retroceso, float distancia, float anguloDeMira = 40f)
        {
            Distancia = distancia;
            AnguloDeMira = anguloDeMira;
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
            new("rifle", "Rifle", "larga", 30, 0.12f, 1.5f, 10, 1f, 16f),
            new("uzi", "Mini Uzi", "corta", 32, 0.075f, 1.3f, 8, 0.7f, 8f),
            new("escopeta", "Escopeta", "larga", 8, 0.9f, 2.4f, 50, 2.6f, 5f),
            new("ak47", "AK-47", "larga", 30, 0.14f, 1.8f, 15, 1.6f, 14f),
            new("m4", "M4", "larga", 30, 0.1f, 1.5f, 12, 0.9f, 15f),
            new("escorpion", "Escorpión", "corta", 25, 0.06f, 1.2f, 9, 0.6f, 7f),
            new("aguila", "Águila .50", "corta", 7, 0.22f, 1.6f, 34, 2f, 11f),
            new("francotirador", "Francotirador", "larga", 5, 1f, 2.6f, 85, 3f, 26f, 13f)
        };

        /// <summary>Si la clave no existe, devuelve el arma inicial.</summary>
        public static DatosArma Buscar(string clave) =>
            Array.Find(Todas, a => a.Clave == clave) ?? Todas[0];
    }
}
