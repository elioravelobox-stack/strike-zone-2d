using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Combate
{
    /// <summary>
    /// Construye cada arma con piezas simples, para que se distingan por su silueta sin descargar modelos.
    /// El cañón apunta hacia +Z y las medidas van en metros.
    /// </summary>
    sealed class ModeloArma
    {
        static readonly Color Negro = new(0.09f, 0.095f, 0.11f);
        static readonly Color Acero = new(0.27f, 0.28f, 0.31f);
        static readonly Color Madera = new(0.42f, 0.2f, 0.08f);
        static readonly Color Baquelita = new(0.5f, 0.21f, 0.07f);
        static readonly Color Luz = new(0.05f, 0.6f, 0.95f);

        readonly Transform raiz;
        readonly Material materialBase;
        readonly Dictionary<Color, Material> materiales = new();

        /// <summary>Punta del cañón, donde sale el fogonazo.</summary>
        public Vector3 Boca { get; private set; }

        public ModeloArma(Transform raiz, Material materialBase, string clave)
        {
            this.raiz = raiz;
            this.materialBase = materialBase;
            switch (clave)
            {
                case "uzi": Uzi(); break;
                case "escopeta": Escopeta(); break;
                case "ak47": Ak47(); break;
                case "m4": M4(); break;
                default: Rifle(); break;
            }
        }

        public void Soltar()
        {
            foreach (var material in materiales.Values)
                Object.Destroy(material);
        }

        void Rifle()
        {
            Cubo("Cuerpo", 0f, 0f, 0f, 0.032f, 0.045f, 0.2f, Negro);
            Tubo("Canon", 0f, 0.006f, 0.16f, 0.014f, 0.13f, Acero);
            Cubo("Cargador", 0f, -0.05f, 0.03f, 0.02f, 0.07f, 0.035f, Negro);
            Cubo("Culata", 0f, -0.045f, -0.07f, 0.024f, 0.06f, 0.03f, Negro);
            Cubo("Mira", 0f, 0.034f, 0f, 0.016f, 0.02f, 0.07f, Acero);
            Cubo("Luz", -0.0175f, 0.004f, 0.02f, 0.002f, 0.007f, 0.13f, Luz);
            Boca = new Vector3(0f, 0.006f, 0.24f);
        }

        // Compacta: caja recta, cañón corto y el cargador dentro de la empuñadura.
        void Uzi()
        {
            Cubo("Caja", 0f, 0.004f, 0.02f, 0.034f, 0.044f, 0.165f, Negro);
            Cubo("Tapa", 0f, 0.029f, 0.02f, 0.026f, 0.008f, 0.16f, Acero);
            Cubo("Palanca", 0f, 0.038f, 0.05f, 0.01f, 0.012f, 0.014f, Acero);
            Tubo("Tuerca", 0f, 0.008f, 0.112f, 0.026f, 0.022f, Acero);
            Tubo("Canon", 0f, 0.008f, 0.14f, 0.013f, 0.045f, Negro);
            Cubo("Empunadura", 0f, -0.045f, 0.015f, 0.026f, 0.06f, 0.036f, Negro);
            Cubo("Cargador", 0f, -0.105f, 0.015f, 0.018f, 0.075f, 0.026f, Acero);
            Cubo("Guardamonte", 0f, -0.028f, 0.052f, 0.01f, 0.005f, 0.04f, Negro);
            Cubo("Alza", 0f, 0.041f, -0.05f, 0.022f, 0.016f, 0.008f, Negro);
            Cubo("Punto", 0f, 0.041f, 0.09f, 0.006f, 0.016f, 0.006f, Negro);
            Boca = new Vector3(0f, 0.008f, 0.17f);
        }

        // Dos tubos largos, corredera y culata de madera.
        void Escopeta()
        {
            Cubo("Cuerpo", 0f, 0f, -0.02f, 0.032f, 0.05f, 0.13f, Acero);
            Tubo("Canon", 0f, 0.014f, 0.17f, 0.021f, 0.28f, Negro);
            Tubo("Deposito", 0f, -0.011f, 0.15f, 0.02f, 0.23f, Negro);
            Tubo("Corredera", 0f, -0.011f, 0.13f, 0.036f, 0.1f, Madera);
            Cubo("Expulsor", 0.0165f, 0.01f, 0f, 0.002f, 0.014f, 0.045f, Negro);
            Cubo("Guardamonte", 0f, -0.036f, -0.02f, 0.01f, 0.005f, 0.045f, Negro);
            Cubo("Culata", 0f, -0.022f, -0.125f, 0.028f, 0.046f, 0.1f, Madera, -12f);
            Cubo("Punto", 0f, 0.027f, 0.3f, 0.005f, 0.006f, 0.005f, Luz);
            Boca = new Vector3(0f, 0.014f, 0.32f);
        }

        // Madera, tubo de gases sobre el cañón y el cargador curvo.
        void Ak47()
        {
            Cubo("Cuerpo", 0f, 0f, -0.01f, 0.031f, 0.042f, 0.17f, Negro);
            Tubo("Tapa", 0f, 0.021f, -0.015f, 0.031f, 0.155f, Acero);
            Cubo("Guardamanos", 0f, 0f, 0.115f, 0.035f, 0.034f, 0.085f, Madera);
            Tubo("Gases", 0f, 0.027f, 0.115f, 0.02f, 0.09f, Madera);
            Tubo("Canon", 0f, 0.004f, 0.215f, 0.012f, 0.13f, Negro);
            Cubo("TomaDeGases", 0f, 0.017f, 0.178f, 0.013f, 0.03f, 0.016f, Negro);
            Cubo("Punto", 0f, 0.027f, 0.255f, 0.005f, 0.042f, 0.012f, Negro);
            Cubo("Alza", 0f, 0.042f, 0.062f, 0.016f, 0.012f, 0.03f, Negro);
            Cubo("Cargador1", 0f, -0.038f, 0.043f, 0.02f, 0.045f, 0.036f, Baquelita, -8f);
            Cubo("Cargador2", 0f, -0.072f, 0.053f, 0.02f, 0.042f, 0.035f, Baquelita, -22f);
            Cubo("Cargador3", 0f, -0.101f, 0.07f, 0.02f, 0.036f, 0.034f, Baquelita, -36f);
            Cubo("Empunadura", 0f, -0.045f, -0.06f, 0.022f, 0.055f, 0.026f, Baquelita, 16f);
            Cubo("Culata", 0f, -0.014f, -0.14f, 0.026f, 0.042f, 0.11f, Madera, -9f);
            Boca = new Vector3(0f, 0.004f, 0.29f);
        }

        // Negra, con riel, asa de transporte y culata regulable.
        void M4()
        {
            Cubo("CuerpoAlto", 0f, 0.008f, 0f, 0.03f, 0.034f, 0.16f, Negro);
            Cubo("CuerpoBajo", 0f, -0.018f, -0.01f, 0.026f, 0.026f, 0.12f, Acero);
            Cubo("Guardamanos", 0f, 0.008f, 0.13f, 0.036f, 0.036f, 0.1f, Negro);
            for (var i = 0; i < 4; i++)
                Cubo("Ranura", 0f, 0.0275f, 0.095f + i * 0.023f, 0.024f, 0.005f, 0.012f, Acero);
            Tubo("Canon", 0f, 0.008f, 0.225f, 0.012f, 0.1f, Acero);
            Tubo("Bocacha", 0f, 0.008f, 0.283f, 0.018f, 0.028f, Negro);
            Cubo("Punto", 0f, 0.032f, 0.192f, 0.006f, 0.04f, 0.014f, Negro);
            Cubo("AsaBase1", 0f, 0.032f, 0.045f, 0.012f, 0.018f, 0.014f, Negro);
            Cubo("AsaBase2", 0f, 0.032f, -0.045f, 0.012f, 0.018f, 0.02f, Negro);
            Cubo("Asa", 0f, 0.045f, 0f, 0.016f, 0.01f, 0.115f, Negro);
            Cubo("Cargador1", 0f, -0.05f, 0.035f, 0.02f, 0.05f, 0.034f, Acero);
            Cubo("Cargador2", 0f, -0.088f, 0.041f, 0.02f, 0.036f, 0.033f, Acero, -12f);
            Cubo("Empunadura", 0f, -0.05f, -0.055f, 0.022f, 0.052f, 0.026f, Negro, 16f);
            Tubo("TuboCulata", 0f, 0.006f, -0.115f, 0.02f, 0.08f, Acero);
            Cubo("Culata", 0f, -0.008f, -0.15f, 0.026f, 0.056f, 0.055f, Negro);
            Boca = new Vector3(0f, 0.008f, 0.305f);
        }

        void Cubo(string nombre, float x, float y, float z, float ancho, float alto, float largo, Color color,
            float inclinacion = 0f)
        {
            var pieza = Bloques.Cubo(raiz, nombre, new Vector3(x, y, z), new Vector3(ancho, alto, largo), Material(color));
            pieza.transform.localRotation = Quaternion.Euler(inclinacion, 0f, 0f);
        }

        void Tubo(string nombre, float x, float y, float z, float grosor, float largo, Color color) =>
            Bloques.Tubo(raiz, nombre, new Vector3(x, y, z), grosor, largo, Material(color));

        Material Material(Color color)
        {
            if (!materiales.TryGetValue(color, out var material))
                materiales[color] = material = Bloques.Pintar(materialBase, color);
            return material;
        }
    }
}
