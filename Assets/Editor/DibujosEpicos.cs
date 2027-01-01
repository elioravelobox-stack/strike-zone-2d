using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Los dibujos de los camuflajes, hechos con fórmulas y sin juntas: cómo está partido el metal y lo que lleva dentro. Las cuatro cifras
    /// de cada punto no son un color: las explica Epico.hlsl.
    /// </summary>
    public static partial class DibujosCamuflaje
    {
        // --- El metal ----------------------------------------------------------------------------------

        // La altura de cada punto. La junta es cero donde el metal está abierto y crece al alejarse; el tono, lo claro que es.
        delegate float Corte(float x, float y, out float junta, out float tono);

        static readonly Dictionary<string, Corte> Cortes = new()
        {
            ["placas"] = Placa, ["glifos"] = Glifo, ["facetas"] = Faceta, ["corteza"] = Corteza, ["escamas"] = Escama, ["remolino"] = Remolino,
            ["vetas"] = Veta, ["panal"] = Panal, ["huesos"] = Osamenta, ["tajos"] = Tajo
        };

        /// <summary>Con la X, de 0 a 1, a lo largo del cañón.</summary>
        public static Func<float, float, Color> Metal(string corte)
        {
            const float paso = 1f / 1024f;
            var en = Cortes[corte];
            return (x, y) =>
            {
                var alto = en(x, y, out var junta, out var tono);
                var (dx, dy) = (en(x + paso, y, out _, out _) - en(x - paso, y, out _, out _), en(x, y + paso, out _, out _) - en(x, y - paso, out _, out _));
                float Cifra(float d) => 0.5f - 0.5f * Mathf.Clamp(d / (2f * paso) * 0.14f, -1f, 1f);
                return Con(new Color(Cifra(dx), Cifra(dy), Mathf.Clamp01(junta)), Mathf.Clamp01(tono + alto * 0.3f));
            };
        }

        static float Suave(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

        // Astillas largas, cada una inclinada a su manera, y otras menudas dentro de cada una.
        static float Placa(float x, float y, out float junta, out float tono)
        {
            var (tx, ty) = (x + (Nube(x, y, 9, 4, 31) - 0.5f) * 0.07f, y + (Nube(x, y, 11, 4, 32) - 0.5f) * 0.03f);
            return Partido(tx, ty, 3, 7, out junta, out tono) + (Nube(x, y, 40, 3, 37) - 0.5f) * 0.035f;
        }

        // Las mismas astillas, arrastradas por una corriente.
        static float Remolino(float x, float y, out float junta, out float tono)
        {
            var (tx, ty) = (x + (Nube(x, y, 2, 2, 71) - 0.5f) * 0.55f, y + (Nube(x, y, 2, 3, 72) - 0.5f) * 0.42f);
            return Partido(tx, ty, 2, 9, out junta, out tono) + (Nube(x, y, 40, 3, 37) - 0.5f) * 0.03f;
        }

        static float Partido(float x, float y, int largo, int alto, out float junta, out float tono)
        {
            Astillas(x, y, largo, alto, 33, out var grande, out var quien, out var hacia);
            Astillas(x + 0.13f, y + 0.41f, largo * 3, alto * 3, 34, out var menuda, out var suya, out var dentro);
            junta = Mathf.Min(grande, 0.26f + menuda * 1.3f);
            tono = 0.15f + 0.6f * Azar(quien, 4, 35) + 0.25f * Azar(suya, 4, 36);
            return (Azar(quien, 2, 35) - 0.5f) * 0.5f * hacia.x + (Azar(quien, 3, 35) - 0.5f) * 0.55f * hacia.y
                + ((Azar(suya, 2, 36) - 0.5f) * dentro.x + (Azar(suya, 3, 36) - 0.5f) * dentro.y) * 0.1f
                + Suave(0f, 0.2f, grande) * 0.16f + Suave(0f, 0.2f, menuda) * 0.03f;
        }

        // Cristal roto: caras grandes y planas, muy inclinadas, con otras menores.
        static float Faceta(float x, float y, out float junta, out float tono)
        {
            Astillas(x + (Nube(x, y, 5, 2, 51) - 0.5f) * 0.03f, y, 3, 5, 52, out var grande, out var quien, out var hacia);
            Astillas(x + 0.3f, y + 0.2f, 7, 13, 53, out var menuda, out var suya, out var dentro);
            var onda = Mathf.Sin((hacia.magnitude + Azar(quien, 5, 52)) * 34f) * 0.006f;
            junta = Mathf.Min(grande * 1.25f, 0.2f + menuda * 1.2f);
            tono = 0.1f + 0.45f * Azar(quien, 4, 52) + 0.45f * Azar(suya, 4, 53);
            return (Azar(quien, 2, 52) - 0.5f) * 0.95f * hacia.x + (Azar(quien, 3, 52) - 0.5f) * 0.95f * hacia.y
                + ((Azar(suya, 2, 53) - 0.5f) * dentro.x + (Azar(suya, 3, 53) - 0.5f) * dentro.y) * 0.28f + onda;
        }

        // Piedra labrada en sillares, cada uno con su greca.
        static float Glifo(float x, float y, out float junta, out float tono)
        {
            const int largo = 5, filas = 7;
            var (roe, py) = ((Nube(x, y, 30, 3, 61) - 0.5f) * 0.006f, y * filas);
            var fila = Mathf.FloorToInt(py);
            var px = x * largo + (fila & 1) * 0.5f + Azar(new Vector2Int(0, (fila % filas + filas) % filas), 1, 62) * 0.3f;
            var columna = Mathf.FloorToInt(px);
            var quien = new Vector2Int((columna % largo + largo) % largo, (fila % filas + filas) % filas);
            var q = new Vector2((px - columna - 0.5f) * 2f, (py - fila - 0.5f) * 2f);
            var borde = Mathf.Min((1f - Mathf.Abs(q.x)) * 0.5f / largo, (1f - Mathf.Abs(q.y)) * 0.5f / filas) + roe;
            var u = new Vector2(q.x * filas / largo, q.y);
            if (Azar(quien, 2, 62) < 0.5f)
                u.x = -u.x;
            var r = Mathf.Max(Mathf.Abs(u.x), Mathf.Abs(u.y));
            var labra = Azar(quien, 3, 62) switch
            {
                // Caracol cuadrado
                < 0.5f => Mathf.Abs(Mathf.Repeat(r * 2.6f - Vuelta(u, r), 1f) - 0.5f) * 2f,
                < 0.68f => Mathf.Abs(Mathf.Repeat(r * 2.2f, 1f) - 0.5f) * 2f,
                < 0.84f => Mathf.Abs(Mathf.Repeat(u.y * 1.5f + (Mathf.Abs(u.x) < 0.4f ? 0.5f : 0f), 1f) - 0.5f) * 2f,
                _ => Mathf.Clamp01(Mathf.Abs(u.magnitude - 0.5f) * 4f)
            };
            var surco = 1f - Suave(0.12f, 0.42f, labra) * 1f;
            surco *= Suave(0.006f, 0.014f, borde);
            // La luz va en la greca; entre los sillares solo queda la sombra.
            junta = Mathf.Min(0.1f + borde * 12f, 0.95f - surco * 0.93f);
            tono = 0.2f + 0.4f * Azar(quien, 4, 62) + 0.3f * Nube(x, y, 12, 4, 63) - 0.25f * surco;
            return Suave(0f, 0.016f, borde) * 0.11f - surco * 0.05f + (Nube(x, y, 34, 4, 64) - 0.5f) * 0.04f;
        }

        // Cuánto se ha andado del borde de un cuadrado, de 0 a 1.
        static float Vuelta(Vector2 u, float r)
        {
            if (r < 1e-5f)
                return 0f;
            if (Mathf.Abs(u.x) > Mathf.Abs(u.y))
                return u.x > 0f ? (u.y / r + 1f) / 8f : (1f - u.y / r) / 8f + 0.5f;
            return u.y > 0f ? (1f - u.x / r) / 8f + 0.25f : (u.x / r + 1f) / 8f + 0.75f;
        }

        // Costra de lava: panes abombados y rugosos.
        static float Corteza(float x, float y, out float junta, out float tono)
        {
            var (tx, ty) = (x + (Nube(x, y, 6, 4, 54) - 0.5f) * 0.09f, y + (Nube(x, y, 6, 4, 55) - 0.5f) * 0.09f);
            Celdas(tx, ty, 7, 56, out var cerca, out var segunda, out var quien, out _);
            var rugoso = Nube(x, y, 20, 5, 57);
            junta = (segunda - cerca) * 0.95f;
            tono = 0.1f + 0.35f * Azar(quien, 4, 56) + 0.5f * rugoso;
            return Suave(0f, 0.4f, segunda - cerca) * 0.17f + (rugoso - 0.5f) * 0.1f;
        }

        // Escamas montadas unas sobre otras, con la punta hacia la boca del arma.
        static float Escama(float x, float y, out float junta, out float tono)
        {
            const int largo = 9, filas = 14;
            var (px, py) = (x * largo + (Nube(x, y, 5, 3, 58) - 0.5f) * 0.3f, y * filas + (Nube(x, y, 5, 3, 59) - 0.5f) * 0.3f);
            var fila = Mathf.FloorToInt(py);
            var (cerca, suya, lado) = (float.MaxValue, default(Vector2Int), 0f);
            for (var j = -1; j <= 1; j++)
            {
                var (f, corre) = (fila + j, ((fila + j) & 1) * 0.5f);
                var v = Mathf.Abs(py - f - 0.5f) / 0.98f;
                if (v >= 1f)
                    continue;
                var hasta = 0.95f * (1f - Mathf.Pow(v, 1.7f));
                for (var i = -2; i <= 1; i++)
                {
                    var c = Mathf.FloorToInt(px - corre) + i;
                    var falta = c + 0.4f + hasta - (px - corre);
                    if (falta >= 0f && falta < cerca)
                        (cerca, suya, lado) = (falta, new Vector2Int((c % largo + largo) % largo, (f % filas + filas) % filas), v);
                }
            }
            cerca = Mathf.Min(cerca, 1.2f);
            var estria = Mathf.Abs(Mathf.Sin(lado * 13f)) * 0.018f * Suave(0.05f, 0.3f, cerca);
            junta = Mathf.Min(cerca * 1.5f, 0.8f);
            tono = 0.1f + 0.45f * Azar(suya, 4, 60) + 0.35f * Mathf.Clamp01(1f - cerca);
            return Suave(0f, 0.12f, cerca) * 0.07f - cerca * 0.13f - lado * 0.06f - estria;
        }

        // La quemadura que deja un rayo: ramas finas en un metal cepillado.
        static float Veta(float x, float y, out float junta, out float tono)
        {
            var (dx, dy) = (Nube(x, y, 7, 4, 73) - 0.5f, Nube(x, y, 7, 4, 74) - 0.5f);
            var tronco = Mathf.Abs(2f * Nube(x + dx * 0.16f, y + dy * 0.16f, 3, 3, 75) - 1f);
            var rama = Mathf.Abs(2f * Nube(x + dy * 0.1f, y + dx * 0.1f, 8, 2, 76) - 1f);
            var cepillo = Nube(x, y * 9f, 10, 3, 77);
            junta = Mathf.Min(tronco * 1.5f, 0.17f + rama * 0.9f + tronco * 0.5f);
            tono = 0.15f + 0.5f * cepillo + 0.25f * Nube(x, y, 4, 3, 78);
            return Suave(0f, 0.16f, tronco) * 0.07f + Suave(0f, 0.12f, rama) * 0.025f + (cepillo - 0.5f) * 0.02f;
        }

        // Blindaje de seis lados, con unas piezas más hundidas que otras.
        static float Panal(float x, float y, out float junta, out float tono)
        {
            const int largo = 8, filas = 10;
            var (cerca, segunda, suya) = (float.MaxValue, float.MaxValue, default(Vector2Int));
            var fila = Mathf.RoundToInt(y * filas);
            for (var j = -2; j <= 2; j++)
            {
                var corre = ((fila + j) & 1) * 0.5f;
                var columna = Mathf.RoundToInt(x * largo - corre);
                for (var i = -1; i <= 1; i++)
                {
                    var lejos = new Vector2(x * largo - corre - columna - i, (y * filas - fila - j) * 0.866f).magnitude;
                    if (lejos < cerca)
                        (segunda, cerca, suya) = (cerca, lejos, new Vector2Int(((columna + i) % largo + largo) % largo, ((fila + j) % filas + filas) % filas));
                    else if (lejos < segunda)
                        segunda = lejos;
                }
            }
            var (borde, hunde) = (segunda - cerca, Azar(suya, 2, 79));
            var ranura = Suave(0.07f, 0.02f, Mathf.Abs(borde - 0.42f)) * (hunde > 0.45f ? 1f : 0f);
            junta = Mathf.Min(borde * (hunde < 0.18f ? 0.3f : 0.9f), 0.95f - ranura * 0.68f);
            tono = 0.2f + 0.45f * Azar(suya, 4, 79) + 0.2f * Nube(x, y, 20, 3, 80);
            return Suave(0f, 0.13f, borde) * (0.1f + 0.08f * hunde) - ranura * 0.03f + (Nube(x, y, 40, 3, 81) - 0.5f) * 0.02f;
        }

        // Huesos largos, apretados unos contra otros.
        static float Osamenta(float x, float y, out float junta, out float tono)
        {
            const int largo = 3, filas = 8;
            var (tx, ty) = (x + (Nube(x, y, 5, 3, 82) - 0.5f) * 0.06f, y * filas + (Nube(x, y, 3, 3, 83) - 0.5f) * 2.4f);
            var fila = Mathf.FloorToInt(ty);
            var suya = (fila % filas + filas) % filas;
            var px = tx * largo + Azar(new Vector2Int(0, suya), 1, 84);
            var cual = new Vector2Int((Mathf.FloorToInt(px) % largo + largo) % largo, suya);
            var (t, v) = (Mathf.Abs(Mathf.Repeat(px, 1f) * 2f - 1f), Mathf.Abs((ty - fila) * 2f - 1f));
            // Más finos por la caña que por las cabezas.
            var ancho = 0.72f + 0.26f * Suave(0.55f, 0.9f, t) - 0.1f * Azar(cual, 2, 84);
            var borde = Mathf.Min(ancho - v, (1f - t) * 2.2f);
            var fibra = Nube(x, y * 6f, 14, 4, 85);
            var poro = Suave(0.3f, 0.2f, Nube(x, y, 32, 2, 86));
            // Entre hueso y hueso, sombra: la brasa solo asoma donde falta alguno y al disparar.
            junta = Mathf.Min(0.11f + Mathf.Max(0f, borde) * 0.9f, 0.95f - poro * 0.3f);
            tono = (0.25f + 0.3f * Azar(cual, 4, 84) + 0.45f * fibra - poro * 0.3f) * Suave(-0.05f, 0.25f, borde);
            return Mathf.Sqrt(Mathf.Clamp01(borde * 1.8f)) * 0.15f + (fibra - 0.5f) * 0.05f - poro * 0.03f;
        }

        // Tajos en media luna sobre un metal liso.
        static float Tajo(float x, float y, out float junta, out float tono)
        {
            var (tx, ty, lejos) = (x + (Nube(x, y, 8, 4, 87) - 0.5f) * 0.02f, y + (Nube(x, y, 8, 4, 88) - 0.5f) * 0.02f, 1f);
            for (var k = 0; k < 22; k++)
            {
                float Al(int n, float a, float b) => Mathf.Lerp(a, b, Azar(new Vector2Int(k, n), 0, 89));
                var q = new Vector2(Cerca(tx - Al(1, 0f, 1f)), Cerca(ty - Al(2, 0f, 1f)));
                var radio = Al(3, 0.06f, 0.24f);
                var abre = Al(4, 0.5f, 1.05f);
                var angulo = Mathf.DeltaAngle(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg, Al(5, 0f, 360f)) * Mathf.Deg2Rad / abre;
                var grueso = 0.011f * Mathf.Max(0f, 1f - angulo * angulo) * (0.5f + radio * 3f);
                var d = Mathf.Abs(q.magnitude - radio) - grueso;
                if (Mathf.Abs(angulo) > 1f)
                    d = Mathf.Max(d, 0f) + (Mathf.Abs(angulo) - 1f) * abre * radio;
                lejos = Mathf.Min(lejos, d);
            }
            var nube = Nube(x, y * 5f, 9, 4, 90);
            junta = Mathf.Min(Mathf.Max(0f, lejos + 0.004f) * 12f, 1f);
            tono = 0.1f + 0.55f * nube + 0.3f * Suave(0.03f, 0f, lejos);
            return Suave(0f, 0.014f, lejos) * 0.07f + Suave(0.03f, 0.012f, lejos) * 0.02f + (nube - 0.5f) * 0.035f;
        }

        // Como Celdas, pero con celdas más largas que altas. La junta es cero en el borde de cada una.
        static void Astillas(float x, float y, int largo, int alto, int semilla, out float junta, out Vector2Int quien, out Vector2 hacia)
        {
            var (px, py) = (x * largo, y * alto);
            var (ix, iy) = (Mathf.FloorToInt(px), Mathf.FloorToInt(py));
            var (cerca, segunda) = (float.MaxValue, float.MaxValue);
            (quien, hacia) = (default, default);
            for (var j = -2; j <= 2; j++)
            for (var i = -2; i <= 2; i++)
            {
                var celda = new Vector2Int(((ix + i) % largo + largo) % largo, ((iy + j) % alto + alto) % alto);
                var d = new Vector2(px - ix - i - 0.05f - 0.9f * Azar(celda, 0, semilla), py - iy - j - 0.05f - 0.9f * Azar(celda, 1, semilla));
                var lejos = d.magnitude;
                if (lejos < cerca)
                    (segunda, cerca, quien, hacia) = (cerca, lejos, celda, d);
                else if (lejos < segunda)
                    segunda = lejos;
            }
            junta = segunda - cerca;
        }

        // --- Lo que llevan dentro ----------------------------------------------------------------------

        static float Cerca(float d) => d - Mathf.Round(d);

        // Una línea de luz por donde la nube cruza su mitad.
        static float Hebra(float x, float y, int n, int capas, int semilla) => 1f - Mathf.Abs(2f * Nube(x, y, n, capas, semilla) - 1f);

        // Dónde asoman las figuras, su tamaño y cuánto se ladean.
        static readonly (float x, float y, float talla, float ladeo)[] Figuras = { (0.2f, 0.3f, 0.125f, 8f), (0.56f, 0.68f, 0.1f, -14f), (0.83f, 0.22f, 0.085f, 16f), (0.06f, 0.78f, 0.075f, -6f) };

        /// <summary>Cuánto humo hay, lo que se enciende al disparar y dónde se ha caído el metal.</summary>
        public static Func<float, float, Color> Dentro(string clave) => (x, y) =>
        {
            var (dx, dy) = (Nube(x, y, 4, 4, 41) - 0.5f, Nube(x, y, 4, 4, 42) - 0.5f);
            var velo = Nube(x + dx * 0.5f, y + dy * 0.35f, 4, 5, 43);
            var hebra = Hebra(x + dy * 0.6f, y + dx * 0.4f, 5, 4, 44);
            var humo = Mathf.Clamp01(velo * 0.55f + Mathf.Pow(hebra, 5f) * 0.5f - 0.1f);
            var ojos = 0f;

            // Una figura de radio uno en cada sitio: lo claro que es cada punto, dónde tapa el humo de detrás y lo que se enciende.
            void Poner(float talla, Func<Vector2, (float cara, float tapa, float ojo)> figura, int cuantas = 4, bool seDeshace = false)
            {
                foreach (var a in Figuras.Take(cuantas))
                {
                    var q = new Vector2(Cerca(x - a.x) + dx * 0.02f, Cerca(y - a.y) + dy * 0.02f) / (a.talla * talla);
                    if (q.magnitude > 2.2f)
                        continue;
                    q = Quaternion.Euler(0f, 0f, -a.ladeo) * q;
                    var (cara, tapa, ojo) = figura(q);
                    var queda = seDeshace ? Mathf.Clamp01(1.25f - Mathf.Max(0f, -q.y - 0.55f) * 1.1f - (1f - velo) * 0.5f) : 1f;
                    humo = Mathf.Lerp(humo, cara * queda + humo * 0.12f, tapa * queda);
                    ojos = Mathf.Max(ojos, ojo);
                }
            }

            switch (clave)
            {
                case "anima":
                    Poner(1f, Alma, seDeshace: true);
                    break;
                case "jade":
                    humo = Mathf.Clamp01(velo * 0.6f + Mathf.Pow(Hebra(x + dy * 0.45f, y + dx * 0.45f, 3, 5, 91), 7f) * 0.6f - 0.12f);
                    ojos = Mathf.Pow(Hebra(x + dx * 0.3f, y + dy * 0.3f, 4, 4, 92), 20f) * 0.8f;
                    break;
                case "obsidiana":
                    var veta = Hebra(x + dx * 0.2f, y * 2f + dy * 0.5f, 3, 4, 93);
                    humo = Mathf.Clamp01(Mathf.Pow(veta, 5f) * 0.8f + velo * 0.28f - 0.05f);
                    ojos = Mathf.Pow(veta, 26f);
                    break;
                case "hielo":
                    Astillas(x + dx * 0.05f, y, 4, 7, 94, out var quiebra, out var trozo, out _);
                    Astillas(x, y + 0.3f, 9, 15, 95, out var fina, out _, out _);
                    humo = Mathf.Clamp01(velo * 0.4f + 0.3f * Azar(trozo, 1, 94) + Suave(0.14f, 0f, quiebra) * 0.5f);
                    ojos = Mathf.Max(Suave(0.05f, 0f, quiebra), Suave(0.05f, 0f, fina) * 0.5f);
                    break;
                case "magma":
                    var hierve = Mathf.Clamp01(Nube(x + dx * 0.7f, y + dy * 0.7f, 3, 5, 96) * 1.25f - 0.14f);
                    humo = Mathf.Pow(hierve, 1.5f);
                    ojos = Suave(0.66f, 0.95f, hierve);
                    break;
                case "dragon":
                    // Fuego: lenguas que corren a lo largo del arma.
                    var lengua = Hebra(x + dx * 0.35f, y * 2f + dy * 0.9f, 3, 5, 103);
                    humo = Mathf.Clamp01(Mathf.Pow(velo, 1.6f) * 0.75f + Mathf.Pow(lengua, 4f) * 0.55f - 0.12f);
                    ojos = Mathf.Pow(lengua, 22f) * Suave(0.25f, 0.6f, velo);
                    break;
                case "galaxia":
                    Poner(1.5f, q =>
                    {
                        var (r, a) = (q.magnitude, Mathf.Atan2(q.y, q.x));
                        var brazo = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * a - Mathf.Log(r + 0.06f) * 4.2f), 2f);
                        var nucleo = Mathf.Exp(-r * r * 26f);
                        return (Mathf.Clamp01(Mathf.Exp(-r * 1.9f) * (0.25f + 1.1f * brazo) + nucleo), Suave(1.5f, 0.4f, r), nucleo);
                    }, 3);
                    Celdas(x, y, 26, 97, out var lucero, out _, out var suyo, out _);
                    ojos = Mathf.Max(ojos, Azar(suyo, 1, 97) > 0.55f ? Mathf.Pow(Mathf.Clamp01(1f - lucero / 0.13f), 1.5f) : 0f);
                    break;
                case "rayo":
                    var (gordo, fino) = (Hebra(x + dx * 0.25f, y + dy * 0.25f, 2, 6, 98), Hebra(x + dy * 0.2f, y + dx * 0.2f, 5, 5, 99));
                    humo = Mathf.Clamp01(velo * 0.3f + Mathf.Pow(gordo, 6f) * 0.55f);
                    ojos = Mathf.Max(Mathf.Pow(gordo, 34f), Mathf.Pow(fino, 30f) * 0.55f);
                    break;
                case "nucleo":
                    var banda = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * (x * 6f + (velo - 0.5f) * 0.7f));
                    humo = Mathf.Clamp01(Mathf.Pow(banda, 2.5f) * 0.75f + velo * 0.25f);
                    ojos = Mathf.Pow(banda, 14f) * (0.4f + 0.6f * velo);
                    break;
                case "huesos":
                    humo = Suave(0.36f, 0.78f, Nube(x + dx * 0.3f, y + dy * 0.3f, 6, 5, 100));
                    Celdas(x, y, 20, 101, out var chispa, out _, out _, out _);
                    ojos = Mathf.Pow(Mathf.Clamp01(1f - chispa / 0.24f), 1.6f) * humo;
                    break;
                case "vacio":
                    humo *= 0.6f;
                    Poner(1.6f, q =>
                    {
                        var (r, a) = (q.magnitude, Mathf.Atan2(q.y, q.x));
                        var brazo = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(3f * a + Mathf.Log(r + 0.05f) * 6f), 1.5f);
                        var aro = Mathf.Exp(-Mathf.Pow((r - 0.4f) / 0.035f, 2f));
                        return (Mathf.Clamp01(brazo * Suave(0.3f, 0.5f, r) * Suave(1.3f, 0.5f, r) * 0.55f + aro * 0.45f), Suave(1.4f, 0.9f, r), aro);
                    }, 2);
                    break;
                case "eclipse":
                    Poner(1.9f, q =>
                    {
                        var r = q.magnitude;
                        var rayo = 0.75f + 0.5f * (Nube(Mathf.Atan2(q.y, q.x) / (2f * Mathf.PI), 0.3f, 9, 3, 102) - 0.3f);
                        var canto = Mathf.Exp(-Mathf.Pow((r - 0.57f) / 0.05f, 2f));
                        return (r < 0.55f ? 0f : Mathf.Clamp01(Mathf.Exp(-(r - 0.55f) * 3f) * rayo * 0.7f + canto * 0.25f), Suave(1.5f, 0.7f, r), canto * (0.2f + 0.8f * Suave(-0.3f, 0.5f, q.y)));
                    }, 1);
                    break;
            }
            return Con(new Color(humo, ojos, Suave(0.56f, 0.7f, Nube(x, y, 3, 4, clave == "anima" ? 45 : 110 + clave.Length * 7 + clave[0]))), 1f);
        };

        // Una calavera de frente.
        static (float cara, float tapa, float ojo) Alma(Vector2 q)
        {
            static float Elipse(Vector2 p, float cx, float cy, float rx, float ry) => 1f - new Vector2((p.x - cx) / rx, (p.y - cy) / ry).magnitude;
            var d = new Vector2(Mathf.Abs(q.x), q.y);
            var hueso = Mathf.Max(Elipse(d, 0f, 0.3f, 0.8f, 0.78f), Elipse(d, 0.26f, -0.22f, 0.42f, 0.34f), Elipse(d, 0f, -0.62f, 0.4f, 0.42f));
            var tapa = Suave(-0.06f, 0.1f, hueso);
            // Los ojos caen hacia la nariz: así mira con rabia.
            var e = Quaternion.Euler(0f, 0f, -20f) * new Vector2(d.x - 0.34f, d.y + 0.03f);
            var cuenca = Suave(-0.1f, 0.22f, Elipse(e, 0f, 0f, 0.3f, 0.22f));
            var nariz = Suave(0f, 0.06f, 0.11f - d.x - Mathf.Max(0f, d.y + 0.38f) * 0.6f) * Suave(-0.52f, -0.44f, d.y) * Suave(-0.2f, -0.28f, d.y);
            var boca = Suave(0.045f, 0.015f, Mathf.Abs(d.y + 0.76f + d.x * d.x * 0.3f)) * Suave(0.4f, 0.3f, d.x);
            var dientes = Suave(0.3f, 0.48f, Mathf.Abs(Mathf.Repeat(d.x / 0.105f, 1f) - 0.5f)) * Suave(0.17f, 0.12f, Mathf.Abs(d.y + 0.76f)) * Suave(0.38f, 0.3f, d.x);
            var sien = Suave(0.1f, -0.1f, Elipse(d, 0.74f, 0f, 0.22f, 0.3f));
            var luz = (0.5f + 0.5f * Suave(0f, 0.55f, hueso)) * (0.72f + 0.28f * Suave(-0.2f, 0.7f, d.y)) * Mathf.Lerp(0.55f, 1f, sien);
            var cara = tapa * luz * (1f - 0.97f * cuenca) * (1f - 0.9f * nariz) * (1f - 0.85f * boca) * (1f - 0.55f * dientes);
            return (cara, tapa, Mathf.Pow(Mathf.Clamp01(1f - new Vector2(d.x - 0.33f, d.y + 0.05f).magnitude / 0.2f), 2f));
        }

        /// <summary>Cómo queda en los botones de los menús, con la luz en la cuarta cifra.</summary>
        public static Func<float, float, Color> Muestra(Material m, string corte, string clave)
        {
            var (metal, dentro) = (Metal(corte), Dentro(clave));
            var (grieta, hueco) = (m.GetFloat("_Grieta"), m.GetFloat("_Hueco"));
            var (oscuro, honda, viva, ojos) = (m.GetColor("_Oscuro"), m.GetColor("_Honda"), m.GetColor("_Viva"), m.GetColor("_Ojos"));
            return (x, y) =>
            {
                var (a, h) = (metal(x, y), dentro(x, y));
                var abierta = Mathf.Clamp01((grieta + h.b * hueco - a.b) / 0.07f);
                var placa = oscuro * (0.7f + 1.3f * a.a + 2.2f * Mathf.Max(0f, a.g - 0.5f) + 1.2f * Mathf.Max(0f, a.r - 0.5f));
                var luz = Color.Lerp(honda, viva, h.r * h.r) * (h.r * 1.5f + 0.1f) + ojos * h.g;
                return Con(Color.Lerp(placa, luz, abierta), abierta);
            };
        }
    }
}
