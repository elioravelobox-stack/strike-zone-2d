using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Lo que flota alrededor de cada personaje y de cada camuflaje. Los números los explica Aura.shader.</summary>
    public static class CatalogoEfectos
    {
        public enum Forma { Luz, Brasa, Hoja, Copo, Humo, Burbuja, Rayo, Estrella, Llama, Esquirla }

        /// <summary>Una clase de partícula.</summary>
        public sealed class Capa
        {
            public Forma forma;
            /// <summary>Radio de dentro y de fuera, y de qué altura a qué altura nace.</summary>
            public Vector4 zona;
            /// <summary>Metros por segundo hacia arriba, vueltas, cuánto se menea y segundos que dura.</summary>
            public Vector4 mueve;
            public float nace, muere, alarga = 1f;
            public Color alNacer, alMorir;
            public float fuerza = 1f;
            /// <summary>De 0, que solo suma luz, a 1, que tapa lo de detrás.</summary>
            public float tapa;
            /// <summary>De 0 a 1, cuánto la arrastra hacia la boca del arma mientras vive.</summary>
            public float entra;
        }

        public sealed class Efecto
        {
            public int cuantas;
            public Capa una, otra;
        }

        static Color C(float r, float g, float b, float luz = 1f) => new(r * luz, g * luz, b * luz, 1f);

        // En metros, alrededor de quien lo lleva: el suelo es cero.
        static readonly Dictionary<string, Efecto> personajes = new()
        {
            ["tormenta"] = new()
            {
                cuantas = 18,
                una = new() { forma = Forma.Rayo, zona = new(0.2f, 0.42f, 0.4f, 1.8f), mueve = new(0f, 0f, 0f, 0.32f), nace = 0.1f, muere = 0.13f, alNacer = C(0.55f, 0.85f, 1f, 1.5f), alMorir = C(0.15f, 0.45f, 1f), fuerza = 0.8f },
                otra = new() { forma = Forma.Brasa, zona = new(0.2f, 0.5f, 0.3f, 1.8f), mueve = new(0.3f, 0.6f, 0.1f, 1.2f), nace = 0.018f, muere = 0.006f, alNacer = C(0.6f, 0.9f, 1f, 1.6f), alMorir = C(0.15f, 0.4f, 1f) }
            },
            ["polilla"] = new()
            {
                cuantas = 22,
                una = new() { forma = Forma.Luz, zona = new(0.3f, 0.75f, 0.5f, 1.9f), mueve = new(-0.12f, 0.9f, 0.16f, 2.8f), nace = 0.022f, muere = 0.012f, alNacer = C(0.8f, 0.85f, 1f, 1.3f), alMorir = C(0.45f, 0.5f, 1f) },
                otra = new() { forma = Forma.Humo, zona = new(0.2f, 0.6f, 0.8f, 1.7f), mueve = new(-0.08f, 0.6f, 0.06f, 2.4f), nace = 0.05f, muere = 0.14f, alNacer = C(0.4f, 0.42f, 0.6f), alMorir = C(0.2f, 0.2f, 0.4f), fuerza = 0.16f }
            },
            ["eclipse"] = new()
            {
                cuantas = 22,
                una = new() { forma = Forma.Humo, zona = new(0.15f, 0.45f, 0.02f, 0.6f), mueve = new(0.2f, 0.8f, 0.06f, 2f), nace = 0.12f, muere = 0.3f, alNacer = C(0.05f, 0.05f, 0.09f), alMorir = C(0.02f, 0.02f, 0.05f), fuerza = 0.5f, tapa = 1f },
                otra = new() { forma = Forma.Brasa, zona = new(0.25f, 0.55f, 0.3f, 1.9f), mueve = new(0.35f, 0.7f, 0.08f, 1.8f), nace = 0.022f, muere = 0.006f, alNacer = C(1f, 0.75f, 0.35f, 1.6f), alMorir = C(1f, 0.3f, 0.05f) }
            },
            ["ambar"] = new()
            {
                cuantas = 20,
                una = new() { forma = Forma.Luz, zona = new(0.2f, 0.5f, 0.3f, 1.7f), mueve = new(0.1f, 0.5f, 0.06f, 2.6f), nace = 0.03f, muere = 0.012f, alNacer = C(1f, 0.7f, 0.25f, 1.2f), alMorir = C(1f, 0.4f, 0.05f), fuerza = 0.8f },
                otra = new() { forma = Forma.Hoja, zona = new(0.25f, 0.55f, 0.8f, 1.8f), mueve = new(-0.2f, 1.1f, 0.14f, 3f), nace = 0.022f, muere = 0.02f, alNacer = C(0.6f, 0.35f, 0.12f), alMorir = C(0.35f, 0.2f, 0.08f), fuerza = 0.9f, tapa = 1f }
            },
            ["vitral"] = new()
            {
                cuantas = 22,
                una = new() { forma = Forma.Estrella, zona = new(0.3f, 0.6f, 0.4f, 1.9f), mueve = new(0.06f, 0.6f, 0.03f, 1.4f), nace = 0.05f, muere = 0.02f, alNacer = C(1f, 0.85f, 0.65f, 1.2f), alMorir = C(0.6f, 0.45f, 1f) },
                otra = new() { forma = Forma.Luz, zona = new(0.25f, 0.6f, 0.2f, 1.7f), mueve = new(0.08f, 0.8f, 0.08f, 2.4f), nace = 0.03f, muere = 0.015f, alNacer = C(0.4f, 0.8f, 1f, 1.1f), alMorir = C(1f, 0.3f, 0.5f), fuerza = 0.7f }
            },
            ["panal"] = new()
            {
                cuantas = 18,
                una = new() { forma = Forma.Luz, zona = new(0.25f, 0.55f, 0.3f, 1.7f), mueve = new(0.05f, 0.7f, 0.12f, 2.2f), nace = 0.024f, muere = 0.012f, alNacer = C(1f, 0.78f, 0.25f, 1.2f), alMorir = C(1f, 0.5f, 0.05f), fuerza = 0.85f },
                otra = new() { forma = Forma.Burbuja, zona = new(0.12f, 0.3f, 0.6f, 1.4f), mueve = new(-0.35f, 0.1f, 0.01f, 1.4f), nace = 0.012f, muere = 0.022f, alNacer = C(1f, 0.7f, 0.15f), alMorir = C(0.9f, 0.45f, 0.05f), fuerza = 0.9f }
            },
            ["marea"] = new()
            {
                cuantas = 24,
                una = new() { forma = Forma.Burbuja, zona = new(0.25f, 0.55f, 0.1f, 1.6f), mueve = new(0.34f, 0.6f, 0.08f, 2.3f), nace = 0.02f, muere = 0.045f, alNacer = C(0.5f, 0.95f, 1f), alMorir = C(0.25f, 0.75f, 0.9f), fuerza = 0.85f },
                otra = new() { forma = Forma.Luz, zona = new(0.3f, 0.6f, 0.15f, 1.7f), mueve = new(0.04f, 1.1f, 0.12f, 2.6f), nace = 0.035f, muere = 0.015f, alNacer = C(0.1f, 0.95f, 0.85f, 1.2f), alMorir = C(0.05f, 0.4f, 0.9f), fuerza = 0.7f }
            },
            ["parca"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Humo, zona = new(0.12f, 0.42f, 0.02f, 0.7f), mueve = new(0.24f, 1f, 0.07f, 2f), nace = 0.14f, muere = 0.32f, alNacer = C(0.05f, 0.09f, 0.07f), alMorir = C(0.02f, 0.03f, 0.03f), fuerza = 0.6f, tapa = 1f },
                otra = new() { forma = Forma.Llama, zona = new(0.32f, 0.55f, 0.5f, 1.8f), mueve = new(0.3f, 1.8f, 0.1f, 1.7f), nace = 0.06f, muere = 0.03f, alarga = 2f, alNacer = C(0.3f, 1f, 0.6f, 1.1f), alMorir = C(0.05f, 0.5f, 0.35f), fuerza = 0.75f }
            },
            ["micelio"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Luz, zona = new(0.2f, 0.65f, 0.2f, 1.6f), mueve = new(0.16f, 0.7f, 0.14f, 3f), nace = 0.02f, muere = 0.014f, alNacer = C(0.4f, 1f, 0.75f, 1.3f), alMorir = C(0.1f, 0.6f, 0.45f) },
                otra = new() { forma = Forma.Humo, zona = new(0.15f, 0.5f, 0.02f, 0.4f), mueve = new(0.1f, 0.7f, 0.05f, 2.4f), nace = 0.12f, muere = 0.28f, alNacer = C(0.14f, 0.3f, 0.22f), alMorir = C(0.05f, 0.16f, 0.12f), fuerza = 0.22f, tapa = 0.3f }
            },
            ["geoda"] = new()
            {
                cuantas = 20,
                una = new() { forma = Forma.Estrella, zona = new(0.25f, 0.55f, 0.5f, 2f), mueve = new(0.04f, 0.5f, 0.02f, 1.3f), nace = 0.045f, muere = 0.02f, alNacer = C(0.85f, 0.6f, 1f, 1.3f), alMorir = C(0.5f, 0.2f, 1f) },
                otra = new() { forma = Forma.Humo, zona = new(0.3f, 0.55f, 0.05f, 0.9f), mueve = new(0.04f, 1f, 0.03f, 2.4f), nace = 0.04f, muere = 0.05f, alNacer = C(0.2f, 0.17f, 0.24f), alMorir = C(0.14f, 0.12f, 0.17f), fuerza = 0.8f, tapa = 1f }
            },
            ["engranaje"] = new()
            {
                cuantas = 24,
                una = new() { forma = Forma.Humo, zona = new(0.1f, 0.28f, 1.5f, 1.8f), mueve = new(0.32f, 0.5f, 0.06f, 1.8f), nace = 0.06f, muere = 0.22f, alNacer = C(0.5f, 0.47f, 0.43f), alMorir = C(0.3f, 0.29f, 0.28f), fuerza = 0.28f, tapa = 0.7f },
                otra = new() { forma = Forma.Brasa, zona = new(0.2f, 0.45f, 0.6f, 1.6f), mueve = new(0.4f, 0.6f, 0.08f, 1.1f), nace = 0.02f, muere = 0.006f, alNacer = C(1f, 0.65f, 0.2f, 1.7f), alMorir = C(1f, 0.15f, 0.02f) }
            }
        };

        // A lo largo del cañón, medido desde la empuñadura.
        static readonly Dictionary<string, Efecto> camuflajes = new()
        {
            ["jade"] = new()
            {
                cuantas = 24,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.04f, -0.03f, 0.04f), mueve = new(0.03f, 0.6f, 0.012f, 1.9f), nace = 0.025f, muere = 0.07f, alNacer = C(0.03f, 0.17f, 0.08f), alMorir = C(0.01f, 0.05f, 0.03f), fuerza = 0.4f, tapa = 0.7f },
                otra = new() { forma = Forma.Brasa, zona = new(0.01f, 0.045f, -0.02f, 0.06f), mueve = new(0.05f, 1.1f, 0.014f, 1.6f), nace = 0.005f, muere = 0.002f, alNacer = C(0.35f, 1f, 0.5f, 1.2f), alMorir = C(0.05f, 0.5f, 0.2f), fuerza = 0.8f }
            },
            ["obsidiana"] = new()
            {
                cuantas = 22,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.04f, 0f, 0.07f), mueve = new(0.05f, 0.8f, 0.01f, 1.6f), nace = 0.02f, muere = 0.065f, alNacer = C(0.16f, 0.05f, 0.32f), alMorir = C(0.03f, 0.01f, 0.08f), fuerza = 0.4f, tapa = 0.75f },
                otra = new() { forma = Forma.Esquirla, zona = new(0.02f, 0.06f, -0.03f, 0.06f), mueve = new(0.01f, 0.5f, 0.006f, 1.8f), nace = 0.009f, muere = 0.006f, alNacer = C(0.07f, 0.04f, 0.13f), alMorir = C(0.35f, 0.12f, 0.7f), fuerza = 1f, tapa = 1f }
            },
            ["hielo"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Humo, zona = new(0.005f, 0.03f, -0.04f, 0.03f), mueve = new(-0.08f, 0.4f, 0.01f, 1.5f), nace = 0.025f, muere = 0.08f, alNacer = C(0.25f, 0.42f, 0.55f), alMorir = C(0.08f, 0.17f, 0.27f), fuerza = 0.34f, tapa = 0.5f },
                otra = new() { forma = Forma.Esquirla, zona = new(0.015f, 0.06f, -0.01f, 0.07f), mueve = new(-0.05f, 0.9f, 0.01f, 1.6f), nace = 0.005f, muere = 0.003f, alNacer = C(0.6f, 0.9f, 1f, 1.1f), alMorir = C(0.25f, 0.6f, 0.95f), fuerza = 0.9f, tapa = 0.4f }
            },
            ["magma"] = new()
            {
                cuantas = 32,
                una = new() { forma = Forma.Llama, zona = new(0f, 0.022f, 0f, 0.05f), mueve = new(0.09f, 0.3f, 0.005f, 0.65f), nace = 0.019f, muere = 0.007f, alarga = 1.9f, alNacer = C(1f, 0.32f, 0.03f), alMorir = C(0.7f, 0.05f, 0.01f), fuerza = 0.28f },
                otra = new() { forma = Forma.Brasa, zona = new(0.01f, 0.05f, 0f, 0.08f), mueve = new(0.17f, 0.9f, 0.018f, 1.1f), nace = 0.006f, muere = 0.002f, alNacer = C(1f, 0.55f, 0.12f, 1.6f), alMorir = C(1f, 0.08f, 0.01f) }
            },
            ["dragon"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.035f, 0f, 0.06f), mueve = new(0.09f, 0.7f, 0.014f, 1.5f), nace = 0.018f, muere = 0.07f, alNacer = C(0.09f, 0.03f, 0.02f), alMorir = C(0.03f, 0.02f, 0.02f), fuerza = 0.55f, tapa = 1f },
                otra = new() { forma = Forma.Llama, zona = new(0f, 0.02f, 0.01f, 0.055f), mueve = new(0.1f, 0.4f, 0.006f, 0.7f), nace = 0.015f, muere = 0.005f, alarga = 2.3f, alNacer = C(1f, 0.42f, 0.04f), alMorir = C(0.8f, 0.06f, 0.02f), fuerza = 0.24f }
            },
            ["galaxia"] = new()
            {
                cuantas = 30,
                una = new() { forma = Forma.Humo, zona = new(0.015f, 0.055f, -0.02f, 0.05f), mueve = new(0.01f, 1.5f, 0.006f, 2.1f), nace = 0.03f, muere = 0.075f, alNacer = C(0.3f, 0.08f, 0.42f), alMorir = C(0.03f, 0.09f, 0.34f), fuerza = 0.28f, tapa = 0.3f },
                otra = new() { forma = Forma.Brasa, zona = new(0.02f, 0.075f, -0.03f, 0.07f), mueve = new(0.005f, 1.9f, 0.004f, 2f), nace = 0.0042f, muere = 0.002f, alNacer = C(0.85f, 0.85f, 1f, 1.3f), alMorir = C(0.5f, 0.3f, 1f) }
            },
            ["anima"] = new()
            {
                cuantas = 30,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.035f, -0.01f, 0.06f), mueve = new(0.07f, 0.7f, 0.014f, 1.5f), nace = 0.02f, muere = 0.075f, alNacer = C(0.08f, 0.32f, 0.34f), alMorir = C(0.01f, 0.05f, 0.08f), fuerza = 0.42f, tapa = 0.75f },
                otra = new() { forma = Forma.Llama, zona = new(0f, 0.022f, 0.02f, 0.06f), mueve = new(0.1f, 0.5f, 0.008f, 0.8f), nace = 0.013f, muere = 0.005f, alarga = 2.6f, alNacer = C(0.2f, 0.85f, 0.8f), alMorir = C(0.01f, 0.25f, 0.4f), fuerza = 0.24f }
            },
            ["rayo"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Rayo, zona = new(0.008f, 0.034f, -0.02f, 0.05f), mueve = new(0f, 0f, 0f, 0.36f), nace = 0.022f, muere = 0.03f, alNacer = C(1f, 0.72f, 0.28f, 1.3f), alMorir = C(1f, 0.5f, 0.1f), fuerza = 0.8f },
                otra = new() { forma = Forma.Brasa, zona = new(0.01f, 0.05f, -0.02f, 0.06f), mueve = new(-0.12f, 1f, 0.02f, 0.9f), nace = 0.0045f, muere = 0.002f, alNacer = C(1f, 0.85f, 0.5f, 1.6f), alMorir = C(0.9f, 0.4f, 0.1f) }
            },
            ["nucleo"] = new()
            {
                cuantas = 24,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.035f, -0.02f, 0.05f), mueve = new(0.04f, 0.9f, 0.01f, 1.6f), nace = 0.02f, muere = 0.06f, alNacer = C(0.14f, 0.24f, 0.02f), alMorir = C(0.03f, 0.07f, 0.01f), fuerza = 0.32f, tapa = 0.4f },
                otra = new() { forma = Forma.Brasa, zona = new(0.02f, 0.055f, -0.03f, 0.05f), mueve = new(0f, 2.4f, 0.003f, 1.4f), nace = 0.005f, muere = 0.002f, alNacer = C(0.7f, 1f, 0.2f, 1.5f), alMorir = C(0.25f, 0.7f, 0f), entra = 0.6f }
            },
            ["huesos"] = new()
            {
                cuantas = 30,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.035f, -0.02f, 0.05f), mueve = new(0.07f, 0.6f, 0.012f, 1.6f), nace = 0.018f, muere = 0.06f, alNacer = C(0.1f, 0.08f, 0.065f), alMorir = C(0.04f, 0.035f, 0.03f), fuerza = 0.45f, tapa = 1f },
                otra = new() { forma = Forma.Brasa, zona = new(0.005f, 0.04f, -0.03f, 0.06f), mueve = new(0.13f, 0.9f, 0.02f, 1.2f), nace = 0.005f, muere = 0.0018f, alNacer = C(1f, 0.42f, 0.06f, 1.6f), alMorir = C(0.9f, 0.06f, 0f) }
            },
            ["vacio"] = new()
            {
                cuantas = 36,
                una = new() { forma = Forma.Esquirla, zona = new(0.03f, 0.1f, -0.05f, 0.06f), mueve = new(0f, 1.6f, 0f, 1.5f), nace = 0.009f, muere = 0.002f, alNacer = C(0.02f, 0.02f, 0.03f), alMorir = C(0.5f, 0.45f, 0.8f), fuerza = 1f, tapa = 1f, entra = 1f },
                otra = new() { forma = Forma.Luz, zona = new(0.03f, 0.11f, -0.05f, 0.06f), mueve = new(0f, 2.2f, 0f, 1.1f), nace = 0.0075f, muere = 0.003f, alNacer = C(0.3f, 0.26f, 0.6f), alMorir = C(1f, 0.95f, 1f, 1.4f), fuerza = 0.8f, entra = 1f }
            },
            ["eclipse"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.04f, -0.04f, 0.04f), mueve = new(-0.05f, 0.6f, 0.012f, 1.8f), nace = 0.022f, muere = 0.075f, alNacer = C(0.22f, 0.008f, 0.014f), alMorir = C(0.05f, 0f, 0.005f), fuerza = 0.5f, tapa = 0.85f },
                otra = new() { forma = Forma.Brasa, zona = new(0.01f, 0.05f, -0.02f, 0.06f), mueve = new(0.07f, 1.2f, 0.012f, 1.5f), nace = 0.005f, muere = 0.002f, alNacer = C(1f, 0.12f, 0.08f, 1.5f), alMorir = C(0.6f, 0f, 0.02f) }
            }
        };

        /// <returns>Null si va sin efectos.</returns>
        public static Efecto DePersonaje(string clave) => personajes.GetValueOrDefault(clave);

        public static Efecto DeCamuflaje(string clave) => camuflajes.GetValueOrDefault(clave);
    }
}
