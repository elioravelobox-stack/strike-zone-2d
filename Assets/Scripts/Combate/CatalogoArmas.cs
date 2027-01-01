using System;

namespace LightWars.Combate
{
    /// <summary>Cómo se comporta un arma. El daño debe coincidir con la tabla privado.armas del SQL.</summary>
    public sealed class DatosArma
    {
        public string Clave { get; }
        public string Nombre { get; }
        /// <summary>Fusil, subfusil, escopeta, pistola o francotirador. Hay mapas en los que solo vale uno.</summary>
        public string Tipo { get; }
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

        public DatosArma(string clave, string nombre, string tipo, string postura, int cargador, float segundosEntreDisparos,
            float segundosDeRecarga, int dano, float retroceso, float distancia, float anguloDeMira = 40f)
        {
            Distancia = distancia;
            AnguloDeMira = anguloDeMira;
            Clave = clave;
            Nombre = nombre;
            Tipo = tipo;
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
        public const string Fusil = "Fusil", Subfusil = "Subfusil", Escopeta = "Escopeta", Pistola = "Pistola", Francotirador = "Francotirador";

        // La primera es la que tienen todos desde el principio.
        public static readonly DatosArma[] Todas =
        {
            new("rifle", "Rifle", Fusil, "larga", 30, 0.12f, 1.5f, 10, 1f, 16f),
            new("uzi", "Mini Uzi", Subfusil, "corta", 32, 0.075f, 1.3f, 8, 0.7f, 8f),
            new("escopeta", "Escopeta", Escopeta, "larga", 8, 0.9f, 2.4f, 50, 2.6f, 5f),
            new("ak47", "AK-47", Fusil, "larga", 30, 0.14f, 1.8f, 15, 1.6f, 14f),
            new("m4", "M4", Fusil, "larga", 30, 0.1f, 1.5f, 12, 0.9f, 15f),
            new("escorpion", "Escorpión", Subfusil, "corta", 25, 0.06f, 1.2f, 9, 0.6f, 7f),
            new("aguila", "Águila .50", Pistola, "corta", 7, 0.22f, 1.6f, 34, 2f, 11f),
            new("francotirador", "Francotirador", Francotirador, "larga", 5, 1f, 2.6f, 85, 3f, 26f, 13f),
            new("mp5", "MP5", Subfusil, "larga", 30, 0.075f, 1.4f, 10, 0.6f, 10f),
            new("vector", "Vector", Subfusil, "larga", 33, 0.055f, 1.4f, 8, 0.5f, 8f),
            new("scar", "SCAR", Fusil, "larga", 25, 0.125f, 1.7f, 17, 1.4f, 16f),
            // Trae su propia mira, de poco aumento.
            new("aug", "AUG", Fusil, "larga", 30, 0.1f, 1.8f, 13, 0.8f, 19f, 22f),
            new("silencioso", "Tejón silencioso", Fusil, "larga", 30, 0.085f, 1.5f, 11, 0.7f, 12f),
            new("tactico", "Táctico", Francotirador, "larga", 10, 0.5f, 2.2f, 55, 2.1f, 23f, 15f),
            new("awp", "AWP", Francotirador, "larga", 5, 1.2f, 2.8f, 105, 3.2f, 28f, 11f),
            new("pesado", "Pesado .50", Francotirador, "larga", 4, 1.6f, 3.2f, 140, 4f, 30f, 12f)
        };

        /// <summary>Si la clave no existe, devuelve el arma inicial.</summary>
        public static DatosArma Buscar(string clave) =>
            Array.Find(Todas, a => a.Clave == clave) ?? Todas[0];
    }
}
