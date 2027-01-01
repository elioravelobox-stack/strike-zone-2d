using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Cómo va vestida una persona: cuánto hay de cada color en su camiseta y en su pantalón. Son solo esos números:
    /// con ellos no se puede volver a la foto.
    /// </summary>
    public sealed class FirmaRopa
    {
        /// <summary>Con menos diferencia que esta, dos jugadores van vestidos casi igual y se confundirían.</summary>
        public const float CasiIguales = 0.33f;

        const int Tonos = 12;
        const int Grises = 6;
        const int Casillas = Tonos * 2 + Grises;

        // El pantalón ayuda a distinguir dos camisetas parecidas, pero se ve peor: cuenta la mitad.
        const float PesoDelPantalon = 0.5f;

        // De pie se es mucho más alto que ancho. Si no, está agachado o solo se ve medio cuerpo.
        const float AltoDeCuerpoEntero = 1.8f;

        // Raíz de la parte que ocupa cada color. Null si no se vio el pantalón.
        readonly float[] camiseta;
        readonly float[] pantalon;

        FirmaRopa(float[] camiseta, float[] pantalon)
        {
            this.camiseta = camiseta;
            this.pantalon = pantalon;
        }

        public bool ConPantalon => pantalon != null;

        /// <summary>Mide la ropa de alguien en la foto que se le dio al detector. Null si no se ve.</summary>
        /// <param name="persona">Recuadro en píxeles, desde arriba a la izquierda.</param>
        /// <param name="ampliacion">Con menos de 1, arriba y abajo la foto es un reflejo que no cuenta.</param>
        public static FirmaRopa Medir(Color32[] imagen, Rect persona, float ampliacion)
        {
            var luz = Recorte.CorregirLuz(imagen);
            var camiseta = Repartir(imagen, Pecho(persona), luz);
            if (camiseta == null)
                return null;
            var piernas = Zona(persona, 0.28f, 0.56f, 0.44f, 0.22f);
            var fin = DetectorPersonas.Lado * (1f + Mathf.Min(ampliacion, 1f)) / 2f;
            var entero = persona.height >= persona.width * AltoDeCuerpoEntero && piernas.yMax <= fin;
            return new FirmaRopa(camiseta, entero ? Repartir(imagen, piernas, luz) : null);
        }

        /// <summary>La media de varias vistas de la misma persona.</summary>
        public static FirmaRopa Promediar(IReadOnlyList<FirmaRopa> vistas)
        {
            var (camiseta, pantalon, conPantalon) = (new float[Casillas], new float[Casillas], 0);
            foreach (var vista in vistas)
            {
                conPantalon += vista.ConPantalon ? 1 : 0;
                for (var i = 0; i < Casillas; i++)
                {
                    camiseta[i] += vista.camiseta[i];
                    pantalon[i] += vista.ConPantalon ? vista.pantalon[i] : 0f;
                }
            }
            return new FirmaRopa(Igualar(camiseta), conPantalon * 2 > vistas.Count ? Igualar(pantalon) : null);
        }

        /// <summary>De 0, idénticas, a 1, sin ningún color en común.</summary>
        public float Distancia(FirmaRopa otra) => Distancia(otra, ConPantalon && otra.ConPantalon);

        /// <param name="conPantalon">Para comparar a uno con varios hay que medir lo mismo en todos.</param>
        public float Distancia(FirmaRopa otra, bool conPantalon)
        {
            var deCamiseta = Separacion(camiseta, otra.camiseta);
            return conPantalon
                ? (deCamiseta + PesoDelPantalon * Separacion(pantalon, otra.pantalon)) / (1f + PesoDelPantalon)
                : deCamiseta;
        }

        /// <summary>Texto corto para guardarla en la sala: 40 letras, u 80 si se vio el pantalón.</summary>
        public string Codificar()
        {
            var bytes = new byte[ConPantalon ? Casillas * 2 : Casillas];
            for (var i = 0; i < bytes.Length; i++)
                bytes[i] = (byte)Mathf.RoundToInt((i < Casillas ? camiseta[i] : pantalon[i - Casillas]) * 255f);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>Null si no hay nada guardado o no se entiende.</summary>
        public static FirmaRopa Leer(string texto)
        {
            var bytes = new byte[Casillas * 2];
            if (string.IsNullOrEmpty(texto) || !Convert.TryFromBase64String(texto, bytes, out var largo)
                || (largo != Casillas && largo != Casillas * 2))
                return null;
            float[] Parte(int desde)
            {
                var parte = new float[Casillas];
                for (var i = 0; i < Casillas; i++)
                    parte[i] = bytes[desde + i];
                return Igualar(parte);
            }
            return new FirmaRopa(Parte(0), largo == Casillas ? null : Parte(Casillas));
        }

        public Color ColorDeCamiseta => Mezclar(camiseta);

        /// <summary>Null si no se vio.</summary>
        public Color? ColorDePantalon => ConPantalon ? Mezclar(pantalon) : null;

        /// <summary>El centro del recuadro, por debajo de la cabeza y por encima de la cintura.</summary>
        public static RectInt Pecho(Rect persona) => Zona(persona, 0.3f, 0.22f, 0.4f, 0.25f);

        static RectInt Zona(Rect persona, float x, float y, float ancho, float alto) => new(
            (int)(persona.x + persona.width * x), (int)(persona.y + persona.height * y),
            Mathf.Max((int)(persona.width * ancho), 2), Mathf.Max((int)(persona.height * alto), 2));

        // Cada píxel se reparte entre las casillas vecinas: así un cambio pequeño de luz no lo lleva de golpe a otra.
        static float[] Repartir(Color32[] imagen, RectInt zona, Vector3 luz)
        {
            const int lado = DetectorPersonas.Lado;
            var partes = new float[Casillas];
            var total = 0;
            for (var y = Mathf.Max(zona.yMin, 0); y < Mathf.Min(zona.yMax, lado); y += 2)
            {
                for (var x = Mathf.Max(zona.xMin, 0); x < Mathf.Min(zona.xMax, lado); x += 2)
                {
                    var pixel = imagen[y * lado + x];
                    Color.RGBToHSV(new Color(
                        Mathf.Min(pixel.r * luz.x / 255f, 1f),
                        Mathf.Min(pixel.g * luz.y / 255f, 1f),
                        Mathf.Min(pixel.b * luz.z / 255f, 1f)), out var h, out var s, out var v);
                    // En lo casi gris o casi negro el tono es puro ruido: cuenta como gris.
                    var viveza = ColorRopa.Tramo(0.1f, 0.38f, s) * ColorRopa.Tramo(0.05f, 0.18f, v);
                    var claro = ColorRopa.Tramo(0.25f, 0.75f, v);
                    var tono = (int)(h * Tonos) % Tonos;
                    var resto = h * Tonos - (int)(h * Tonos);
                    var siguiente = (tono + 1) % Tonos;
                    partes[tono * 2] += viveza * (1f - resto) * (1f - claro);
                    partes[tono * 2 + 1] += viveza * (1f - resto) * claro;
                    partes[siguiente * 2] += viveza * resto * (1f - claro);
                    partes[siguiente * 2 + 1] += viveza * resto * claro;

                    var gris = Mathf.Min(v * (Grises - 1), Grises - 1.001f);
                    partes[Tonos * 2 + (int)gris] += (1f - viveza) * (1f - (gris - (int)gris));
                    partes[Tonos * 2 + (int)gris + 1] += (1f - viveza) * (gris - (int)gris);
                    total++;
                }
            }
            return total == 0 ? null : Suavizar(partes);
        }

        // Cada casilla presta algo a las de al lado: dos teléfonos no ven nunca el mismo color igual.
        static float[] Suavizar(float[] partes)
        {
            var suaves = new float[Casillas];
            for (var tono = 0; tono < Tonos; tono++)
            {
                for (var claridad = 0; claridad < 2; claridad++)
                {
                    for (var paso = -1; paso <= 1; paso++)
                    {
                        var parte = partes[tono * 2 + claridad] * (paso == 0 ? 0.64f : 0.18f);
                        var destino = (tono + paso + Tonos) % Tonos * 2;
                        suaves[destino + claridad] += parte * 0.75f;
                        suaves[destino + 1 - claridad] += parte * 0.25f;
                    }
                }
            }
            for (var gris = 0; gris < Grises; gris++)
            {
                for (var paso = -1; paso <= 1; paso++)
                    suaves[Tonos * 2 + Mathf.Clamp(gris + paso, 0, Grises - 1)] +=
                        partes[Tonos * 2 + gris] * (paso == 0 ? 0.6f : 0.2f);
            }
            for (var i = 0; i < Casillas; i++)
                suaves[i] = Mathf.Sqrt(suaves[i]);
            return Igualar(suaves);
        }

        // Deja en 1 la suma de los cuadrados, sea cual sea el tamaño de la persona en la foto.
        static float[] Igualar(float[] raices)
        {
            var suma = 0f;
            foreach (var raiz in raices)
                suma += raiz * raiz;
            var escala = suma > 0f ? 1f / Mathf.Sqrt(suma) : 0f;
            for (var i = 0; i < raices.Length; i++)
                raices[i] *= escala;
            return raices;
        }

        static float Separacion(float[] una, float[] otra)
        {
            var comun = 0f;
            for (var i = 0; i < Casillas; i++)
                comun += una[i] * otra[i];
            return Mathf.Sqrt(Mathf.Max(0f, 1f - comun));
        }

        // Un color para enseñar en la sala: manda el que más se ve.
        static Color Mezclar(float[] raices)
        {
            var (mezcla, total) = (Vector4.zero, 0f);
            for (var i = 0; i < Casillas; i++)
            {
                var peso = Mathf.Pow(raices[i], 4f);
                Vector4 color = i < Tonos * 2
                    ? Color.HSVToRGB(i / 2 / (float)Tonos, 0.75f, i % 2 == 0 ? 0.4f : 0.85f)
                    : Color.white * ((i - Tonos * 2) / (Grises - 1f));
                mezcla += color * peso;
                total += peso;
            }
            Color media = mezcla / Mathf.Max(total, 1e-6f);
            media.a = 1f;
            return media;
        }
    }
}
