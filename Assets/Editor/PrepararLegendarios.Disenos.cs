using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace LightWars.EditorTools
{
    // Los nueve legendarios que acompañan a Eclipse. Cada uno: sus articulaciones, cómo se pinta su cuerpo, qué le crece y qué lleva colgado.
    public static partial class PrepararMilitares
    {
        static IEnumerable<Diseno> Disenos() => new[] { Geoda(), Tormenta(), Micelio(), Polilla(), Ambar(), Engranaje(), Marea(), Panal(), Vitral() };

        static Dictionary<string, Vector3> Articulaciones(params (string, float, float, float)[] cuales) => cuales.ToDictionary(c => c.Item1, c => new Vector3(c.Item2, c.Item3, c.Item4));

        static Mancha Mezcla(Mancha a, Mancha b, float t) => new()
        {
            c = Color.Lerp(a.c, b.c, t), brillo = Mathf.Lerp(a.brillo, b.brillo, t), metal = Mathf.Lerp(a.metal, b.metal, t), luz = Mathf.Lerp(a.luz, b.luz, t), tine = Mathf.Lerp(a.tine, b.tine, t), hondo = Mathf.Lerp(a.hondo, b.hondo, t)
        };

        static float Raya(float d, float medio, float ancho) => 1f - Paso(ancho * 0.45f, ancho, Mathf.Abs(d - medio));
        static float Campana(float x, float ancho) => Mathf.Exp(-x * x / (ancho * ancho));
        static bool Rojizo(Color c) => c.r > 0.13f && c.r > c.g * 1.7f && c.r > c.b * 1.5f;
        static Vector3 Lado(Vector3 p) => new(Mathf.Abs(p.x), p.y, p.z);
        static float Azar(System.Random azar, float de, float a) => Mathf.Lerp(de, a, (float)azar.NextDouble());

        /// <summary>Lo gastado de una arista: donde más roza asoma el metal de debajo.</summary>
        static float Gastado(Sitio s, float ancho) => (1f - Paso(ancho * 0.25f, ancho, s.filo + (Suma(s.p * 38f) - 0.5f) * ancho * 1.1f)) * 0.95f;

        static void Ojos(Cuerpo cuerpo, string nombre, Vector3 ojo, Vector3 radios, Color color, List<Renderer> adornos, float halo = 0.055f)
        {
            var (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
            foreach (var lado in new[] { -1f, 1f })
            {
                var medio = new Vector3(ojo.x * lado, ojo.y, ojo.z);
                p.De(color, 0f, 0.5f, 1f);
                p.Plancha(new[] { medio + new Vector3(-radios.x, radios.z * -lado * 0.35f, 0f), medio + new Vector3(0f, radios.y, 0.003f), medio + new Vector3(radios.x, radios.z * lado * 0.35f, 0f) },
                    new[] { medio + new Vector3(-radios.x, radios.z * -lado * 0.35f - 0.001f, 0f), medio + new Vector3(0f, -radios.y, 0.003f), medio + new Vector3(radios.x, radios.z * lado * 0.35f - 0.001f, 0f) }, Vector3.forward, 0.002f, 0.0005f);
                luces.Halo(medio + Vector3.forward * 0.015f, halo, color, 0.6f, 0.3f);
            }
            Colgar(cuerpo, "Head", p, luces, nombre, adornos);
        }

        /// <summary>Un engranaje de verdad: corona con dientes, radios y cubo.</summary>
        static void Rueda(PrepararRelieves.Pieza p, Vector3 medio, Vector3 eje, float radio, float grueso, int dientes, int radios, Color color, Color cubo)
        {
            eje.Normalize();
            var u = Vector3.Cross(eje, Mathf.Abs(eje.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            var w = Vector3.Cross(eje, u);
            p.De(color, 1f, 0.8f);
            p.Aro(medio, eje, radio * 0.86f, radio * 0.24f, grueso, dientes * 2, 2, radio * 0.15f);
            p.De(Color.Lerp(color, Color.black, 0.45f), 1f, 0.7f);
            p.Aro(medio, eje, radio * 0.86f, radio * 0.08f, grueso * 1.3f, dientes * 2);
            for (var k = 0; k < radios; k++)
            {
                var a = 6.2832f * k / radios;
                var d = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                p.De(color * 0.8f, 1f, 0.75f);
                p.Varilla(new[] { medio + d * (radio * 0.2f), medio + d * (radio * 0.78f) }, t => radio * Mathf.Lerp(0.07f, 0.045f, t), 4);
            }
            p.De(cubo, 1f, 0.85f);
            p.Aro(medio, eje, radio * 0.17f, radio * 0.16f, grueso * 1.7f, 12);
        }

        // --- Geoda: un gigante de roca partido por dentro, lleno de amatistas ------------------------------

        static Diseno Geoda()
        {
            var amatista = new Color(0.66f, 0.3f, 1f);
            var oro = Tono(0x8a6430);
            var rocas = new Dictionary<int, string>();
            var pistones = new HashSet<int>();
            var fijas = new Dictionary<int, string> { [37] = "Spine2", [5] = "Spine2", [4] = "Spine2", [38] = "Pelvis", [42] = "Pelvis" };
            return new Diseno
            {
                clave = "geoda", fotos = new[] { "BrassSurface", "StoneSurface" }, grados = 26f,
                sitios = Articulaciones(("Pelvis", 0f, 1.07f, 0f), ("Spine", 0f, 1.2f, 0f), ("Spine1", 0f, 1.36f, 0f), ("Spine2", 0f, 1.52f, 0f), ("Neck", 0f, 1.72f, 0f), ("Head", 0f, 1.78f, 0f), ("Clavicle", 0.06f, 1.7f, 0f),
                    ("UpperArm", 0.235f, 1.73f, -0.01f), ("Forearm", 0.285f, 1.42f, -0.01f), ("Hand", 0.35f, 1.07f, 0.035f), ("Finger2", 0.385f, 0.95f, 0.055f), ("Thigh", 0.11f, 1.04f, 0f), ("Calf", 0.125f, 0.67f, 0.06f), ("Foot", 0.155f, 0.13f, 0.01f), ("Toe0", 0.165f, 0.03f, 0.13f)),
                donde = new[] { new RectInt(0, 0, 448, 1024), new RectInt(448, 0, 448, 1024), new RectInt(896, 0, 512, 1024) }, caras = new[] { 6400, 3000, 4000 },
                rigida = (_, placa, _) => placa is not (0 or 1 or 39),
                // Sin la cara del original, su rueda de la espalda, los flecos, las cadenas ni los pistones del antebrazo.
                sobra = (_, placa) => placa is 36 or 5 or 4 || pistones.Contains(placa) || placa >= 45 && !rocas.ContainsKey(placa),
                fijas = fijas,
                borde = new Color(0.55f, 0.4f, 0.95f), luz = amatista, sombra = 0.85f,
                guante = new[] { Tono(0x0c0a10), Tono(0x2b2433), Tono(0x6d6279) }, laminas = Tono(0x241d2c), filo = oro,
                extra = m =>
                {
                    // Los brazos le llegaban a las rodillas: se encogen por encima y por debajo del codo.
                    var deBrazo = new HashSet<int>(Enumerable.Range(2, 2).Concat(Enumerable.Range(6, 16)).Concat(Enumerable.Range(24, 12)));
                    foreach (var i in Enumerable.Range(0, m.placa.Length).Where(c => deBrazo.Contains(m.placa[c])).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).Distinct().ToArray())
                    {
                        var y = m.puntos[i].y;
                        m.puntos[i].y = y > 1.73f ? y : y > 1.31f ? Mathf.LerpUnclamped(1.73f, 1.42f, (1.73f - y) / 0.42f) : Mathf.LerpUnclamped(1.42f, 1.07f, (1.31f - y) / 0.52f);
                    }
                    float Alto(int placa) => Enumerable.Range(0, m.placa.Length).Where(c => m.placa[c] == placa).SelectMany(c => new[] { m.puntas[c * 3], m.puntas[c * 3 + 1], m.puntas[c * 3 + 2] }).Max(i => m.puntos[i].y);
                    pistones.UnionWith(deBrazo.Where(placa => m.placa.Contains(placa) && Alto(placa) < 1.4f));
                    // El gigante: pedruscos encajados sobre un cuerpo demasiado flaco para él.
                    var cual = 0;
                    void Poner(string hueso, bool dos, Vector3 medio, Vector3 radios, Quaternion gira, int golpes = 15, float suelo = -1f)
                    {
                        var celda = new Rect(cual % 3 / 3f, cual / 3 / 6f, 1f / 3f, 1f / 6f);
                        cual++;
                        foreach (var lado in dos ? new[] { 1f, -1f } : new[] { 1f })
                        {
                            var placa = Roca(m, 2, celda, 40 + cual, medio, radios, gira, lado, golpes, suelo);
                            rocas[placa] = hueso;
                            if (hueso != null)
                                fijas[placa] = hueso;
                        }
                    }
                    var brazo = Quaternion.FromToRotation(Vector3.down, new Vector3(0.065f, -0.35f, 0.045f));
                    // La cabeza: cráneo, ceja, pómulos y quijada, con los ojos en la rendija.
                    Poner("Head", false, new Vector3(0f, 1.845f, 0.1f), new Vector3(0.112f, 0.135f, 0.125f), Quaternion.identity, 30);
                    Poner("Head", false, new Vector3(0f, 1.882f, 0.188f), new Vector3(0.112f, 0.034f, 0.056f), Quaternion.Euler(16f, 0f, 0f), 20);
                    Poner("Head", true, new Vector3(0.066f, 1.785f, 0.165f), new Vector3(0.046f, 0.058f, 0.052f), Quaternion.Euler(0f, 0f, 18f), 20);
                    Poner("Head", false, new Vector3(0f, 1.727f, 0.14f), new Vector3(0.078f, 0.05f, 0.07f), Quaternion.Euler(-14f, 0f, 0f), 22);
                    // El pecho y la espalda.
                    Poner("Spine2", true, new Vector3(0.107f, 1.6f, 0.125f), new Vector3(0.125f, 0.115f, 0.085f), Quaternion.Euler(-8f, 14f, 8f), 28);
                    Poner("Spine2", true, new Vector3(0.16f, 1.47f, 0.02f), new Vector3(0.082f, 0.1f, 0.15f), Quaternion.Euler(0f, 0f, -8f), 26);
                    Poner(null, true, new Vector3(0.062f, 1.4f, 0.13f), new Vector3(0.074f, 0.074f, 0.055f), Quaternion.Euler(0f, 8f, 0f), 20);
                    Poner(null, true, new Vector3(0.055f, 1.275f, 0.12f), new Vector3(0.064f, 0.064f, 0.05f), Quaternion.Euler(0f, 8f, 10f), 20);
                    Poner("Spine2", true, new Vector3(0.095f, 1.52f, -0.12f), new Vector3(0.115f, 0.19f, 0.085f), Quaternion.Euler(6f, -10f, 0f), 30);
                    // Los antebrazos y los codos.
                    Poner(null, true, new Vector3(0.322f, 1.245f, 0.012f), new Vector3(0.082f, 0.15f, 0.086f), brazo, 32);
                    Poner(null, true, new Vector3(0.29f, 1.405f, -0.012f), new Vector3(0.076f, 0.07f, 0.078f), brazo, 20);
                    // Los muslos, las rodillas, las espinillas y los pies.
                    Poner(null, true, new Vector3(0.118f, 0.86f, 0.03f), new Vector3(0.1f, 0.17f, 0.105f), Quaternion.Euler(-6f, 0f, 2f), 30);
                    Poner(null, true, new Vector3(0.135f, 0.655f, 0.11f), new Vector3(0.068f, 0.075f, 0.055f), Quaternion.identity, 20);
                    Poner(null, true, new Vector3(0.14f, 0.41f, 0.05f), new Vector3(0.079f, 0.17f, 0.085f), Quaternion.Euler(4f, 0f, 3f), 28);
                    Poner("Foot", true, new Vector3(0.16f, 0.07f, 0.05f), new Vector3(0.088f, 0.09f, 0.15f), Quaternion.Euler(0f, 6f, 0f), 26, -0.74f);
                    // Los hombros, por encima de las hombreras.
                    Poner("UpperArm", true, new Vector3(0.235f, 1.875f, -0.02f), new Vector3(0.09f, 0.07f, 0.105f), Quaternion.Euler(0f, 0f, -22f), 26);
                    // Las muñecas, metidas en el guante.
                    Poner("Forearm", true, new Vector3(0.342f, 1.114f, 0.029f), new Vector3(0.06f, 0.088f, 0.06f), brazo, 22);
                },
                pinta = s =>
                {
                    var p = s.p;
                    if (s.mat == 0)
                    {
                        var m = new Mancha(Escala(s.gris * 0.75f + Suma(p * 30f) * 0.35f, Tono(0x0b080e), Tono(0x1d1620), Tono(0x33262f), Tono(0x5a443c)), 0.5f + 0.25f * s.gris, 1f);
                        m = Mezcla(m, new Mancha(oro, 0.75f, 1f), 0.85f * Gastado(s, 0.005f));
                        // Lo grabado en las hombreras deja pasar la luz de dentro.
                        if (s.placa is 22 or 23)
                            m = Mezcla(m, new Mancha(amatista, 0.6f, 0f, 0.9f), Paso(0.1f, 0.02f, s.gris) * Paso(0.006f, 0.012f, s.filo));
                        return m;
                    }
                    var roca = s.mat == 2;
                    var (borde, _) = Pedazos(Torcido(p, 9f, 0.07f), new Vector3(0.2f, 0.22f, 0.2f));
                    var zona = Paso(0.47f, 0.6f, Suma(p * 4.6f + Vector3.one * 5f));
                    var ancho = 0.017f * zona;
                    // La piedra: basalto con vetas y granos, más clara en lo gastado.
                    var (grano, mancha) = (Suma(p * 21f), Suma(p * 6f + Vector3.one * 3f));
                    var piedra = new Mancha(Escala((roca ? 0.2f : 0.35f * s.gris) + grano * 0.55f + 0.4f * (mancha - 0.5f), Tono(0x0b0a0f), Tono(0x1b1822), Tono(0x35303d), Tono(0x575063)), 0.2f + 0.2f * grano, 0f) { hondo = 0.8f * Suma(p * 55f) + 0.5f * Ruido(p * 140f) };
                    // Esquirlas saltadas en las aristas.
                    piedra = Mezcla(piedra, new Mancha(Tono(0x625a70), 0.3f, 0f), 0.5f * Paso(0.35f, 0.65f, Suma(p * 15f)) * Gastado(s, 0.006f));
                    // Finas vetas de oro.
                    var (veta, suya) = Pedazos(Torcido(p + Vector3.one * 2f, 12f, 0.06f), new Vector3(0.26f, 0.3f, 0.26f), 4);
                    if (suya > 0.35f)
                        piedra = Mezcla(piedra, new Mancha(oro, 0.7f, 1f), 0.8f * (1f - Paso(0.0008f, 0.0026f, veta)));
                    if (ancho < 0.002f)
                        return piedra;
                    if (borde < ancho)
                    {
                        // El hueco, forrado de cristales: cada uno con su luz.
                        var (canto, suyo) = Pedazos(p, new Vector3(0.0145f, 0.0145f, 0.0145f), 3);
                        var hondo = 1f - borde / ancho;
                        return new Mancha(Color.Lerp(Escala(suyo, Tono(0x1f0a40), Tono(0x5a1cb0), Tono(0xa060f0)), Tono(0xe6d0ff), Paso(0.0011f, 0f, canto) * 0.35f), 0.95f, 0.15f, Mathf.Clamp01(0.08f + 0.42f * suyo * suyo + 0.5f * hondo)) { hondo = suyo * 0.8f - 0.6f };
                    }
                    // Las bandas de ágata alrededor del hueco.
                    var banda = (borde - ancho) / Mathf.Max(0.001f, 0.017f * zona);
                    if (banda < 1f)
                    {
                        var franja = 0.5f + 0.5f * Mathf.Sin(banda * 17f + Suma(p * 26f) * 7f);
                        var agata = new Mancha(Color.Lerp(Escala(banda, Tono(0xb9a4d8), Tono(0x5f4590), Tono(0x2a2436)), Escala(banda, Tono(0x4a2a80), Tono(0x8f7ab8), Tono(0x33293f)), franja), 0.85f, 0f, 0.35f * (1f - banda) * (1f - banda));
                        return Mezcla(agata, piedra, Paso(0.6f, 1f, banda));
                    }
                    return piedra;
                },
                tira = (cual, u, v) => cual == 0
                    ? new Mancha(Escala(u + 0.12f * Mathf.Sin(v * 40f), Tono(0xb070ff), Tono(0x6a28d0), Tono(0x3c1680), Tono(0x9a6ed8)), 0.96f, 0.05f, Mathf.Lerp(0.8f, 0.08f, Paso(0f, 0.7f, u)))
                    : new Mancha(Escala(u, Tono(0x8098f0), Tono(0x3a2e88), Tono(0x161238), Tono(0x5f58a0)), 0.95f, 0.1f, Mathf.Lerp(0.6f, 0f, Paso(0f, 0.5f, u))),
                brotes = b =>
                {
                    // Una cresta de amatistas de la nuca a la espalda y racimos en las rendijas de la roca.
                    b.Racimo(new Vector3(0f, 2.3f, -0.02f), Vector3.down, 9, 0.19f, 0.027f, 0.1f, 0, new Vector3(0f, 0f, -0.45f));
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        b.Racimo(new Vector3(lado * 0.27f, 2.2f, -0.03f), Vector3.down, 6, 0.13f, 0.02f, 0.055f, 0, new Vector3(lado * 0.6f, 0f, -0.35f));
                        b.Racimo(new Vector3(lado * 0.1f, 1.82f, -0.6f), new Vector3(0f, -0.1f, 1f), 6, 0.18f, 0.025f, 0.06f, 0, new Vector3(lado * 0.45f, 0.7f, 0f));
                        b.Racimo(new Vector3(lado * 0.6f, 1.29f, -0.02f), Vector3.left * lado, 5, 0.085f, 0.015f, 0.04f, 1, new Vector3(0f, 0.7f, -0.4f));
                        b.Racimo(new Vector3(lado * 0.14f, 0.7f, 0.5f), Vector3.back, 4, 0.065f, 0.013f, 0.03f, 1, new Vector3(0f, 0.8f, 0f));
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces, azar) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza(), new System.Random(5));
                    var centro = new Vector3(0f, 1.98f, -0.05f);
                    for (var k = 0; k < 12; k++)
                    {
                        var a = 6.2832f * (k + Azar(azar, 0f, 0.6f)) / 12f;
                        var sitio = centro + new Vector3(Mathf.Cos(a) * Azar(azar, 0.24f, 0.36f), Azar(azar, -0.04f, 0.12f), Mathf.Sin(a) * Azar(azar, 0.24f, 0.34f));
                        var vueltas = k % 2 == 0 ? 2.4f : 3.6f;
                        p.Gira(centro, Vector3.up, vueltas);
                        luces.Gira(centro, Vector3.up, vueltas);
                        var largo = Azar(azar, 0.028f, 0.06f);
                        p.Cristal(sitio, new Vector3(Azar(azar, -0.5f, 0.5f), 1f, Azar(azar, -0.5f, 0.5f)), largo, largo * 0.26f, new Color(0.45f, 0.14f, 0.95f), new Color(0.3f, 0.12f, 0.5f));
                        luces.Halo(sitio, largo * 1.3f, amatista, 0.3f);
                    }
                    luces.Quieta();
                    luces.Halo(new Vector3(0f, 1.98f, -0.06f), 0.28f, amatista, 0.35f, 0.1f);
                    Colgar(cuerpo, "Chest", p, luces, "geoda_esquirlas", adornos);
                    Ojos(cuerpo, "geoda_ojos", new Vector3(0.044f, 1.836f, 0.226f), new Vector3(0.03f, 0.0085f, 0.018f), amatista, adornos, 0.06f);
                }
            };
        }

        // --- Tormenta: un traje de campaña cargado de electricidad ------------------------------------------

        static Diseno Tormenta()
        {
            var rayo = new Color(0.35f, 0.75f, 1f);
            return new Diseno
            {
                clave = "tormenta", fotos = new[] { "TECI_helmet", "material", "gear", "jumpjet", "pants", "torso" },
                sitios = Articulaciones(("Pelvis", 0f, 0.99f, -0.02f), ("Spine", 0f, 1.09f, -0.02f), ("Spine1", 0f, 1.2f, -0.02f), ("Spine2", 0f, 1.34f, -0.03f), ("Neck", 0f, 1.53f, -0.02f), ("Head", 0f, 1.6f, -0.01f), ("Clavicle", 0.04f, 1.49f, -0.03f),
                    ("UpperArm", 0.18f, 1.45f, -0.07f), ("Forearm", 0.417f, 1.23f, -0.07f), ("Hand", 0.63f, 1.035f, -0.065f), ("Finger2", 0.69f, 0.955f, -0.065f), ("Thigh", 0.1f, 0.92f, -0.01f), ("Calf", 0.13f, 0.52f, -0.01f), ("Foot", 0.17f, 0.15f, -0.06f), ("Toe0", 0.18f, 0.04f, 0.05f)),
                donde = new[] { new RectInt(0, 0, 512, 512), new RectInt(1024, 512, 384, 512), new RectInt(0, 512, 512, 512), new RectInt(1024, 0, 384, 512), new RectInt(512, 0, 512, 512), new RectInt(512, 512, 512, 512) },
                caras = new[] { 2700, 2100, 3900, 900, 2700, 2100 }, grados = 52f,
                rigida = (mat, placa, caja) => mat switch { 0 => placa != 0, 1 => placa is 82 or 85, 2 or 3 => true, 4 => caja.size.y < 0.24f && caja.size.x < 0.13f, _ => caja.size.y < 0.09f },
                modo = (mat, placa) => mat == 1 && placa is 54 or 55 or 67 or 68 || mat == 4 && placa is 179 or 198 or 201 ? -3e-5f : 1f,
                borde = new Color(0.3f, 0.6f, 1f), luz = rayo,
                guante = new[] { Tono(0x06080c), Tono(0x151b26), Tono(0x414d62) }, laminas = Tono(0x1a2333), filo = Tono(0x9fc4ea),
                pinta = s =>
                {
                    var p = s.p;
                    var viva = Mathf.Max(s.foto.r, Mathf.Max(s.foto.g, s.foto.b)) - Mathf.Min(s.foto.r, Mathf.Min(s.foto.g, s.foto.b));
                    var tela = s.mat is 4 or 5 || s.mat == 1;
                    // Lo claro del traje pasa a pizarra y lo oscuro a casi negro: los letreros se pierden en el tono.
                    var g = Mathf.Clamp01(s.gris * 0.8f);
                    var m = tela
                        ? new Mancha(Escala(g + 0.15f * (Suma(p * 24f) - 0.5f), Tono(0x05070b), Tono(0x0f1520), Tono(0x1e2939), Tono(0x33435a)), 0.32f, 0.1f, 0f, 0.55f)
                        : new Mancha(Escala(g, Tono(0x06080d), Tono(0x111824), Tono(0x24324a), Tono(0x4d6385)), 0.62f - 0.25f * s.aspero, 0.85f);
                    m = Mezcla(m, new Mancha(Tono(0x7f97b5), 0.7f, 1f), Gastado(s, tela ? 0.002f : 0.003f) * (tela ? 0.2f : 0.5f));
                    // Las marcas de color del original se vuelven luces.
                    if (viva > 0.22f && s.foto.r > s.foto.b)
                        m = Mezcla(m, new Mancha(rayo, 0.5f, 0f, 0.85f), Paso(0.22f, 0.4f, viva));
                    // El rayo: quebrado y fino, con ramas que salen de él.
                    var q = Torcido(Torcido(p, 8f, 0.1f), 34f, 0.028f);
                    var (tronco, _) = Pedazos(q, new Vector3(0.2f, 0.34f, 0.2f), 11);
                    var (rama, suya) = Pedazos(Torcido(q, 60f, 0.012f), new Vector3(0.075f, 0.11f, 0.075f), 12);
                    var zona = Paso(0.43f, 0.55f, Suma(p * 3.4f + Vector3.one * 21f)) * (s.mat == 0 ? 0.6f : 1f);
                    var fino = tronco - 0.0016f;
                    var luz = zona * Mathf.Max(1f - Paso(0f, 0.0022f, fino), 0.42f * Mathf.Exp(-Mathf.Max(fino, 0f) / 0.011f));
                    if (suya > 0.45f)
                        luz = Mathf.Max(luz, zona * Campana(tronco, 0.045f) * (0.85f * (1f - Paso(0.0006f, 0.0018f, rama)) + 0.2f * Mathf.Exp(-rama / 0.005f)));
                    // La visera.
                    if (s.mat == 0 && p.z > 0.09f && Mathf.Abs(p.x) < 0.095f)
                    {
                        var alta = p.y - 1.708f - 0.28f * Mathf.Abs(p.x);
                        luz = Mathf.Max(luz * Paso(0.012f, 0.03f, Mathf.Abs(alta)), Raya(alta, 0f, 0.0085f));
                    }
                    if (luz > 0.02f)
                    {
                        m.c = Color.Lerp(m.c, rayo * 0.75f, Mathf.Clamp01(luz * 1.2f));
                        m.luz = Mathf.Max(m.luz, luz);
                        m.tine *= 1f - luz;
                    }
                    return m;
                },
                tira = (cual, u, v) => cual switch
                {
                    0 => new Mancha(Escala(u, Tono(0x0a0e16), Tono(0x1c2636), Tono(0x39496a)), 0.75f, 1f, 0f),
                    1 => new Mancha(Tono(0xc07a3c) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(u * 90f))), 0.85f, 1f),
                    _ => new Mancha(rayo, 0.6f, 0f, 1f)
                },
                brotes = b =>
                {
                    // Bobinas en los antebrazos y cables que bajan de la mochila.
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        var (codo, muneca) = (new Vector3(lado * 0.417f, 1.23f, -0.07f), new Vector3(lado * 0.63f, 1.035f, -0.065f));
                        b.Rama(b.Enredar(Vector3.Lerp(codo, muneca, 0.3f), Vector3.Lerp(codo, muneca, 0.72f), 3.5f, 0f, 0.004f, 34, 0.14f), _ => 0.0045f, 4, 1, null, 3f);
                        b.Rama(new[] { new Vector3(lado * 0.12f, 1.36f, -0.24f), new Vector3(lado * 0.2f, 1.47f, -0.25f), new Vector3(lado * 0.27f, 1.44f, -0.17f), new Vector3(lado * 0.3f, 1.36f, -0.12f) }, _ => 0.009f, 6, 0);
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces, azar) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza(), new System.Random(8));
                    var puntas = new List<Vector3>();
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        var (abajo, arriba) = (new Vector3(lado * 0.13f, 1.3f, -0.27f), new Vector3(lado * 0.235f, 1.86f, -0.31f));
                        var eje = (arriba - abajo).normalized;
                        p.De(new Color(0.02f, 0.025f, 0.04f), 1f, 0.8f);
                        p.Varilla(new[] { abajo - eje * 0.06f, Vector3.Lerp(abajo, arriba, 0.35f), arriba }, t => Mathf.Lerp(0.03f, 0.012f, t), 8);
                        for (var k = 0; k < 9; k++)
                        {
                            var t = 0.12f + 0.075f * k;
                            p.De(k % 3 == 2 ? new Color(0.1f, 0.13f, 0.2f) : new Color(0.72f, 0.33f, 0.12f), 1f, 0.88f);
                            p.Aro(Vector3.Lerp(abajo, arriba, t), eje, Mathf.Lerp(0.04f, 0.026f, t), 0.014f, 0.02f, 14);
                        }
                        p.De(new Color(0.35f, 0.42f, 0.55f), 1f, 0.95f);
                        p.Aro(arriba - eje * 0.015f, eje, 0.034f, 0.018f, 0.014f, 16);
                        p.De(rayo, 0f, 0.5f, 1f);
                        p.Bola(arriba + eje * 0.016f, 0.024f, 12);
                        luces.Halo(arriba + eje * 0.016f, 0.13f, rayo, 0.75f);
                        puntas.Add(arriba + eje * 0.016f);
                    }
                    // El arco entre las dos bobinas: tres rayos que giran deprisa sobre la misma línea y nunca se ven igual.
                    for (var k = 0; k < 3; k++)
                    {
                        var (a, b) = (puntas[0], puntas[1]);
                        p.Gira((a + b) / 2f, b - a, new[] { 97f, -143f, 211f }[k]);
                        var camino = Enumerable.Range(0, 12).Select(i =>
                        {
                            var t = i / 11f;
                            var suelta = Mathf.Sin(t * Mathf.PI) * new[] { 0.055f, 0.04f, 0.028f }[k];
                            return Vector3.Lerp(a, b, t) + new Vector3(0f, suelta + Azar(azar, -0.022f, 0.022f) * Mathf.Sin(t * Mathf.PI), Azar(azar, -0.022f, 0.022f) * Mathf.Sin(t * Mathf.PI));
                        }).ToArray();
                        p.De(Color.Lerp(rayo, Color.white, 0.3f), 0f, 0.5f, 1f);
                        p.Varilla(camino, t => 0.0036f - 0.0008f * k, 4);
                    }
                    luces.Halo((puntas[0] + puntas[1]) / 2f + Vector3.up * 0.02f, 0.26f, rayo, 0.35f, -0.4f);
                    Colgar(cuerpo, "Chest", p, luces, "tormenta_bobinas", adornos);
                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    p.De(rayo, 0f, 0.5f, 1f);
                    p.Bola(new Vector3(-0.117f, 1.862f, 0.015f), 0.007f, 8);
                    luces.Halo(new Vector3(-0.117f, 1.862f, 0.015f), 0.05f, rayo, 0.6f);
                    luces.Halo(new Vector3(0f, 1.72f, 0.2f), 0.14f, rayo, 0.45f, 0.1f);
                    Colgar(cuerpo, "Head", p, luces, "tormenta_visera", adornos);
                }
            };
        }

        // --- Micelio: algo que murió en el bosque y el bosque volvió a poner en pie ---------------------------

        static Diseno Micelio()
        {
            var espora = new Color(0.2f, 1f, 0.75f);
            return new Diseno
            {
                clave = "micelio", fotos = new[] { "Undead_Gear", "Undead_Material" },
                sitios = Articulaciones(("Pelvis", 0f, 0.93f, -0.039f), ("Spine", 0f, 1.02f, -0.045f), ("Spine1", 0f, 1.13f, -0.05f), ("Spine2", 0f, 1.27f, -0.053f), ("Neck", 0f, 1.549f, -0.067f), ("Head", 0f, 1.64f, -0.03f), ("Clavicle", 0.04f, 1.47f, -0.06f),
                    ("UpperArm", 0.191f, 1.465f, -0.058f), ("Forearm", 0.445f, 1.465f, -0.058f), ("Hand", 0.763f, 1.457f, -0.046f), ("Finger2", 0.864f, 1.457f, -0.033f), ("Thigh", 0.09f, 0.91f, -0.039f), ("Calf", 0.09f, 0.492f, -0.041f), ("Foot", 0.09f, 0.094f, -0.059f), ("Toe0", 0.09f, 0.029f, 0.081f)),
                donde = new[] { new RectInt(0, 0, 704, 1024), new RectInt(704, 0, 704, 1024) }, caras = new[] { 4300, 5200 }, grados = 60f,
                // El colgante del pecho y la hebilla.
                sobra = (_, placa) => placa is 8 or 9 or 5,
                modo = (mat, placa) => mat == 0 && placa == 1 ? -3e-5f : 1f,
                borde = new Color(0.3f, 0.9f, 0.6f), luz = espora,
                guante = new[] { Tono(0x120c08), Tono(0x3a2a1c), Tono(0x7a6246) }, laminas = Tono(0x2c2014), filo = Tono(0x8fb06a),
                pinta = s =>
                {
                    var (p, bruto) = (s.p, Suma(s.p * 17f));
                    var musgo = Paso(0.5f, 0.62f, Suma(p * 7.5f + Vector3.one * 3f) + 0.16f * Mathf.Clamp01(s.n.y));
                    var verde = new Mancha(Escala(Suma(p * 85f) * 1.15f - 0.05f, Tono(0x090e07), Tono(0x1a2611), Tono(0x35431f), Tono(0x5d6a3a)), 0.12f, 0f, 0f, 0f) { hondo = Suma(p * 120f) * 1.2f };
                    if (s.mat == 1)
                    {
                        // La calavera sigue siendo hueso; lo demás ya es corteza.
                        var craneo = Paso(1.56f, 1.62f, p.y);
                        var veta = Suma(new Vector3(p.x * 46f, p.y * (Mathf.Abs(p.x) > 0.22f ? 46f : 7f), p.z * 46f) + Vector3.one * (Mathf.Abs(p.x) > 0.22f ? p.x * 4f : 0f));
                        var corteza = new Mancha(Escala(veta * 0.9f + s.gris * 0.35f - 0.12f, Tono(0x0f0906), Tono(0x2a1b10), Tono(0x5a412a), Tono(0x94795a)), 0.2f, 0f) { hondo = veta * 1.6f };
                        var hueso = new Mancha(Escala(s.gris * 0.85f + bruto * 0.25f, Tono(0x120d09), Tono(0x4a3d2c), Tono(0x8f8068), Tono(0xc9bda0)), 0.38f, 0f);
                        var m = Mezcla(corteza, hueso, craneo);
                        m = Mezcla(m, verde, musgo * (1f - 0.75f * craneo));
                        // Los hilos del hongo corren por debajo.
                        var q = Torcido(Torcido(p, 10f, 0.06f), 40f, 0.014f);
                        var (hilo, _) = Pedazos(q, new Vector3(0.07f, 0.09f, 0.07f), 4);
                        var zona = Paso(0.45f, 0.56f, Suma(p * 4.2f + Vector3.one * 13f)) * (1f - 0.7f * craneo) * (1f - musgo * 0.8f);
                        var luz = zona * Mathf.Max(1f - Paso(0.0012f, 0.0032f, hilo), 0.4f * Mathf.Exp(-hilo / 0.009f));
                        m.c = Color.Lerp(m.c, espora * 0.55f, luz * 0.8f);
                        m.luz = luz;
                        // Las cuencas.
                        var ojo = new Vector2((Mathf.Abs(p.x) - 0.038f) / 0.022f, (p.y - 1.738f) / 0.019f).magnitude;
                        if (p.z > 0.03f && ojo < 1.4f)
                            m = Mezcla(new Mancha(Color.Lerp(espora * 0.5f, Tono(0x050805), Paso(0.2f, 0.75f, ojo)), 0.3f, 0f, 1f - Paso(0.2f, 0.7f, ojo)), m, Paso(1f, 1.4f, ojo));
                        return m;
                    }
                    var raida = Escala(s.gris * 0.9f + bruto * 0.25f, Tono(0x070806), Tono(0x171a13), Tono(0x33352a), Tono(0x605d4c));
                    if (s.foto.r - s.foto.b > 0.12f)
                        raida = Escala(s.gris, Tono(0x1c1209), Tono(0x46321c), Tono(0x725a38));
                    var ropa = new Mancha(raida, 0.2f + 0.2f * s.metal, s.metal * 0.6f, 0f, 0.5f);
                    return Mezcla(ropa, verde, musgo * 0.85f);
                },
                tira = (cual, u, v) =>
                {
                    switch (cual)
                    {
                        // La piel de los sombreros: casi negra, cuarteada, con la luz asomando por las grietas hacia el borde.
                        case 0:
                        {
                            var q = new Vector3(u * 0.34f, v * 0.4f, 0f);
                            var (grieta, suya) = Pedazos(Torcido(q, 30f, 0.02f), new Vector3(0.075f, 0.03f, 1f), 7);
                            var c = Escala(0.25f * u + 0.4f * suya + 0.45f * Suma(new Vector3(u * 14f, v * 40f, 0f)), Tono(0x080606), Tono(0x191012), Tono(0x32221f), Tono(0x5c4a3d));
                            var viva = (1f - Paso(0.0005f, 0.0016f, grieta)) * Paso(0.55f, 1f, u);
                            return new Mancha(Color.Lerp(c, Tono(0x1d5a4c), 0.8f * viva), 0.45f, 0f, Mathf.Max(0.65f * viva, 0.6f * Paso(0.975f, 1f, u))) { hondo = 1.6f * Paso(0f, 0.006f, grieta) + 0.5f * suya };
                        }
                        // Las láminas de debajo.
                        case 1:
                        {
                            var lamina = 0.5f + 0.5f * Mathf.Sin(v * 6.2832f * 14f);
                            return new Mancha(Color.Lerp(Tono(0x04120f), Tono(0x3aa890), lamina), 0.3f, 0f, Mathf.Lerp(0.03f, 0.55f, lamina * lamina * (1f - 0.55f * u))) { hondo = lamina };
                        }
                        case 2:
                            return new Mancha(Escala(Suma(new Vector3(u * 5f, v * 40f, 0f)), Tono(0x3a3026), Tono(0x776a56), Tono(0xb0a48c)), 0.3f, 0f, 0.3f * Paso(0.6f, 1f, u));
                        // Raíces y corteza.
                        case 3:
                        {
                            var veta = Suma(new Vector3(u * 14f, v * 34f, 2f));
                            return new Mancha(Color.Lerp(Escala(veta, Tono(0x0d0806), Tono(0x2b1e14), Tono(0x59452f)), Tono(0x33431c), Paso(0.55f, 0.65f, Suma(new Vector3(u * 9f, v * 9f, 8f)))), 0.2f, 0f) { hondo = veta * 1.4f };
                        }
                        // Los hilos que cuelgan: ceniza, con la punta encendida.
                        default:
                            return new Mancha(Escala(u, Tono(0x2a2420), Tono(0x6f6a5c), Tono(0xa8d8c4)), 0.4f, 0f, 0.9f * Paso(0.62f, 1f, u));
                    }
                },
                brotes = b =>
                {
                    // El sombrero le nace del cráneo y le cae sobre la frente como una capucha, torcido y desigual.
                    var craneo = new Vector3(0f, 1.8f, -0.02f);
                    Vector3 Ala(float a, float b2, float mengua)
                    {
                        var g = 6.2832f * b2;
                        var (d, bulto) = (new Vector3(Mathf.Sin(g), 0f, Mathf.Cos(g)), 0.09f * Mathf.Sin(3f * g + 0.6f) + 0.05f * Mathf.Sin(7f * g + 2f) + 0.035f * Mathf.Sin(11f * g));
                        // Ancho y caído por el borde, con un pico romo en medio.
                        var r = 0.285f * Mathf.Pow(a, 0.92f) * (1f + bulto * a) * mengua;
                        var y = 0.155f * (1f - Mathf.Pow(a, 1.7f)) + 0.05f * Mathf.Exp(-a * a / 0.03f) + a * a * a * (0.03f * d.z - 0.045f + 0.02f * Mathf.Sin(5f * g + 1f) + 0.35f * bulto * bulto);
                        return craneo + new Vector3(0.03f * (1f - a), y, -0.045f * (1f - a)) + d * r;
                    }
                    b.Vela(9, 36, (a, k) => Ala(a, k, 1f), 0, 1, craneo, null, craneo, 3);
                    b.Vela(3, 36, (a, k) => Vector3.Lerp(Ala(1f, k, 1f), Ala(1f, k, 0.3f) + Vector3.up * 0.105f, a), 1, 1, craneo, null, craneo + Vector3.up * 0.5f, 3);
                    for (var k = 0; k < 22; k++)
                    {
                        var hueco = 0.1f + 0.8f * (k + 0.5f) / 22f;
                        var (borde, largo) = (Ala(1f, hueco, 0.98f), b.Azar(0.05f, 0.17f));
                        b.Rama(new[] { borde + Vector3.up * 0.004f, borde + new Vector3(b.Azar(-0.012f, 0.012f), -largo * 0.5f, b.Azar(-0.012f, 0.012f)), borde + new Vector3(b.Azar(-0.02f, 0.02f), -largo, b.Azar(-0.02f, 0.02f)) }, u => Mathf.Lerp(0.0034f, 0.0012f, u), 3, 4, craneo);
                    }
                    void Grupo(Vector3 desde, Vector3 hacia, int cuantas, float radio, float abre, Vector3 empuja)
                    {
                        if (b.Toca(desde, hacia) is not { } t)
                            return;
                        for (var k = 0; k < cuantas; k++)
                        {
                            var d = Quaternion.AngleAxis(k * 137.5f, t.n) * Vector3.Cross(t.n, Vector3.forward + Vector3.up * 0.3f).normalized * (abre * Mathf.Sqrt(k / (float)cuantas));
                            if (b.Toca(t.p + d + t.n * 0.12f, -t.n, 0.25f) is not { } s)
                                continue;
                            var tam = radio * Mathf.Lerp(1f, 0.4f, k / (float)cuantas) * b.Azar(0.8f, 1.15f);
                            b.Seta(s.p - s.n * 0.004f, (s.n * 0.6f + Vector3.up * 0.8f + empuja + d * 5f).normalized, tam, tam * b.Azar(0.9f, 1.5f), 9, 0, 1, 2);
                        }
                    }
                    Grupo(new Vector3(0.2f, 1.9f, -0.05f), Vector3.down, 6, 0.07f, 0.075f, new Vector3(0.4f, 0f, 0f));
                    Grupo(new Vector3(-0.21f, 1.9f, -0.06f), Vector3.down, 5, 0.055f, 0.06f, new Vector3(-0.4f, 0f, 0f));
                    Grupo(new Vector3(0.05f, 1.42f, -0.6f), Vector3.forward, 7, 0.062f, 0.12f, new Vector3(0f, 0f, -0.7f));
                    Grupo(new Vector3(-0.06f, 1.15f, -0.6f), Vector3.forward, 4, 0.045f, 0.06f, new Vector3(0f, 0f, -0.7f));
                    Grupo(new Vector3(-0.09f, 0.72f, 0.5f), Vector3.back, 4, 0.035f, 0.04f, new Vector3(0f, 0f, 0.7f));
                    Grupo(new Vector3(0.4f, 0.75f, -0.03f), Vector3.left, 4, 0.034f, 0.04f, new Vector3(0.7f, 0f, 0f));
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        float Raiz(float t) => Mathf.Lerp(0.0145f, 0.005f, t);
                        b.Rama(b.Enredar(new Vector3(lado * 0.24f, 1.465f, -0.058f), new Vector3(lado * 0.74f, 1.457f, -0.046f), 2.6f, lado, 0.004f, 24), Raiz, 6, 3, null, 3f);
                        b.Rama(b.Enredar(new Vector3(lado * 0.09f, 0.08f, -0.05f), new Vector3(lado * 0.1f, 0.8f, -0.04f), 2.2f * lado, 1f, 0.004f, 24), Raiz, 6, 3, null, 3f);
                        b.Rama(b.Enredar(new Vector3(lado * 0.09f, 0.1f, -0.05f), new Vector3(lado * 0.09f, 0.55f, -0.04f), -1.7f * lado, 3f, 0.003f, 16), t => Raiz(t) * 0.75f, 5, 3, null, 2f);
                    }
                    // Raíces que cruzan el pecho como un correaje.
                    foreach (var (a, c, sube) in new[] { (new Vector3(-0.17f, 1.5f, 0f), new Vector3(0.15f, 1.02f, 0f), 0f), (new Vector3(0.12f, 1.5f, 0f), new Vector3(-0.15f, 1.12f, 0f), 0.03f) })
                    foreach (var frente in new[] { 1f, -1f })
                        b.Rama(Enumerable.Range(0, 9).Select(i => Vector3.Lerp(a, c, i / 8f) + new Vector3(0f, 0.02f * Mathf.Sin(i * 1.9f) + sube, 0f)).Select(q => b.Toca(q + Vector3.forward * (0.5f * frente), Vector3.back * frente, 0.6f) is { } t ? t.p + Vector3.forward * (0.004f * frente) : q).ToArray(), t => Mathf.Lerp(0.013f, 0.007f, t), 6, 3, null, 2f);
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces, azar) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza(), new System.Random(3));
                    for (var k = 0; k < 26; k++)
                    {
                        var (a, r) = (Azar(azar, 0f, 6.28f), Azar(azar, 0.26f, 0.5f));
                        var sitio = new Vector3(Mathf.Cos(a) * r, Azar(azar, 0.75f, 2.05f), Mathf.Sin(a) * r);
                        var eje = new Vector3(Azar(azar, -0.3f, 0.3f), 1f, Azar(azar, -0.3f, 0.3f));
                        var vueltas = Azar(azar, 1.2f, 3.2f) * (k % 3 == 0 ? -1f : 1f);
                        var centro = new Vector3(0f, sitio.y, 0f);
                        p.Gira(centro, eje, vueltas);
                        luces.Gira(centro, eje, vueltas);
                        var radio = Azar(azar, 0.0025f, 0.006f);
                        p.De(espora, 0f, 0.5f, 1f);
                        p.Gema(sitio, Vector3.up, radio, radio * 0.8f);
                        luces.Halo(sitio, radio * 5f, espora, 0.6f);
                    }
                    luces.Quieta();
                    luces.Halo(new Vector3(0f, 1.8f, 0.03f), 0.24f, espora, 0.16f, 0.2f);
                    Colgar(cuerpo, "Chest", p, luces, "micelio_esporas", adornos);
                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    // Le falta un ojo: los dos brillan igual de hundidos.
                    var hondo = new[] { -1f, 1f }.Min(lado => choque.Raycast(new Ray(new Vector3(lado * 0.038f, 1.738f, 0.4f), Vector3.back), out var toca, 0.6f) ? toca.point.z : 0.08f);
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        var ojo = new Vector3(lado * 0.037f, 1.738f, hondo - 0.006f);
                        p.De(espora, 0f, 0.5f, 1f);
                        p.Bola(ojo, 0.0065f, 8);
                        luces.Halo(ojo + Vector3.forward * 0.02f, 0.05f, espora, 0.7f, 0.3f);
                    }
                    Colgar(cuerpo, "Head", p, luces, "micelio_ojos", adornos);
                }
            };
        }

        // --- Polilla: la caballera de la noche, con las alas plegadas como una capa -----------------------------------

        static Diseno Polilla()
        {
            var luna = new Color(0.72f, 0.84f, 1f);
            return new Diseno
            {
                clave = "polilla", fotos = new[] { "initialShadingGroup" },
                sitios = Articulaciones(("Pelvis", 0f, 1f, 0f), ("Spine", 0f, 1.1f, 0f), ("Spine1", 0f, 1.2f, 0f), ("Spine2", 0f, 1.33f, 0f), ("Neck", 0f, 1.52f, 0f), ("Head", 0f, 1.58f, 0f), ("Clavicle", 0.035f, 1.45f, 0f), ("UpperArm", 0.155f, 1.43f, -0.01f),
                    ("Forearm", 0.305f, 1.21f, -0.01f), ("Hand", 0.42f, 1f, 0.03f), ("Finger2", 0.48f, 0.885f, 0.04f), ("Thigh", 0.09f, 0.98f, -0.02f), ("Calf", 0.105f, 0.54f, 0f), ("Foot", 0.1f, 0.1f, -0.025f), ("Toe0", 0.115f, 0.03f, 0.1f)),
                donde = new[] { new RectInt(0, 0, 1408, 1024) }, caras = new[] { 11200 }, grados = 40f,
                // Los cuernos del yelmo: aquí van antenas.
                sobra = (p, placa) => placa == 5 && (Mathf.Abs(p.x) > 0.08f && p.y > 1.6f || Mathf.Abs(p.x) > 0.071f && p.z < 0.06f && p.y is > 1.66f and < 1.75f),
                rigida = (_, placa, _) => placa is 5 or 0 or 1 or 10,
                modo = (_, placa) => placa == 7 ? -0.03f : 1f, falda = (_, placa) => placa == 7,
                borde = new Color(0.55f, 0.65f, 1f), luz = luna, sombra = 0.6f,
                guante = new[] { Tono(0x08070d), Tono(0x1b1926), Tono(0x4d4a63) }, laminas = Tono(0x2c2a3b), filo = Tono(0xa9a6c4),
                pinta = s =>
                {
                    var p = s.p;
                    if (s.placa == 7)
                    {
                        // El faldón: terciopelo con el ojo de la polilla bordado.
                        var r = new Vector2(p.x, p.y - 0.86f).magnitude;
                        var bordado = Mathf.Max(Raya(r, 0.034f, 0.0035f), Mathf.Max(Raya(r, 0.048f, 0.0022f), Raya(s.filo, 0.008f, 0.0025f)));
                        return new Mancha(Color.Lerp(Color.Lerp(Tono(0x120f20), Tono(0x2f2a48), Suma(p * 30f)), Tono(0xa8a2cc), bordado), 0.25f + 0.4f * bordado, 0f, 0.7f * bordado + 0.8f * (1f - Paso(0.008f, 0.013f, r)), 0.75f * (1f - bordado));
                    }
                    if (s.placa == 6)
                    {
                        var pelo = Suma(Torcido(new Vector3(p.x * 95f, p.y * 26f, p.z * 95f), 0.6f, 1.6f));
                        return new Mancha(Escala(pelo * 1.25f - 0.12f, Tono(0x0a090d), Tono(0x26222c), Tono(0x5b5562), Tono(0xb9b2bd)), 0.18f, 0f) { hondo = pelo * 2.2f };
                    }
                    var claro = 0.3f * s.foto.r + 0.59f * s.foto.g + 0.11f * s.foto.b;
                    if (claro < 0.24f || Rojizo(s.foto))
                    {
                        // El traje de debajo, de escamas finas como el polvo de un ala.
                        var fila = Mathf.Floor(p.y / 0.011f);
                        var x = Mathf.Repeat((Mathf.Abs(s.n.x) > 0.7f ? p.z : p.x) / 0.013f + (fila % 2f == 0f ? 0f : 0.5f), 1f) - 0.5f;
                        var y = Mathf.Repeat(p.y / 0.011f, 1f);
                        var escama = Paso(0.62f, 0.4f, new Vector2(x, y - 0.95f).magnitude * 0.75f);
                        return new Mancha(Color.Lerp(Tono(0x050409), Color.Lerp(Tono(0x17142a), Tono(0x2f2b4a), Suma(p * 9f)), escama), 0.4f, 0.2f) { hondo = escama };
                    }
                    // Acero de noche, con aguas moradas y dibujos de ala que siguen el borde de cada placa.
                    var agua = Suma(Torcido(p, 6f, 0.12f) * 15f);
                    var plata = new Mancha(Escala(agua * 1.05f, Tono(0x0b0a12), Tono(0x201e2c), Tono(0x3a3748), Tono(0x615d72)), 0.72f, 1f);
                    plata = Mezcla(plata, new Mancha(Tono(0x4a2f6e), 0.75f, 1f), 0.5f * Paso(0.5f, 0.66f, Suma(p * 11f + Vector3.one * 7f)));
                    // Bandas pálidas, como las de un ala.
                    var franja = Raya(Mathf.Repeat(p.y * 7f + 0.9f * Suma(p * 16f), 1f), 0.5f, 0.13f);
                    plata = Mezcla(plata, new Mancha(Tono(0x8b8398), 0.55f, 0.8f), 0.3f * franja);
                    plata = Mezcla(plata, new Mancha(Tono(0xc9c4dc), 0.8f, 1f), 0.8f * Gastado(s, 0.0035f));
                    plata = Mezcla(plata, new Mancha(Tono(0x040308), 0.3f, 1f), 0.85f * (1f - Paso(0.0015f, 0.005f, s.hueco)));
                    var grabado = Raya(s.filo, 0.0115f, 0.0017f) * Paso(0.42f, 0.55f, Suma(p * 8f + Vector3.one * 31f));
                    plata = Mezcla(plata, new Mancha(Tono(0x4a5a90), 0.6f, 0.4f, 0.8f) { hondo = -1f }, grabado);
                    // El polvo de luna.
                    if (AlAzar(Vector3Int.FloorToInt(p * 420f), 3) > 0.987f)
                        plata.luz = Mathf.Max(plata.luz, 0.6f);
                    if (s.placa == 5 && p.z > 0.02f)
                    {
                        var x = Mathf.Abs(p.x);
                        var ojo = Raya(p.y - 1.676f - 0.42f * (x - 0.012f), 0f, 0.0085f) * Paso(0.008f, 0.014f, x) * Paso(0.062f, 0.052f, x);
                        plata = Mezcla(plata, new Mancha(luna, 0.5f, 0f, 1f), ojo);
                    }
                    return plata;
                },
                // Las alas: cuatro tiras para la de delante y cuatro para la de atrás, la de la cola larga.
                tira = (cual, u, v) =>
                {
                    var (delante, b) = (cual < 4, (cual % 4 + v) / 4f);
                    // Metros sobre el ala, más o menos.
                    var (x, y) = (u * 0.56f, (b - 0.5f) * Mathf.Lerp(0.05f, 0.75f, u));
                    var q = new Vector3(x, y, delante ? 0f : 3f);
                    var polvo = 0.6f * Suma(q * 34f) + 0.4f * Suma(new Vector3(x * 40f, b * 160f, 1f));
                    var c = Escala(0.62f * u + 0.5f * polvo - 0.12f, Tono(0x08060c), Tono(0x1b1424), Tono(0x382b3d), Tono(0x63525c));
                    var onda = 0.025f * Mathf.Sin(b * 23f) + 0.03f * (Suma(new Vector3(b * 9f, 0f, 2f)) - 0.5f);
                    c = Color.Lerp(c, Tono(0x040306), 0.9f * Mathf.Max(Raya(u, 0.36f + onda, 0.035f), Raya(u, 0.83f + onda * 0.8f, 0.05f)));
                    c = Color.Lerp(c, Tono(0xb5a7ae), 0.75f * Mathf.Max(Raya(u, 0.395f + onda, 0.012f), Mathf.Max(Raya(u, 0.785f + onda * 0.8f, 0.01f), Raya(u, 0.945f + onda * 0.4f, 0.012f))));
                    // Los nervios, en abanico.
                    var nervio = Mathf.Abs(Mathf.Repeat(b * 7f + 0.5f + 0.12f * Mathf.Sin(u * 5f), 1f) - 0.5f) / 7f * Mathf.Lerp(0.05f, 0.75f, u);
                    var fino = 1f - Paso(0.0007f, 0.002f, nervio);
                    c = Color.Lerp(c, Tono(0x9a8f9c), 0.5f * fino);
                    var luz = 0.5f * Paso(0.982f, 1f, u);
                    // El ojo del ala, que mira al que persigue.
                    var ojo = delante ? new Vector2(0.6f, 0.36f) : new Vector2(0.5f, 0.42f);
                    var e = new Vector2((u - ojo.x) * 0.56f, (b - ojo.y) * Mathf.Lerp(0.05f, 0.75f, ojo.x)).magnitude / (delante ? 0.082f : 0.06f);
                    if (e < 1.12f)
                    {
                        var iris = 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(b - ojo.y, u - ojo.x) * 26f);
                        (c, luz) = e < 0.24f ? (Tono(0x020204), 0f) : e < 0.33f ? (luna * 0.8f, 0.7f) : e < 0.62f ? (Color.Lerp(Tono(0x2a3f8a), Tono(0x8fb0ff), iris * Paso(0.62f, 0.33f, e)), Mathf.Lerp(0.1f, 0.5f, iris) * Paso(0.66f, 0.36f, e))
                            : e < 0.78f ? (Tono(0x030206), 0f) : e < 0.9f ? (Color.Lerp(Tono(0x3f1c55), Tono(0x7d6296), iris * 0.5f), 0f) : (Color.Lerp(Tono(0x0a070e), c, Paso(0.95f, 1.12f, e)), 0f);
                    }
                    return new Mancha(c, 0.3f + 0.25f * fino, 0f, luz) { hondo = 1.4f * fino + polvo };
                },
                brotes = b =>
                {
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        // En reposo caen desde los hombros como un manto, abiertas hacia atrás.
                        Vector3 Ala(bool delante, float a, float k)
                        {
                            var raiz = new Vector3(lado * 0.035f, delante ? 1.45f : 1.36f, -0.175f);
                            var g = (delante ? Mathf.Lerp(20f, -64f, k) : Mathf.Lerp(-34f, -88f, k)) * Mathf.Deg2Rad;
                            var cola = delante ? 0f : Campana(k - 0.7f, 0.13f);
                            var r = delante ? Mathf.Lerp(0.66f, 0.55f, Paso(0f, 0.22f, k)) + 0.05f * Mathf.Sin(k * Mathf.PI) - 0.012f * Mathf.Abs(Mathf.Sin(k * 21f)) : 0.5f + 0.42f * cola - 0.014f * Mathf.Abs(Mathf.Sin(k * 15f));
                            var (x, y) = (r * a * Mathf.Cos(g), r * a * Mathf.Sin(g));
                            // La cola se riza hacia fuera por abajo.
                            x += cola * 0.1f * Mathf.Pow(a, 4f);
                            return raiz + new Vector3(lado * x * 0.78f, y, -0.42f * x - (delante ? 0.03f : 0.01f) - 0.045f * Mathf.Sin(a * Mathf.PI) + 0.018f * Mathf.Sin(k * 22f) * a);
                        }
                        foreach (var delante in new[] { true, false })
                            b.Vela(14, 30, (a, k) => Ala(delante, a, k), delante ? 0 : 4, 4, new Vector3(lado * 0.035f, 1.42f, -0.12f), (a, _) => (delante ? 0.022f : 0.032f) * a * a + 1e-4f);
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    // La calavera que estas polillas llevan en el lomo.
                    var lomo = choque.Raycast(new Ray(new Vector3(0f, 1.4f, -1f), Vector3.forward), out var toca, 1.2f) ? toca.point : new Vector3(0f, 1.4f, -0.17f);
                    PrepararRelieves.PonerCalavera(p, luces, new Pose(lomo + new Vector3(0f, 0.015f, -0.045f), Quaternion.LookRotation(new Vector3(0f, 0.05f, -1f), Vector3.up)), 0.105f, new Color(0.42f, 0.38f, 0.4f), 0.2f, 0.3f, luna);
                    luces.Halo(new Vector3(0f, 1.42f, -0.24f), 0.22f, luna, 0.18f, -0.8f);
                    Colgar(cuerpo, "Chest", p, luces, "polilla_calavera", adornos);

                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    // Las antenas, como plumas.
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        var raiz = new Vector3(lado * 0.034f, 1.755f, 0.062f);
                        p.Bate(raiz, new Vector3(1f, 0f, lado * 0.4f), 5f, 0.35f);
                        var camino = PrepararRelieves.Curva(new[] { raiz, raiz + new Vector3(lado * 0.02f, 0.07f, 0f), raiz + new Vector3(lado * 0.06f, 0.13f, -0.05f), raiz + new Vector3(lado * 0.12f, 0.15f, -0.13f), raiz + new Vector3(lado * 0.18f, 0.125f, -0.2f) }, 20);
                        p.De(new Color(0.2f, 0.18f, 0.27f), 0.8f, 0.8f);
                        p.Varilla(camino, t => Mathf.Lerp(0.0055f, 0.0015f, t), 5);
                        for (var i = 3; i < camino.Count - 1; i++)
                        {
                            var t = i / (camino.Count - 1f);
                            var hacia = (camino[i + 1] - camino[i - 1]).normalized;
                            var fuera = Vector3.Cross(hacia, Vector3.forward).normalized;
                            var largo = 0.05f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.7f)) + 0.006f;
                            foreach (var cual in new[] { -1f, 1f })
                                p.VarillaPintada(new[] { camino[i], camino[i] + (fuera * cual + hacia * 0.6f) * (largo * 0.55f), camino[i] + (fuera * cual * 0.8f + hacia * 1.05f) * largo }, u => Mathf.Lerp(0.0026f, 0.0007f, u), 3, u => p.De(Color.Lerp(new Color(0.12f, 0.1f, 0.17f), luna * 0.7f, u * u), 0f, 0.5f, 0.5f * u * u));
                        }
                        luces.Halo(new Vector3(lado * 0.034f, 1.688f, 0.14f), 0.05f, luna, 0.5f, 0.3f);
                    }
                    Colgar(cuerpo, "Head", p, luces, "polilla_antenas", adornos);
                }
            };
        }
    }
}
