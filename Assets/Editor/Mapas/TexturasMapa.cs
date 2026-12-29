using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Prepara las imágenes de los mapas. Las de piedra, suelo y corteza son fotos de dominio público a las que se les deja
    /// pintado el relieve, para que el teléfono no tenga que calcularlo. El musgo, las hojas, el cielo y el fuego se dibujan aquí.
    /// </summary>
    public static class TexturasMapa
    {
        public const string Destino = "Assets/Modelos/Mapas/";
        /// <summary>Las fotos originales. Solo hacen falta para volver a prepararlas; no van en el juego.</summary>
        const string Originales = "PruebasPC/";
        public const string CieloDelPuerto = "cielo_puerto.jpg";
        public const string CieloDelDesierto = "cielo_desierto.jpg";

        // --- Hojas: dónde está cada dibujo dentro de la imagen, de 0 a 1 ---------
        public static readonly Rect Copa = new(0f, 0.5f, 0.25f, 0.5f);
        public static readonly Rect Arbusto = new(0.25f, 0.5f, 0.25f, 0.5f);
        public static readonly Rect Helecho = new(0.5f, 0.5f, 0.125f, 0.5f);
        public static readonly Rect Platano = new(0.625f, 0.5f, 0.125f, 0.5f);
        public static readonly Rect Liana = new(0.75f, 0.5f, 0.125f, 0.5f);
        public static readonly Rect Raices = new(0.875f, 0.5f, 0.125f, 0.5f);
        public static readonly Rect Hierba = new(0f, 0f, 0.25f, 0.5f);
        public static readonly Rect Copa2 = new(0.25f, 0f, 0.25f, 0.5f);
        public static readonly Rect Selva = new(0.5f, 0f, 0.5f, 0.5f);

        [MenuItem("LightWars/Mapas/Texturas del templo")]
        public static void Templo()
        {
            Directory.CreateDirectory(Destino);
            Foto("texturas-templo/japanese_stone_wall", "muro", 1.05f, new Vector3(0.25f, 0.62f, 0.74f), new Color(1.02f, 1f, 0.93f));
            Foto("texturas-templo/sandstone_blocks_05", "arenisca", 0.95f, new Vector3(0.25f, 0.62f, 0.74f), new Color(1f, 0.97f, 0.88f));
            Foto("texturas-templo/stone_tiles_02", "losa", 1.15f, new Vector3(0.45f, 0.25f, 0.86f), new Color(1.05f, 1.01f, 0.92f));
            Foto("texturas-templo/mossy_rock", "roca", 1.1f, new Vector3(0.3f, 0.5f, 0.8f), new Color(1f, 1.02f, 0.95f));
            Foto("texturas-templo/brown_mud_leaves_01", "suelo", 1.1f, new Vector3(0.45f, 0.25f, 0.86f), new Color(0.98f, 1.02f, 0.9f));
            Foto("texturas-templo/tree_bark_03", "corteza", 1.0f, new Vector3(0.6f, 0.2f, 0.77f), new Color(1f, 1f, 0.95f));
            AssetDatabase.Refresh();
            foreach (var nombre in new[] { "muro", "arenisca", "losa", "roca", "suelo", "corteza" })
            {
                Ajustar(nombre + ".jpg", 1024, true, false);
                AjustarRelieve(nombre);
            }
            Dibujos();
        }

        [MenuItem("LightWars/Mapas/Texturas del puerto")]
        public static void Puerto()
        {
            Foto("texturas-puerto/asphalt_02", "asfalto", 2f, new Vector3(0.45f, 0.25f, 0.86f), new Color(0.96f, 1f, 1.06f));
            Foto("texturas-puerto/concrete_wall_003", "hormigon", 0.62f, new Vector3(0.25f, 0.62f, 0.74f), new Color(0.8f, 0.93f, 1.16f));
            Foto("texturas-puerto/corrugated_iron_02", "chapa", 3.4f, new Vector3(0.62f, 0.3f, 0.72f), new Color(1.02f, 0.98f, 1f));
            Foto("texturas-puerto/rust_coarse_01", "oxido", 1.2f, new Vector3(0.25f, 0.62f, 0.74f), Color.white);
            Foto("texturas-puerto/factory_brick", "ladrillo", 1.05f, new Vector3(0.25f, 0.62f, 0.74f), new Color(1f, 0.97f, 0.95f));
            Foto("texturas-puerto/weathered_planks", "tablas", 2.6f, new Vector3(0.45f, 0.5f, 0.74f), new Color(1.14f, 1f, 0.8f));
            Pintura();
            CieloDeNoche();
            AssetDatabase.Refresh();
            foreach (var nombre in new[] { "asfalto", "hormigon", "chapa", "oxido", "ladrillo", "tablas", "pintura" })
                Ajustar(nombre + ".jpg", nombre is "oxido" or "pintura" ? 512 : 1024, true, false);
            foreach (var nombre in new[] { "asfalto", "hormigon", "chapa", "ladrillo", "tablas" })
                AjustarRelieve(nombre);
            Ajustar(CieloDelPuerto, 4096, true, false);
        }

        [MenuItem("LightWars/Mapas/Texturas del desierto")]
        public static void Desierto()
        {
            Foto("texturas-desierto/sand_01", "arena", 1.2f, new Vector3(0.35f, 0.3f, 0.88f), new Color(1.16f, 0.91f, 0.74f), 0.55f);
            Foto("texturas-desierto/rough_plasterbrick_05", "adobe", 1.45f, new Vector3(0.25f, 0.62f, 0.74f), new Color(1.16f, 0.95f, 0.7f));
            Foto("texturas-desierto/white_rough_plaster", "cal", 1.1f, new Vector3(0.25f, 0.62f, 0.74f), new Color(1.04f, 0.99f, 0.9f));
            CieloDeArena();
            AssetDatabase.Refresh();
            foreach (var nombre in new[] { "arena", "adobe", "cal" })
            {
                Ajustar(nombre + ".jpg", 1024, true, false);
                AjustarRelieve(nombre);
            }
            Ajustar(CieloDelDesierto, 4096, true, false);
        }

        /// <summary>Las que se pintan aquí, sin partir de ninguna foto.</summary>
        public static void Dibujos()
        {
            Musgo();
            Hojas();
            Cielo();
            Fuego();
            AssetDatabase.Refresh();
            Ajustar("musgo.jpg", 1024, true, false);
            Ajustar("hojas.png", 2048, false, true);
            Ajustar("cielo.jpg", 4096, true, false);
            Ajustar("fuego.png", 256, false, true);
        }

        public static void Ajustar(string archivo, int maximo, bool repetir, bool transparente)
        {
            var importador = (TextureImporter)AssetImporter.GetAtPath(Destino + archivo);
            importador.textureType = TextureImporterType.Default;
            importador.alphaIsTransparency = transparente;
            importador.alphaSource = transparente ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importador.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            // El cielo nunca se ve más pequeño que su foto.
            importador.mipmapEnabled = !archivo.StartsWith("cielo");
            // Al alejarse, las hojas conservan su bulto en vez de deshacerse.
            importador.mipMapsPreserveCoverage = transparente;
            importador.alphaTestReferenceValue = 0.45f;
            importador.anisoLevel = 2;
            importador.maxTextureSize = maximo;
            importador.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = maximo,
                // Con más calidad no se nota la diferencia, y la app deja de caber en GitHub.
                format = transparente ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8
            });
            importador.SaveAndReimport();
        }

        // --- Fotos ----------------------------------------------------------------

        /// <param name="hondo">Cuánto se marcan los relieves, de 0 a 1.</param>
        static void Foto(string origen, string destino, float brillo, Vector3 luz, Color tinte, float hondo = 1f)
        {
            var (color, ancho, alto) = Leer(origen + "_diff_1k.jpg");
            var (hueco, _, _) = Leer(origen + "_ao_1k.jpg");
            var (relieve, _, _) = Leer(origen + "_nor_gl_1k.jpg");
            luz.Normalize();
            var salida = new Color[color.Length];
            Parallel.For(0, color.Length, i =>
            {
                var n = new Vector3(relieve[i].r * 2f - 1f, relieve[i].g * 2f - 1f, relieve[i].b * 2f - 1f).normalized;
                // La luz que cae de lado marca cada grieta; de frente queda igual que en la foto.
                var claro = Mathf.Max(0f, Vector3.Dot(n, luz)) / luz.z;
                var tono = Mathf.Lerp(1f, claro, 0.75f * hondo) * Mathf.Lerp(1f, hueco[i].r, 0.9f * hondo) * brillo;
                var c = color[i].linear * tono;
                salida[i] = new Color(c.r * tinte.r, c.g * tinte.g, c.b * tinte.b).gamma;
            });
            Guardar(destino + ".jpg", salida, ancho, alto);
            Relieve(origen, destino);
        }

        /// <summary>El relieve de una textura, a la mitad de su tamaño. En el azul va cuánto brilla: más en lo alto y liso que en las grietas.</summary>
        static void Relieve(string origen, string destino)
        {
            var (hueco, ancho, alto) = Leer(origen + "_ao_1k.jpg");
            var (relieve, _, _) = Leer(origen + "_nor_gl_1k.jpg");
            var (w, h) = (ancho / 2, alto / 2);
            var salida = new Color[w * h];
            for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var (n, liso) = (Color.clear, 0f);
                for (var k = 0; k < 4; k++)
                {
                    var i = (y * 2 + k / 2) * ancho + x * 2 + k % 2;
                    n += relieve[i] / 4f;
                    liso += hueco[i].r * relieve[i].b / 4f;
                }
                salida[y * w + x] = new Color(n.r, n.g, Mathf.Clamp01(liso * liso * 1.15f));
            }
            // De media tiene que mirar de frente: si no, la pared entera se vería torcida.
            var (torcidoX, torcidoY) = (salida.Average(c => c.r) - 0.5f, salida.Average(c => c.g) - 0.5f);
            for (var i = 0; i < salida.Length; i++)
                (salida[i].r, salida[i].g) = (Mathf.Clamp01(salida[i].r - torcidoX), Mathf.Clamp01(salida[i].g - torcidoY));
            Guardar(destino + "_relieve.jpg", salida, w, h);
        }

        static void AjustarRelieve(string nombre)
        {
            Ajustar(nombre + "_relieve.jpg", 512, true, false);
            var importador = (TextureImporter)AssetImporter.GetAtPath(Destino + nombre + "_relieve.jpg");
            importador.sRGBTexture = false;
            importador.SaveAndReimport();
        }

        /// <summary>Solo los relieves, sin volver a hacer las demás texturas.</summary>
        [MenuItem("LightWars/Mapas/Relieves")]
        public static void Relieves()
        {
            var todos = new[]
            {
                ("texturas-templo/japanese_stone_wall", "muro"), ("texturas-templo/sandstone_blocks_05", "arenisca"), ("texturas-templo/stone_tiles_02", "losa"),
                ("texturas-templo/mossy_rock", "roca"), ("texturas-templo/brown_mud_leaves_01", "suelo"), ("texturas-templo/tree_bark_03", "corteza"),
                ("texturas-puerto/asphalt_02", "asfalto"), ("texturas-puerto/concrete_wall_003", "hormigon"), ("texturas-puerto/corrugated_iron_02", "chapa"),
                ("texturas-puerto/factory_brick", "ladrillo"), ("texturas-puerto/weathered_planks", "tablas"),
                ("texturas-desierto/sand_01", "arena"), ("texturas-desierto/rough_plasterbrick_05", "adobe"), ("texturas-desierto/white_rough_plaster", "cal")
            };
            foreach (var (origen, destino) in todos)
                Relieve(origen, destino);
            AssetDatabase.Refresh();
            foreach (var (_, destino) in todos)
                AjustarRelieve(destino);
        }

        /// <summary>Los tres mapas desde cero, con sus fotos.</summary>
        public static void TodosLosMapas()
        {
            Relieves();
            var cuales = (Environment.GetEnvironmentVariable("MAPAS") ?? "templo,puerto,desierto").Split(',');
            if (cuales.Contains("templo"))
                EditorTools.Templo.ConstruirYFotos();
            if (cuales.Contains("puerto"))
                EditorTools.Puerto.ConstruirYFotos();
            if (cuales.Contains("desierto"))
                EditorTools.Desierto.ConstruirYFotos();
        }

        static (Color[], int, int) Leer(string archivo)
        {
            var imagen = new Texture2D(2, 2, TextureFormat.RGB24, false);
            imagen.LoadImage(File.ReadAllBytes(Originales + archivo));
            var datos = (imagen.GetPixels(), imagen.width, imagen.height);
            Object.DestroyImmediate(imagen);
            return datos;
        }

        static void Guardar(string archivo, Color[] pixeles, int ancho, int alto)
        {
            var conAlfa = archivo.EndsWith(".png");
            var imagen = new Texture2D(ancho, alto, conAlfa ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            imagen.SetPixels(pixeles);
            File.WriteAllBytes(Destino + archivo, conAlfa ? imagen.EncodeToPNG() : imagen.EncodeToJPG(92));
            Object.DestroyImmediate(imagen);
        }

        // --- Ruido ----------------------------------------------------------------

        static float Azar(int x, int y, int semilla)
        {
            unchecked
            {
                var n = (uint)(x * 374761393 + y * 668265263 + semilla * 1274126177);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        // Ruido que se repite cada "periodo", para que la imagen encaje consigo misma.
        static float Ruido(float x, float y, int periodo, int semilla)
        {
            var (i, j) = (Mathf.FloorToInt(x), Mathf.FloorToInt(y));
            var (u, v) = (x - i, y - j);
            (u, v) = (u * u * (3f - 2f * u), v * v * (3f - 2f * v));
            float En(int a, int b) => Azar((i + a) % periodo, (j + b) % periodo, semilla);
            return Mathf.Lerp(Mathf.Lerp(En(0, 0), En(1, 0), u), Mathf.Lerp(En(0, 1), En(1, 1), u), v);
        }

        static float Nubes(float u, float v, int periodo, int semilla, int capas)
        {
            var (suma, peso, total) = (0f, 1f, 0f);
            for (var i = 0; i < capas; i++, peso *= 0.55f, periodo *= 2)
            {
                suma += Ruido(u * periodo, v * periodo, periodo, semilla + i) * peso;
                total += peso;
            }
            return suma / total;
        }

        // --- Musgo ----------------------------------------------------------------

        static void Musgo()
        {
            const int lado = 512;
            var pixeles = new Color[lado * lado];
            float Bulto(float u, float v)
            {
                u -= Mathf.Floor(u);
                v -= Mathf.Floor(v);
                return Nubes(u, v, 9, 3, 3) * 0.55f + Nubes(u, v, 60, 17, 2) * 0.3f + Ruido(u * 190, v * 190, 190, 41) * 0.15f;
            }
            Parallel.For(0, lado, y =>
            {
                for (var x = 0; x < lado; x++)
                {
                    var (u, v) = (x / (float)lado, y / (float)lado);
                    const float e = 1.5f / lado;
                    var h = Bulto(u, v);
                    var luz = 1f + (Bulto(u + e, v + e) - Bulto(u - e, v - e)) * -4.5f;
                    var c = Color.Lerp(new Color(0.04f, 0.065f, 0.018f), new Color(0.175f, 0.225f, 0.06f), Mathf.InverseLerp(0.32f, 0.72f, h));
                    // Manchas secas y otras más frescas.
                    c = Color.Lerp(c, new Color(0.2f, 0.17f, 0.07f), Mathf.InverseLerp(0.56f, 0.8f, Nubes(u, v, 5, 77, 4)) * 0.55f);
                    c = Color.Lerp(c, new Color(0.09f, 0.19f, 0.045f), Mathf.InverseLerp(0.55f, 0.75f, Nubes(u, v, 7, 99, 3)) * 0.6f);
                    pixeles[y * lado + x] = (c * Mathf.Clamp(luz, 0.45f, 1.7f)).gamma;
                }
            });
            Guardar("musgo.jpg", pixeles, lado, lado);
        }

        // --- Hojas ----------------------------------------------------------------

        sealed class Lienzo
        {
            public const int Detalle = 2;
            public readonly int ancho, alto;
            public readonly Color[] puntos;

            public Lienzo(int ancho, int alto) =>
                (this.ancho, this.alto, puntos) = (ancho * Detalle, alto * Detalle, new Color[ancho * alto * Detalle * Detalle]);

            public void Poner(float x, float y, Color c)
            {
                var (i, j) = ((int)(x * Detalle), (int)(y * Detalle));
                if (i < 0 || j < 0 || i >= ancho || j >= alto)
                    return;
                c.a = 1f;
                puntos[j * ancho + i] = c;
            }

            /// <summary>Copia el dibujo, reducido, a su sitio de la imagen final.</summary>
            public void Pegar(Color[] destino, int anchoDestino, int enX, int enY)
            {
                var (w, h) = (ancho / Detalle, alto / Detalle);
                for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var (suma, a) = (Color.clear, 0f);
                    for (var j = 0; j < Detalle; j++)
                    for (var i = 0; i < Detalle; i++)
                    {
                        var c = puntos[(y * Detalle + j) * ancho + x * Detalle + i];
                        suma += c * c.a;
                        a += c.a;
                    }
                    if (a <= 0f)
                        continue;
                    suma /= a;
                    suma = suma.gamma;
                    suma.a = a / (Detalle * Detalle);
                    destino[(enY + y) * anchoDestino + enX + x] = suma;
                }
            }
        }

        /// <summary>Una hoja con su nervio: sale de un punto, se curva y se afina en la punta.</summary>
        static void Hoja(Lienzo lienzo, Vector2 desde, float angulo, float largo, float ancho, float curva, Color color, float nervios,
            float picuda = 0.75f, float dientes = 0f)
        {
            var pasos = Mathf.CeilToInt(largo * 2.6f);
            var p = desde;
            var luzArriba = new Vector2(0.35f, 0.94f);
            for (var i = 0; i < pasos; i++)
            {
                var t = i / (float)pasos;
                var a = (angulo + curva * t) * Mathf.Deg2Rad;
                var (eje, lado) = (new Vector2(Mathf.Cos(a), Mathf.Sin(a)), new Vector2(-Mathf.Sin(a), Mathf.Cos(a)));
                p += eje * (largo / pasos);
                var medio = ancho * 0.5f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Min(t + 0.02f, 1f), picuda)), 0.8f);
                if (dientes > 0f)
                    medio *= 1f - dientes * Mathf.Repeat(t * largo * 0.11f, 1f);
                var cruces = Mathf.CeilToInt(medio * 2.6f) + 1;
                for (var k = -cruces; k <= cruces; k++)
                {
                    var s = k / (float)cruces;
                    // Cada mitad de la hoja mira hacia un lado y recibe distinta luz.
                    var haciaLuz = 0.86f + 0.3f * Vector2.Dot(lado * Mathf.Sign(s), luzArriba);
                    var nervio = nervios > 0f ? 0.93f + 0.07f * Mathf.Sin((t * nervios - Mathf.Abs(s) * 1.4f) * Mathf.PI * 2f) : 1f;
                    var tono = haciaLuz * nervio * (0.84f + 0.24f * t) * (1f - 0.16f * s * s);
                    if (Mathf.Abs(s) * medio < 0.6f + ancho * 0.012f)
                        tono *= 1.25f;
                    lienzo.Poner(p.x + lado.x * medio * s, p.y + lado.y * medio * s, color * tono);
                }
            }
        }

        static void Tallo(Lienzo lienzo, Vector2 desde, Vector2 hasta, float combado, float grosor, Color color)
        {
            var pasos = Mathf.CeilToInt((hasta - desde).magnitude * 2.5f) + 1;
            var lado = new Vector2(-(hasta - desde).y, (hasta - desde).x).normalized;
            for (var i = 0; i <= pasos; i++)
            {
                var t = i / (float)pasos;
                var p = Vector2.Lerp(desde, hasta, t) + lado * (Mathf.Sin(t * Mathf.PI) * combado);
                var g = grosor * (1f - 0.5f * t);
                for (var s = -g; s <= g; s += 0.4f)
                    lienzo.Poner(p.x + lado.x * s, p.y + lado.y * s, color * (0.8f + 0.35f * s / g));
            }
        }

        static void Hojas()
        {
            const int ancho = 2048;
            const int alto = 1024;
            var final = new Color[ancho * alto];
            var azar = new System.Random(7);
            float A(float min, float max) => min + (float)azar.NextDouble() * (max - min);
            Color Verde(float claro) => Color.Lerp(new Color(0.014f, 0.042f, 0.014f), new Color(0.125f, 0.25f, 0.05f), claro)
                * A(0.8f, 1.15f) + new Color(A(0f, 0.035f), A(0f, 0.02f), 0f) * claro;

            // Copas de árbol: racimos de hojas, las de atrás más oscuras.
            foreach (var (x, y, semilla) in new[] { (0, 512, 1), (512, 0, 2) })
            {
                var copa = new Lienzo(512, 512);
                for (var capa = 0; capa < 5; capa++)
                for (var i = 0; i < 120; i++)
                {
                    var (r, g) = (Mathf.Sqrt(A(0f, 1f)) * (215f - capa * 8f), A(0f, 360f));
                    var borde = 0.82f + 0.18f * Mathf.Sin(g * Mathf.Deg2Rad * 5f + semilla * 2f) * Mathf.Cos(g * Mathf.Deg2Rad * 3f);
                    var lugar = new Vector2(256f, 256f) + new Vector2(Mathf.Cos(g * Mathf.Deg2Rad), Mathf.Sin(g * Mathf.Deg2Rad)) * r * borde;
                    Hoja(copa, lugar, A(0f, 360f), A(26f, 44f), A(11f, 17f), A(-40f, 40f), Verde(capa / 4f * (0.6f + 0.4f * lugar.y / 512f)), 5f);
                }
                copa.Pegar(final, ancho, x, y);
            }

            // Arbusto de hojas grandes que salen del centro.
            var arbusto = new Lienzo(512, 512);
            for (var capa = 0; capa < 4; capa++)
            for (var i = 0; i < 15 - capa * 2; i++)
            {
                var g = A(8f, 172f);
                var largo = A(170f, 270f) * (1f - capa * 0.13f);
                var inicio = new Vector2(256f + A(-26f, 26f), 6f);
                Tallo(arbusto, inicio, inicio + new Vector2(Mathf.Cos(g * Mathf.Deg2Rad), Mathf.Sin(g * Mathf.Deg2Rad)) * largo * 0.4f, 0f, 2.6f, Verde(0.3f));
                Hoja(arbusto, inicio + new Vector2(Mathf.Cos(g * Mathf.Deg2Rad), Mathf.Sin(g * Mathf.Deg2Rad)) * largo * 0.32f, g, largo * 0.72f,
                    A(52f, 78f), g > 90f ? A(10f, 45f) : A(-45f, -10f), Verde(0.25f + capa * 0.24f), 12f, 0.7f);
            }
            arbusto.Pegar(final, ancho, 512, 512);

            // Una fronda de helecho, de abajo arriba.
            var helecho = new Lienzo(256, 512);
            Tallo(helecho, new Vector2(128f, 2f), new Vector2(128f, 500f), 6f, 3.4f, new Color(0.12f, 0.1f, 0.03f));
            for (var i = 0; i < 44; i++)
            {
                var t = i / 43f;
                var largo = 118f * Mathf.Sin(Mathf.PI * Mathf.Pow(0.12f + 0.86f * t, 0.75f)) + 6f;
                foreach (var lado in new[] { -1f, 1f })
                    Hoja(helecho, new Vector2(128f - Mathf.Sin(t * Mathf.PI) * 6f, 24f + t * 470f), 90f - lado * (72f - 30f * t), largo, 15f,
                        lado * 16f, Verde(0.5f + 0.4f * t), 0f, 0.5f, 0.45f);
            }
            helecho.Pegar(final, ancho, 1024, 512);

            // Hoja de plátano, rasgada por el viento.
            var platano = new Lienzo(256, 512);
            Hoja(platano, new Vector2(128f, 40f), 90f, 465f, 205f, 0f, new Color(0.13f, 0.24f, 0.045f), 34f, 0.8f);
            for (var i = 0; i < 15; i++)
            {
                var (lado, y) = (i % 2 == 0 ? -1f : 1f, A(90f, 440f));
                for (var s = 22f; s < 125f; s += 0.3f)
                for (var g = 0f; g < 1f + (s - 22f) * 0.045f; g += 0.4f)
                {
                    var (px, py) = ((int)((128f + lado * s) * Lienzo.Detalle), (int)((y + s * 0.32f + g) * Lienzo.Detalle));
                    if (px >= 0 && px < platano.ancho && py >= 0 && py < platano.alto)
                        platano.puntos[py * platano.ancho + px] = Color.clear;
                }
            }
            Tallo(platano, new Vector2(128f, 0f), new Vector2(128f, 490f), 0f, 5f, new Color(0.3f, 0.36f, 0.1f));
            platano.Pegar(final, ancho, 1280, 512);

            // Lianas con hojas que cuelgan.
            var liana = new Lienzo(256, 512);
            for (var i = 0; i < 9; i++)
            {
                var (x, largo) = (18f + i * 27f + A(-6f, 6f), A(260f, 505f));
                Tallo(liana, new Vector2(x, 511f), new Vector2(x + A(-14f, 14f), 511f - largo), A(-8f, 8f), 1.6f, new Color(0.07f, 0.055f, 0.025f));
                for (var y = 4f; y < largo; y += A(7f, 13f))
                    Hoja(liana, new Vector2(x + A(-4f, 4f), 511f - y), A(200f, 340f), A(17f, 28f), A(11f, 16f), A(-30f, 30f), Verde(A(0.25f, 0.95f)), 4f);
            }
            liana.Pegar(final, ancho, 1536, 512);

            // Raíces finas que cuelgan del techo.
            var raices = new Lienzo(256, 512);
            for (var i = 0; i < 26; i++)
            {
                var (x, largo) = (A(8f, 248f), A(150f, 505f));
                Tallo(raices, new Vector2(x, 511f), new Vector2(x + A(-22f, 22f), 511f - largo), A(-14f, 14f), A(1.2f, 3f), new Color(0.085f, 0.07f, 0.045f) * A(0.5f, 1.2f));
            }
            raices.Pegar(final, ancho, 1792, 512);

            // Mata de hierba.
            var hierba = new Lienzo(512, 512);
            for (var i = 0; i < 150; i++)
            {
                var x = A(40f, 472f);
                var g = 90f + (256f - x) * 0.13f + A(-20f, 20f);
                Hoja(hierba, new Vector2(x, 2f), g, A(130f, 420f) * (1f - Mathf.Abs(x - 256f) / 420f), A(8f, 15f), A(-45f, 45f), Verde(i / 150f), 0f, 0.45f);
            }
            hierba.Pegar(final, ancho, 0, 0);

            // La selva de fondo, que se repite a lo ancho: troncos, copas y hojas grandes entre sombras.
            var selva = new Lienzo(1024, 512);
            for (var i = 0; i < 16; i++)
            {
                var x = A(20f, 1004f);
                Tallo(selva, new Vector2(x, 0f), new Vector2(x + A(-40f, 40f), 470f), A(-20f, 20f), A(5f, 13f), new Color(0.05f, 0.042f, 0.028f) * A(0.6f, 1.6f));
            }
            for (var capa = 0; capa < 4; capa++)
            for (var i = 0; i < 520; i++)
            {
                var x = A(0f, 1024f);
                var techo = 390f + 70f * Mathf.Sin(x / 1024f * Mathf.PI * 6f) + 34f * Mathf.Sin(x / 1024f * Mathf.PI * 14f + 1f);
                var y = capa < 2 ? A(200f, techo) : A(0f, 1f) < 0.55f ? A(0f, 170f) : A(240f, techo);
                var claro = capa / 3f * (0.3f + 0.7f * y / 480f);
                foreach (var vuelta in new[] { 0f, x < 60f ? 1024f : x > 964f ? -1024f : 5000f })
                    Hoja(selva, new Vector2(x + vuelta, y), y < 170f ? A(30f, 150f) : A(0f, 360f), A(34f, 74f), A(13f, 25f), 12f, Verde(claro * 0.8f), 6f);
            }
            selva.Pegar(final, ancho, 1024, 0);

            Guardar("hojas.png", final, ancho, alto);
        }

        // --- Cielo ----------------------------------------------------------------

        // Vuelta completa al horizonte, con el sol en el centro. Las nubes se pintan en un techo plano: cerca del horizonte se
        // ven más juntas y pequeñas, como las de verdad.
        static void Cielo()
        {
            const int ancho = 4096;
            const int alto = 1024;
            var pixeles = new Color[ancho * alto];
            var bruma = new Color(0.8f, 0.79f, 0.68f);
            var naranja = new Color(1f, 0.86f, 0.6f);
            var alSol = new Vector3(0f, 0.677f, 0.736f);

            float Masa(Vector2 p)
            {
                var corrido = new Vector2(Escultor.Ruido(new Vector3(p.x * 1.7f, p.y * 1.7f, 31f)), Escultor.Ruido(new Vector3(p.x * 1.7f, p.y * 1.7f, 57f))) * 0.5f;
                var (suma, fuerza, q) = (0f, 0.5f, p * 2.3f + corrido);
                for (var k = 0; k < 6; k++, fuerza *= 0.52f, q *= 2.13f)
                    suma += Escultor.Ruido(new Vector3(q.x, q.y, 5f + k * 9f)) * fuerza;
                return suma;
            }

            Parallel.For(0, alto, y =>
            {
                for (var x = 0; x < ancho; x++)
                {
                    var (u, v) = (x / (float)ancho, y / (float)alto);
                    var (g, h) = ((u - 0.5f) * Mathf.PI * 2f, v * Mathf.PI / 2f);
                    var d = new Vector3(Mathf.Sin(g) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(g) * Mathf.Cos(h));
                    var cerca = Vector3.Dot(d, alSol);
                    var haciaSol = Mathf.Pow(Mathf.Clamp01(cerca * 0.5f + 0.5f), 3f);
                    var c = Color.Lerp(Color.Lerp(new Color(0.84f, 0.88f, 0.84f), naranja, haciaSol), new Color(0.45f, 0.7f, 0.83f), Mathf.SmoothStep(0f, 1f, d.y * 1.7f));
                    c = Color.Lerp(c, new Color(0.17f, 0.42f, 0.67f), Mathf.SmoothStep(0f, 1f, d.y * 1.3f - 0.3f));
                    var angulo = Mathf.Acos(Mathf.Clamp(cerca, -1f, 1f));

                    var p = new Vector2(d.x, d.z) / (d.y + 0.1f) * 0.85f;
                    var masa = Masa(p);
                    var hay = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.49f, 0.6f, masa)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.2f, d.y))
                        * Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.05f, 0.4f, angulo));
                    if (hay > 0f)
                    {
                        // Más oscura por donde hay más nube entre ella y el sol.
                        var tapa = Mathf.Clamp01((Masa(p + new Vector2(0f, 0.09f)) - masa) * 5f + 0.35f + Mathf.InverseLerp(0.56f, 0.78f, masa) * 0.45f);
                        var blanca = Color.Lerp(new Color(1f, 0.98f, 0.94f), new Color(1.12f, 1f, 0.82f), haciaSol);
                        c = Color.Lerp(c, Color.Lerp(blanca, new Color(0.6f, 0.67f, 0.74f), tapa), hay * 0.92f);
                    }
                    c += new Color(1f, 0.82f, 0.55f) * (Mathf.Exp(-angulo * 3.5f) * 0.4f + Mathf.Exp(-angulo * 24f) * 1.1f);

                    // Cuatro filas de montañas; cuanto más lejos, más claras.
                    for (var capa = 0; capa < 4; capa++)
                    {
                        var cima = 0.245f - capa * 0.047f + (Nubes(u, 0.37f + capa * 0.1f, 4 + capa * 3, 20 + capa * 9, 6) - 0.5f) * (0.26f - capa * 0.03f);
                        if (v > cima)
                            continue;
                        var lejos = 1f - capa / 4f;
                        var monte = Color.Lerp(new Color(0.13f, 0.24f, 0.17f), Color.Lerp(new Color(0.6f, 0.72f, 0.74f), naranja * 0.9f, haciaSol * 0.7f), 0.24f + lejos * 0.5f);
                        // La bruma se junta al pie de cada una.
                        monte = Color.Lerp(monte, Color.Lerp(bruma, naranja, haciaSol) * 0.95f, Mathf.Clamp01((cima - v) * (3f + capa)));
                        c = Color.Lerp(monte, c, Mathf.Clamp01(1f - (cima - v) * alto));
                    }
                    pixeles[y * ancho + x] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                }
            });
            Guardar("cielo.jpg", pixeles, ancho, alto);
        }

        // Tarde despejada, con nubes largas y muy finas y tres filas de dunas en el horizonte.
        static void CieloDeArena()
        {
            const int ancho = 4096;
            const int alto = 1024;
            var pixeles = new Color[ancho * alto];
            var alSol = new Vector3(0f, 0.62f, 0.785f);
            var bruma = new Color(0.97f, 0.83f, 0.62f);
            Parallel.For(0, alto, y =>
            {
                for (var x = 0; x < ancho; x++)
                {
                    var (u, v) = (x / (float)ancho, y / (float)alto);
                    var (g, h) = ((u - 0.5f) * Mathf.PI * 2f, v * Mathf.PI / 2f);
                    var d = new Vector3(Mathf.Sin(g) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(g) * Mathf.Cos(h));
                    var cerca = Vector3.Dot(d, alSol);
                    var haciaSol = Mathf.Pow(Mathf.Clamp01(cerca * 0.5f + 0.5f), 3f);
                    var c = Color.Lerp(Color.Lerp(new Color(0.93f, 0.84f, 0.7f), new Color(1f, 0.85f, 0.58f), haciaSol), new Color(0.5f, 0.74f, 0.86f), Mathf.SmoothStep(0f, 1f, d.y * 2.1f));
                    c = Color.Lerp(c, new Color(0.14f, 0.42f, 0.72f), Mathf.SmoothStep(0f, 1f, d.y * 1.25f - 0.22f));

                    // Las nubes se estiran con el viento.
                    var p = new Vector2(d.x * 0.55f + d.z * 0.2f, d.z * 2.1f - d.x * 0.5f) / (d.y + 0.14f);
                    var nube = Escultor.Ruido(new Vector3(p.x * 1.1f, p.y * 1.3f, 3f)) * 0.55f + Escultor.Ruido(new Vector3(p.x * 2.6f, p.y * 4.2f, 9f)) * 0.3f + Escultor.Ruido(new Vector3(p.x * 6f, p.y * 11f, 15f)) * 0.15f;
                    var hay = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.8f, nube)) * Mathf.InverseLerp(0.05f, 0.3f, d.y) * 0.62f;
                    c = Color.Lerp(c, Color.Lerp(new Color(1f, 0.97f, 0.92f), new Color(1.1f, 0.96f, 0.78f), haciaSol), hay);
                    var angulo = Mathf.Acos(Mathf.Clamp(cerca, -1f, 1f));
                    c += new Color(1f, 0.8f, 0.5f) * (Mathf.Exp(-angulo * 3.2f) * 0.42f + Mathf.Exp(-angulo * 26f) * 1.2f);

                    for (var capa = 0; capa < 3; capa++)
                    {
                        // Lomos anchos con la cresta afilada.
                        var lomo = Nubes(u, 0.31f + capa * 0.17f, 5 + capa * 4, 210 + capa * 7, 3);
                        var cresta = 1f - Mathf.Abs(Nubes(u, 0.72f + capa * 0.09f, 7 + capa * 5, 240 + capa * 5, 2) * 2f - 1f);
                        var cima = 0.155f - capa * 0.036f + (lomo - 0.5f) * 0.12f + (cresta - 0.6f) * 0.06f;
                        if (v > cima)
                            continue;
                        var lejos = 1f - capa / 3f;
                        var lado = Mathf.Clamp01(0.5f + (Nubes(u + 0.004f, 0.31f + capa * 0.17f, 5 + capa * 4, 210 + capa * 7, 3) - lomo) * 26f);
                        var arena = Color.Lerp(new Color(0.62f, 0.4f, 0.26f), new Color(0.98f, 0.74f, 0.45f), lado);
                        arena = Color.Lerp(arena, Color.Lerp(new Color(0.86f, 0.78f, 0.72f), bruma, haciaSol), 0.22f + lejos * 0.42f);
                        arena = Color.Lerp(arena, bruma, Mathf.Clamp01((cima - v) * 5f));
                        c = Color.Lerp(arena, c, Mathf.Clamp01(1f - (cima - v) * alto));
                    }
                    pixeles[y * ancho + x] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                }
            });
            Guardar(CieloDelDesierto, pixeles, ancho, alto);
        }

        // Metal pintado: casi liso, con chorretones suaves y algún roce.
        static void Pintura()
        {
            const int lado = 512;
            var pixeles = new Color[lado * lado];
            Parallel.For(0, lado, y =>
            {
                for (var x = 0; x < lado; x++)
                {
                    var (u, v) = (x / (float)lado, y / (float)lado);
                    var c = 0.66f + (Nubes(u, v, 4, 81, 5) - 0.5f) * 0.2f;
                    c -= Mathf.Clamp01(Ruido(u * 64f, v * 4f, 64, 83) - 0.62f) * 0.22f;
                    c -= Mathf.Clamp01(Nubes(u, v, 13, 85, 4) - 0.66f) * 1.1f;
                    c += (Azar(x, y, 87) - 0.5f) * 0.03f;
                    pixeles[y * lado + x] = new Color(c, c, c * 0.995f, 1f);
                }
            });
            Guardar("pintura.jpg", pixeles, lado, lado);
        }

        // Noche con luna, estrellas y nubes finas, y la ciudad encendida al otro lado del agua.
        static void CieloDeNoche()
        {
            const int ancho = 4096;
            const int alto = 1024;
            var pixeles = new Color[ancho * alto];
            // La luna está en el centro de la imagen, a la altura de Puerto.Luna.
            const float altura = 0.842f;
            var luna = new Vector3(0f, Mathf.Sin(altura), Mathf.Cos(altura));

            float Masa(Vector2 p)
            {
                var (suma, fuerza, q) = (0f, 0.5f, p * 1.9f);
                for (var k = 0; k < 6; k++, fuerza *= 0.54f, q *= 2.1f)
                    suma += Escultor.Ruido(new Vector3(q.x, q.y * 1.7f, 11f + k * 9f)) * fuerza;
                return suma;
            }

            Parallel.For(0, alto, y =>
            {
                for (var x = 0; x < ancho; x++)
                {
                    var (u, v) = (x / (float)ancho, y / (float)alto);
                    var (g, h) = ((u - 0.5f) * Mathf.PI * 2f, v * Mathf.PI / 2f);
                    var d = new Vector3(Mathf.Sin(g) * Mathf.Cos(h), Mathf.Sin(h), Mathf.Cos(g) * Mathf.Cos(h));
                    var angulo = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, luna), -1f, 1f));
                    var c = Color.Lerp(new Color(0.27f, 0.29f, 0.42f), new Color(0.07f, 0.1f, 0.21f), Mathf.SmoothStep(0f, 1f, d.y * 1.9f));
                    c = Color.Lerp(c, new Color(0.03f, 0.05f, 0.12f), Mathf.SmoothStep(0f, 1f, d.y * 1.2f - 0.2f));
                    // Resplandor anaranjado de la ciudad.
                    c += new Color(0.3f, 0.17f, 0.07f) * Mathf.Exp(-d.y * 9f) * (0.6f + 0.6f * Nubes(u, 0.2f, 6, 71, 3));

                    var nube = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.47f, 0.68f, Masa(new Vector2(d.x, d.z) / (d.y + 0.14f) * 0.8f))) * Mathf.InverseLerp(0.02f, 0.16f, d.y);
                    // Las estrellas son menos anchas cuanto más arriba, porque ahí la imagen se estrecha.
                    var columnas = Mathf.Max(8, Mathf.RoundToInt(620f * Mathf.Cos(h)));
                    var (sx, sy) = (u * columnas, v * 155f);
                    var (cx, cy) = (Mathf.FloorToInt(sx), Mathf.FloorToInt(sy));
                    if (Azar(cx, cy, 5) > 0.955f)
                    {
                        var lejos = new Vector2(sx - cx - 0.25f - 0.5f * Azar(cx, cy, 6), sy - cy - 0.25f - 0.5f * Azar(cx, cy, 7)).magnitude;
                        var fuerza = Mathf.Pow(Azar(cx, cy, 8), 3f) * 0.9f + 0.18f;
                        c += Color.Lerp(new Color(1f, 0.86f, 0.7f), new Color(0.75f, 0.87f, 1f), Azar(cx, cy, 9)) * (fuerza * Mathf.Clamp01(1.25f - lejos * 7f) * (1f - nube) * Mathf.InverseLerp(0.04f, 0.3f, d.y));
                    }
                    c = Color.Lerp(c, Color.Lerp(new Color(0.15f, 0.17f, 0.26f), new Color(0.62f, 0.68f, 0.82f), Mathf.Exp(-angulo * 2.6f)), nube * 0.7f);
                    c += new Color(0.62f, 0.74f, 1f) * (Mathf.Exp(-angulo * 5f) * 0.3f + Mathf.Exp(-angulo * 26f) * 0.5f);
                    if (angulo < 0.045f)
                    {
                        var mares = Nubes(u * 6f % 1f, v * 5f % 1f, 9, 33, 4);
                        c = Color.Lerp(c, new Color(1f, 0.99f, 0.94f) * Mathf.Lerp(0.72f, 1.05f, mares), Mathf.Clamp01((0.045f - angulo) * 420f) * (1f - nube * 0.35f));
                    }

                    // Edificios en tres filas; los más cercanos, más oscuros y altos.
                    for (var fila = 0; fila < 3; fila++)
                    {
                        var cuantos = 150 - fila * 34;
                        var lugar = u * cuantos;
                        var casa = Mathf.FloorToInt(lugar);
                        var torre = Azar(casa, fila, 41) > 0.86f ? 0.07f : 0f;
                        var cima = 0.028f + fila * 0.012f + Azar(casa, fila, 40) * 0.055f + torre;
                        if (v > cima)
                        {
                            // Luz roja en lo alto de las torres.
                            if (torre > 0f && new Vector2((lugar - casa - 0.5f) / cuantos * ancho, (v - cima) * alto - 3f).magnitude < 2.3f)
                                c = new Color(1f, 0.2f, 0.14f);
                            continue;
                        }
                        c = Color.Lerp(new Color(0.2f, 0.2f, 0.3f), new Color(0.07f, 0.08f, 0.14f), fila / 2f) * Mathf.Lerp(1.25f, 0.9f, v / cima);
                        var (px, py) = ((lugar - casa) / cuantos * ancho, v * alto);
                        var (wx, wy) = (Mathf.FloorToInt(px / 5f), Mathf.FloorToInt(py / 6f));
                        if (px % 5f < 2.6f && py % 6f < 3.2f && cima - v > 0.006f && Azar(casa * 37 + wx, wy, 50 + fila) > 0.66f)
                            c = Color.Lerp(new Color(1f, 0.76f, 0.4f), new Color(0.8f, 0.9f, 1f), Azar(casa, wy, 60) > 0.8f ? 1f : 0f) * (0.55f + 0.45f * fila / 2f);
                    }
                    pixeles[y * ancho + x] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
                }
            });
            Guardar(CieloDelPuerto, pixeles, ancho, alto);
        }

        static void Fuego()
        {
            const int lado = 128;
            var pixeles = new Color[lado * lado];
            for (var y = 0; y < lado; y++)
            for (var x = 0; x < lado; x++)
            {
                var (u, v) = (x / (lado - 1f) * 2f - 1f, y / (lado - 1f));
                var ancho = Mathf.Sqrt(Mathf.Clamp01(v * 9f)) * Mathf.Pow(1f - v, 0.75f) * 0.8f;
                var dentro = Mathf.Clamp01(1f - Mathf.Abs(u) / Mathf.Max(ancho, 0.01f));
                var calor = Mathf.Pow(dentro, 0.8f) * (1f - v * 0.45f);
                var c = Color.Lerp(new Color(1f, 0.28f, 0.04f), new Color(1f, 0.86f, 0.42f), Mathf.InverseLerp(0.25f, 0.8f, calor));
                c.a = Mathf.SmoothStep(0f, 1f, calor * 1.6f);
                pixeles[y * lado + x] = c;
            }
            Guardar("fuego.png", pixeles, lado, lado);
        }
    }
}
