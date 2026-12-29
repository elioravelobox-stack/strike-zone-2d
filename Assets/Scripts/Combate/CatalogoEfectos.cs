using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>Lo que flota alrededor de cada personaje mítico y de cada camuflaje. Los números los explica Aura.shader.</summary>
    public static class CatalogoEfectos
    {
        public enum Forma { Luz, Brasa, Hoja, Copo, Humo, Burbuja, Rayo, Estrella, Llama }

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
            ["jaguar"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Brasa, zona = new(0.3f, 0.6f, 0.2f, 1.7f), mueve = new(0.12f, 0.9f, 0.14f, 2.6f), nace = 0.035f, muere = 0.02f, alNacer = C(0.75f, 1f, 0.2f, 1.3f), alMorir = C(0.2f, 0.9f, 0.3f), },
                otra = new() { forma = Forma.Hoja, zona = new(0.25f, 0.55f, 0.9f, 1.9f), mueve = new(-0.42f, 1.6f, 0.16f, 2.4f), nace = 0.05f, muere = 0.045f, alNacer = C(0.3f, 0.6f, 0.16f), alMorir = C(0.55f, 0.6f, 0.12f), fuerza = 0.95f, tapa = 1f }
            },
            ["kitsune"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Llama, zona = new(0.38f, 0.55f, 0.35f, 1.6f), mueve = new(0.22f, 1.5f, 0.06f, 1.3f), nace = 0.085f, muere = 0.035f, alarga = 1.8f, alNacer = C(0.25f, 0.55f, 1f, 1.2f), alMorir = C(0.6f, 0.25f, 1f), fuerza = 0.85f },
                otra = new() { forma = Forma.Hoja, zona = new(0.3f, 0.65f, 1f, 2f), mueve = new(-0.36f, 1.3f, 0.2f, 2.8f), nace = 0.035f, muere = 0.03f, alNacer = C(1f, 0.72f, 0.82f), alMorir = C(1f, 0.55f, 0.72f), fuerza = 0.9f, tapa = 1f }
            },
            ["minotauro"] = new()
            {
                cuantas = 24,
                una = new() { forma = Forma.Humo, zona = new(0.15f, 0.45f, 0.02f, 0.15f), mueve = new(0.18f, 0.4f, 0.05f, 1.8f), nace = 0.1f, muere = 0.3f, alNacer = C(0.42f, 0.34f, 0.26f), alMorir = C(0.3f, 0.26f, 0.22f), fuerza = 0.38f, tapa = 1f },
                otra = new() { forma = Forma.Brasa, zona = new(0.12f, 0.4f, 0.7f, 1.75f), mueve = new(0.55f, 0.7f, 0.08f, 1.3f), nace = 0.034f, muere = 0.01f, alNacer = C(1f, 0.55f, 0.15f, 1.6f), alMorir = C(1f, 0.15f, 0.03f) }
            },
            ["anubis"] = new()
            {
                cuantas = 34,
                una = new() { forma = Forma.Luz, zona = new(0.34f, 0.6f, 0.02f, 1.1f), mueve = new(0.32f, 3.2f, 0.03f, 1.9f), nace = 0.05f, muere = 0.03f, alarga = 0.45f, alNacer = C(0.85f, 0.64f, 0.32f), alMorir = C(0.8f, 0.55f, 0.24f), fuerza = 0.75f, tapa = 0.8f },
                otra = new() { forma = Forma.Estrella, zona = new(0.25f, 0.5f, 0.6f, 1.95f), mueve = new(0.1f, 0.6f, 0.02f, 1.1f), nace = 0.06f, muere = 0.03f, alNacer = C(1f, 0.82f, 0.35f, 1.3f), alMorir = C(1f, 0.6f, 0.15f) }
            },
            ["valquiria"] = new()
            {
                cuantas = 30,
                una = new() { forma = Forma.Copo, zona = new(0.3f, 0.7f, 0.7f, 2.05f), mueve = new(-0.3f, 0.8f, 0.12f, 2.6f), nace = 0.034f, muere = 0.03f, alNacer = C(0.85f, 0.95f, 1f, 1.1f), alMorir = C(0.5f, 0.8f, 1f), fuerza = 0.95f, tapa = 0.35f },
                otra = new() { forma = Forma.Humo, zona = new(0.1f, 0.42f, 0.05f, 1.4f), mueve = new(-0.1f, 0.7f, 0.05f, 1.9f), nace = 0.12f, muere = 0.26f, alNacer = C(0.5f, 0.75f, 0.95f), alMorir = C(0.35f, 0.6f, 0.9f), fuerza = 0.17f }
            },
            ["oni"] = new()
            {
                cuantas = 32,
                una = new() { forma = Forma.Llama, zona = new(0.16f, 0.4f, 0.9f, 1.62f), mueve = new(0.42f, 0.4f, 0.03f, 0.8f), nace = 0.12f, muere = 0.04f, alarga = 1.7f, alNacer = C(1f, 0.32f, 0.08f, 1.2f), alMorir = C(0.8f, 0.02f, 0.08f), fuerza = 0.6f },
                otra = new() { forma = Forma.Brasa, zona = new(0.2f, 0.6f, 0.1f, 1.7f), mueve = new(0.7f, 0.8f, 0.1f, 1.4f), nace = 0.03f, muere = 0.01f, alNacer = C(1f, 0.45f, 0.1f, 1.7f), alMorir = C(1f, 0.05f, 0.02f) }
            },
            ["kraken"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Burbuja, zona = new(0.25f, 0.55f, 0.1f, 1.5f), mueve = new(0.38f, 0.7f, 0.08f, 2.2f), nace = 0.03f, muere = 0.055f, alNacer = C(0.5f, 0.95f, 1f), alMorir = C(0.3f, 0.8f, 0.95f), fuerza = 0.9f },
                otra = new() { forma = Forma.Luz, zona = new(0.3f, 0.6f, 0.15f, 1.7f), mueve = new(0.05f, 1.4f, 0.12f, 2.4f), nace = 0.06f, muere = 0.03f, alNacer = C(0.1f, 0.9f, 0.85f, 1.2f), alMorir = C(0.1f, 0.35f, 1f), fuerza = 0.8f }
            },
            ["parca"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Humo, zona = new(0.12f, 0.42f, 0.02f, 0.7f), mueve = new(0.24f, 1f, 0.07f, 2f), nace = 0.14f, muere = 0.32f, alNacer = C(0.05f, 0.09f, 0.07f), alMorir = C(0.02f, 0.03f, 0.03f), fuerza = 0.6f, tapa = 1f },
                otra = new() { forma = Forma.Llama, zona = new(0.32f, 0.55f, 0.5f, 1.8f), mueve = new(0.3f, 1.8f, 0.1f, 1.7f), nace = 0.06f, muere = 0.03f, alarga = 2f, alNacer = C(0.3f, 1f, 0.6f, 1.1f), alMorir = C(0.05f, 0.5f, 0.35f), fuerza = 0.75f }
            },
            ["gorgona"] = new()
            {
                cuantas = 28,
                una = new() { forma = Forma.Burbuja, zona = new(0.2f, 0.5f, 0.05f, 1.2f), mueve = new(0.3f, 0.8f, 0.06f, 1.8f), nace = 0.02f, muere = 0.045f, alNacer = C(0.55f, 1f, 0.2f), alMorir = C(0.25f, 0.85f, 0.15f), fuerza = 0.95f },
                otra = new() { forma = Forma.Humo, zona = new(0.1f, 0.45f, 0.02f, 0.5f), mueve = new(0.2f, 1.2f, 0.06f, 2.2f), nace = 0.12f, muere = 0.28f, alNacer = C(0.25f, 0.6f, 0.12f), alMorir = C(0.08f, 0.3f, 0.1f), fuerza = 0.3f, tapa = 0.35f }
            },
            ["golem"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Brasa, zona = new(0.15f, 0.45f, 0.5f, 1.7f), mueve = new(0.6f, 0.5f, 0.06f, 1.3f), nace = 0.036f, muere = 0.01f, alNacer = C(1f, 0.6f, 0.15f, 1.7f), alMorir = C(1f, 0.12f, 0.02f) },
                otra = new() { forma = Forma.Humo, zona = new(0.3f, 0.55f, 0.1f, 1.5f), mueve = new(0.04f, 1.4f, 0.03f, 2.4f), nace = 0.045f, muere = 0.05f, alNacer = C(0.26f, 0.24f, 0.21f), alMorir = C(0.2f, 0.18f, 0.16f), fuerza = 1f, tapa = 1f }
            },
            ["fenix"] = new()
            {
                cuantas = 40,
                una = new() { forma = Forma.Llama, zona = new(0.12f, 0.42f, 0.75f, 1.7f), mueve = new(0.6f, 0.5f, 0.04f, 0.75f), nace = 0.15f, muere = 0.05f, alarga = 1.8f, alNacer = C(1f, 0.62f, 0.12f, 1.25f), alMorir = C(1f, 0.16f, 0.02f), fuerza = 0.65f },
                otra = new() { forma = Forma.Brasa, zona = new(0.2f, 0.7f, 0.2f, 1.9f), mueve = new(0.8f, 1f, 0.14f, 1.5f), nace = 0.034f, muere = 0.012f, alNacer = C(1f, 0.8f, 0.3f, 1.8f), alMorir = C(1f, 0.25f, 0.04f) }
            }
        };

        // A lo largo del cañón, medido desde la empuñadura.
        static readonly Dictionary<string, Efecto> camuflajes = new()
        {
            ["jade"] = new()
            {
                cuantas = 22,
                una = new() { forma = Forma.Estrella, zona = new(0.01f, 0.045f, 0f, 0.09f), mueve = new(0.03f, 0.8f, 0f, 1.1f), nace = 0.022f, muere = 0.01f, alNacer = C(0.55f, 1f, 0.75f, 1.2f), alMorir = C(0.2f, 0.9f, 0.5f) },
                otra = new() { forma = Forma.Hoja, zona = new(0.03f, 0.075f, 0.02f, 0.12f), mueve = new(-0.05f, 1.6f, 0.02f, 1.8f), nace = 0.012f, muere = 0.01f, alNacer = C(0.25f, 0.8f, 0.45f), alMorir = C(0.1f, 0.5f, 0.3f), fuerza = 0.9f, tapa = 0.8f }
            },
            ["obsidiana"] = new()
            {
                cuantas = 20,
                una = new() { forma = Forma.Humo, zona = new(0.01f, 0.04f, 0f, 0.08f), mueve = new(0.05f, 0.8f, 0.01f, 1.6f), nace = 0.025f, muere = 0.06f, alNacer = C(0.25f, 0.08f, 0.45f), alMorir = C(0.06f, 0.02f, 0.14f), fuerza = 0.5f, tapa = 0.7f },
                otra = new() { forma = Forma.Rayo, zona = new(0.012f, 0.03f, 0.01f, 0.08f), mueve = new(0f, 0f, 0f, 0.45f), nace = 0.02f, muere = 0.024f, alarga = 1.8f, alNacer = C(0.7f, 0.4f, 1f, 1.5f), alMorir = C(0.4f, 0.15f, 1f), fuerza = 0.9f }
            },
            ["hielo"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Copo, zona = new(0.02f, 0.07f, 0f, 0.11f), mueve = new(-0.05f, 0.7f, 0.012f, 1.7f), nace = 0.011f, muere = 0.009f, alNacer = C(0.85f, 0.97f, 1f, 1.2f), alMorir = C(0.5f, 0.8f, 1f), fuerza = 1f, tapa = 0.3f },
                otra = new() { forma = Forma.Humo, zona = new(0.005f, 0.03f, -0.02f, 0.05f), mueve = new(-0.07f, 0.4f, 0.01f, 1.4f), nace = 0.03f, muere = 0.07f, alNacer = C(0.55f, 0.8f, 1f), alMorir = C(0.3f, 0.55f, 0.85f), fuerza = 0.2f }
            },
            ["magma"] = new()
            {
                cuantas = 30,
                una = new() { forma = Forma.Llama, zona = new(0f, 0.018f, 0.045f, 0.085f), mueve = new(0.07f, 0.2f, 0.004f, 0.6f), nace = 0.024f, muere = 0.01f, alarga = 1.7f, alNacer = C(1f, 0.5f, 0.1f, 1.2f), alMorir = C(1f, 0.1f, 0.02f), fuerza = 0.65f },
                otra = new() { forma = Forma.Brasa, zona = new(0.01f, 0.05f, 0f, 0.1f), mueve = new(0.16f, 0.8f, 0.015f, 1.1f), nace = 0.008f, muere = 0.003f, alNacer = C(1f, 0.6f, 0.15f, 1.8f), alMorir = C(1f, 0.1f, 0.02f) }
            },
            ["dragon"] = new()
            {
                cuantas = 26,
                una = new() { forma = Forma.Llama, zona = new(0f, 0.02f, 0.03f, 0.08f), mueve = new(0.06f, 0.3f, 0.005f, 0.7f), nace = 0.02f, muere = 0.008f, alarga = 1.8f, alNacer = C(1f, 0.25f, 0.08f, 1.2f), alMorir = C(0.7f, 0.02f, 0.05f), fuerza = 0.6f },
                otra = new() { forma = Forma.Estrella, zona = new(0.015f, 0.05f, 0f, 0.1f), mueve = new(0.05f, 0.9f, 0f, 1.1f), nace = 0.02f, muere = 0.008f, alNacer = C(1f, 0.8f, 0.3f, 1.3f), alMorir = C(1f, 0.5f, 0.1f) }
            },
            ["galaxia"] = new()
            {
                cuantas = 30,
                una = new() { forma = Forma.Estrella, zona = new(0.02f, 0.08f, 0f, 0.1f), mueve = new(0.01f, 1.8f, 0.004f, 1.7f), nace = 0.02f, muere = 0.012f, alNacer = C(0.8f, 0.85f, 1f, 1.3f), alMorir = C(0.6f, 0.4f, 1f) },
                otra = new() { forma = Forma.Humo, zona = new(0.01f, 0.05f, 0f, 0.09f), mueve = new(0.02f, 1.4f, 0.006f, 1.9f), nace = 0.035f, muere = 0.07f, alNacer = C(0.5f, 0.2f, 0.9f), alMorir = C(0.1f, 0.35f, 0.9f), fuerza = 0.22f }
            }
        };

        /// <returns>Null si va sin efectos, como los soldados.</returns>
        public static Efecto DePersonaje(string clave) => personajes.GetValueOrDefault(clave);

        public static Efecto DeCamuflaje(string clave) => camuflajes.GetValueOrDefault(clave);
    }
}
