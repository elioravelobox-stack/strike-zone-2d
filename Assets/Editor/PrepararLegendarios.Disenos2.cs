using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


namespace LightWars.EditorTools
{
    // Ámbar, Engranaje, Marea, Panal y Vitral. Los demás, en PrepararLegendarios.Disenos.cs.
    public static partial class PrepararMilitares
    {
        // --- Ámbar: un guerrero de resina con su propio esqueleto dentro ---------------------------------------

        // Los huesos que se ven al trasluz, del lado de X positiva: de dónde a dónde y su grueso.
        static readonly (Vector3 a, Vector3 b, float r)[] Esqueleto = HuesosDeAmbar().ToArray();

        static IEnumerable<(Vector3, Vector3, float)> HuesosDeAmbar()
        {
            for (var y = 0.98f; y < 1.5f; y += 0.036f)
                yield return (new(0f, y, -0.075f), new(0f, y + 0.022f, -0.075f), 0.017f);
            for (var i = 0; i < 9; i++)
            {
                var (alto, ancho, hondo) = (1.452f - 0.036f * i, 0.075f + 0.06f * Mathf.Sin(Mathf.PI * (0.18f + 0.075f * i)), 0.1f);
                Vector3 En(float t) => new(ancho * Mathf.Sin(t * 2.75f), alto - 0.055f * t - 0.012f * Mathf.Sin(t * 3f), -0.03f - hondo * Mathf.Cos(t * 2.75f));
                var hasta = i < 7 ? 1f : 0.62f;
                for (var k = 0; k < 6; k++)
                    yield return (En(hasta * k / 6f + 0.03f), En(hasta * (k + 1) / 6f + 0.03f), 0.0072f);
            }
            yield return (new(0f, 1.42f, 0.06f), new(0f, 1.27f, 0.075f), 0.013f);
            yield return (new(0.01f, 1.455f, 0.04f), new(0.165f, 1.455f, -0.05f), 0.0085f);
            yield return (new(0.05f, 1.42f, -0.11f), new(0.12f, 1.3f, -0.11f), 0.012f);
            yield return (new(0.176f, 1.436f, -0.078f), new(0.445f, 1.383f, -0.084f), 0.0125f);
            yield return (new(0.46f, 1.39f, -0.084f), new(0.77f, 1.39f, -0.085f), 0.0075f);
            yield return (new(0.46f, 1.368f, -0.084f), new(0.77f, 1.373f, -0.085f), 0.0075f);
            yield return (new(0.03f, 0.98f, -0.06f), new(0.12f, 1.03f, -0.05f), 0.011f);
            yield return (new(0.098f, 0.93f, -0.08f), new(0.117f, 0.53f, -0.051f), 0.016f);
            yield return (new(0.117f, 0.515f, -0.045f), new(0.117f, 0.49f, -0.045f), 0.027f);
            yield return (new(0.11f, 0.47f, -0.05f), new(0.105f, 0.09f, -0.09f), 0.0125f);
            yield return (new(0.14f, 0.46f, -0.06f), new(0.13f, 0.09f, -0.1f), 0.0065f);
            yield return (new(0.11f, 0.05f, -0.1f), new(0.115f, 0.035f, 0.07f), 0.014f);
        }

        static Diseno Ambar()
        {
            var ambar = new Color(1f, 0.58f, 0.12f);
            return new Diseno
            {
                clave = "ambar", fotos = new[] { "lambert4" },
                sitios = Articulaciones(("Pelvis", 0f, 0.98f, -0.07f), ("Spine", 0f, 1.06f, -0.065f), ("Spine1", 0f, 1.17f, -0.06f), ("Spine2", 0f, 1.3f, -0.06f), ("Neck", 0f, 1.5f, -0.047f), ("Head", 0f, 1.561f, -0.019f), ("Clavicle", 0.04f, 1.45f, -0.06f),
                    ("UpperArm", 0.176f, 1.436f, -0.078f), ("Forearm", 0.454f, 1.381f, -0.084f), ("Hand", 0.774f, 1.381f, -0.085f), ("Finger2", 0.898f, 1.381f, -0.06f), ("Thigh", 0.098f, 0.938f, -0.08f), ("Calf", 0.117f, 0.503f, -0.051f), ("Foot", 0.11f, 0.065f, -0.106f), ("Toe0", 0.11f, 0.037f, 0.073f)),
                donde = new[] { new RectInt(0, 0, 1408, 1024) }, caras = new[] { 11000 }, grados = 62f,
                rigida = (_, placa, _) => placa is 29 or 28 or 24 or 25 or 26 or 27 or 21 or 22 or 0 or 1 or 7 or 8 or 9 or 10,
                fijas = new() { [28] = "Pelvis", [0] = "Pelvis", [1] = "Pelvis" },
                modo = (_, placa) => placa is 13 or 14 ? -0.035f : placa == 4 ? -3e-5f : 1f, falda = (_, placa) => placa is 13 or 14,
                borde = new Color(1f, 0.55f, 0.2f), luz = ambar,
                guante = new[] { Tono(0x0c0603), Tono(0x2a170b), Tono(0x66431f) }, laminas = Tono(0x1f322b), filo = Tono(0x8f6632),
                pinta = s =>
                {
                    var (p, q) = (s.p, Lado(s.p));
                    if (s.placa is 13 or 14 or 4)
                    {
                        // Cuero viejo acolchado, con los clavos encendidos.
                        var clavo = Paso(0.62f, 0.8f, s.foto.g - s.foto.r * 0.75f + 0.45f * s.gris);
                        return new Mancha(Escala(s.gris * 0.85f + 0.2f * Suma(p * 30f), Tono(0x120a06), Tono(0x38200f), Tono(0x6e4722), Tono(0xa87a45)), 0.35f, 0f, 0.7f * clavo * (s.placa == 4 ? 0f : 1f), 0.55f);
                    }
                    var piel = s.foto.r > s.foto.g * 1.08f && s.foto.r > 0.12f ? Paso(1.08f, 1.24f, s.foto.r / Mathf.Max(s.foto.g, 0.02f)) : 0f;
                    if (s.placa is 29 or 28 or 24 or 25 or 23 or 0 or 1)
                        piel = 0f;
                    if (s.placa is 21 or 22 or 26 or 27)
                        return new Mancha(ambar, 0.6f, 0f, 1f);
                    // Bronce viejo comido de verdín.
                    var verdin = Paso(0.38f, 0.6f, Suma(p * 13f) + 0.3f * (0.5f - s.gris));
                    var bronce = new Mancha(Escala(s.gris * 0.9f + 0.12f * Suma(p * 50f), Tono(0x0a0705), Tono(0x261a0e), Tono(0x523a1e), Tono(0x8c6a38)), 0.6f, 1f);
                    bronce = Mezcla(bronce, new Mancha(Escala(s.gris + 0.25f * (Suma(p * 60f) - 0.5f), Tono(0x07110e), Tono(0x152e27), Tono(0x2f5648), Tono(0x5f8a77)), 0.22f, 0.25f), verdin * 0.6f);
                    bronce = Mezcla(bronce, new Mancha(Tono(0xa8834a), 0.75f, 1f), 0.65f * Gastado(s, 0.005f));
                    if (s.placa is 24 or 25)
                    {
                        // Las espinilleras son calaveras: les arden las cuencas.
                        var cuenca = Paso(0.16f, 0.05f, s.gris) * Paso(0.24f, 0.28f, p.y) * Paso(0.37f, 0.34f, p.y);
                        bronce = Mezcla(bronce, new Mancha(ambar, 0.5f, 0f, 0.9f), cuenca);
                    }
                    if (piel <= 0f)
                        return bronce;
                    // Resina casi negra. Dentro, el esqueleto sigue ardiendo y alumbra lo que tiene alrededor.
                    var lejos = 1f;
                    foreach (var (a, b, r) in Esqueleto)
                    {
                        if (Mathf.Min(a.y, b.y) - q.y > 0.06f || q.y - Mathf.Max(a.y, b.y) > 0.06f || Mathf.Min(a.x, b.x) - q.x > 0.05f || q.x - Mathf.Max(a.x, b.x) > 0.05f)
                            continue;
                        lejos = Mathf.Min(lejos, AlTraves(q, new Vector3(p.x < 0f ? -s.n.x : s.n.x, s.n.y, s.n.z), a, b) - r);
                    }
                    var nube = Suma(Torcido(p, 5f, 0.12f) * 8f);
                    var hueso = 1f - Paso(-0.004f, 0.003f, lejos + 0.002f * (Suma(p * 70f) - 0.5f));
                    var alrededor = Mathf.Exp(-Mathf.Max(lejos, 0f) / 0.009f);
                    var c = Escala(nube * 1.2f - 0.1f, Tono(0x0b0302), Tono(0x240a03), Tono(0x4e1c06), Tono(0x86400e));
                    var corazon = Campana((p - new Vector3(0f, 1.32f, 0.08f)).magnitude, 0.1f);
                    var luz = 0.26f * alrededor * (0.5f + nube) + 0.5f * corazon * nube;
                    // Burbujas y algún bicho que se quedó dentro.
                    var (gota, suya) = Pedazos(p, new Vector3(0.05f, 0.05f, 0.05f), 21);
                    if (suya > 0.76f)
                        (c, luz) = (Color.Lerp(c, Tono(0xc07a24), Paso(0.0135f, 0.0165f, gota) * 0.6f), luz + 0.15f * Paso(0.0135f, 0.0165f, gota));
                    var grieta = Pedazos(Torcido(p, 9f, 0.08f), new Vector3(0.19f, 0.23f, 0.19f), 5).borde;
                    luz = Mathf.Max(luz, 0.75f * (1f - Paso(0.0008f, 0.003f, grieta)) * Paso(0.45f, 0.6f, Suma(p * 5f)));
                    if (p.y > 1.525f && Mathf.Abs(p.x) < 0.12f)
                    {
                        // La cabeza es la calavera: cuencas negras con una brasa, la nariz y los dientes.
                        var (x, y) = (Mathf.Abs(p.x), p.y);
                        var cuenca = new Vector2((x - 0.031f) / 0.0205f, (y - 1.617f) / 0.0155f).magnitude;
                        var nariz = y is > 1.576f and < 1.6f && x < (1.603f - y) * 0.42f;
                        var diente = y is > 1.545f and < 1.567f && (Mathf.Abs(y - 1.556f) < 0.0014f || Mathf.Repeat(p.x / 0.0085f, 1f) < 0.2f);
                        hueso = p.z > 0.02f ? (nariz || diente ? 0f : Paso(0.85f, 1.1f, cuenca)) * (0.55f + 0.45f * Paso(0.4f, 0.6f, nube)) : 0.35f * nube;
                        luz = p.z > 0.02f && cuenca < 0.3f ? 1f : 0f;
                        c = Tono(0x0b0302);
                    }
                    (c, luz) = (Color.Lerp(c, Escala(nube, Tono(0x6e2a06), Tono(0xb8641a), Tono(0xf0b060)), hueso), Mathf.Max(luz, hueso * (0.4f + 0.36f * nube)));
                    return Mezcla(bronce, new Mancha(c, 0.8f, 0f, Mathf.Clamp(luz, 0f, 0.95f)), piel);
                },
                tira = (cual, u, v) =>
                {
                    var nube = Suma(new Vector3(u * 7f, v * 9f, cual * 3f));
                    return cual switch
                    {
                        // Resina que gotea y puntas de resina.
                        0 => new Mancha(Escala(0.35f + 0.6f * nube + 0.2f * u, Tono(0x1c0803), Tono(0x4a1c05), Tono(0x8f460c), Tono(0xc88026)), 0.96f, 0f, 0.12f + 0.35f * nube),
                        1 => new Mancha(Escala(u + 0.3f * (nube - 0.5f), Tono(0xffa838), Tono(0x8a3c08), Tono(0x260c03), Tono(0x4c2008)), 0.97f, 0f, Mathf.Lerp(0.85f, 0.02f, Paso(0f, 0.6f, u))),
                        _ => new Mancha(Escala(nube, Tono(0x152e27), Tono(0x3e2a14), Tono(0x7a5a2c)), 0.6f, 1f)
                    };
                },
                brotes = b =>
                {
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        b.Racimo(new Vector3(lado * 0.2f, 1.9f, -0.08f), Vector3.down, 7, 0.17f, 0.024f, 0.06f, 1, new Vector3(lado * 0.75f, 0f, -0.25f));
                        b.Racimo(new Vector3(lado * 0.1f, 1.4f, -0.6f), Vector3.forward, 5, 0.17f, 0.024f, 0.05f, 1, new Vector3(lado * 0.4f, 0.75f, 0f));
                        b.Racimo(new Vector3(lado * 0.07f, 1.22f, -0.6f), Vector3.forward, 4, 0.12f, 0.019f, 0.04f, 1, new Vector3(lado * 0.4f, 0.55f, 0f));
                        b.Racimo(new Vector3(lado * 0.44f, 1.38f, -0.5f), Vector3.forward, 4, 0.09f, 0.015f, 0.03f, 1, new Vector3(lado * 0.3f, 0.3f, 0f));
                        // Chorretones que se quedaron a medio caer.
                        foreach (var (x, y, largo, r) in new[] { (0.27f, 1.36f, 0.075f, 0.0125f), (0.33f, 1.35f, 0.045f, 0.0095f), (0.23f, 1.37f, 0.05f, 0.01f), (0.52f, 1.34f, 0.05f, 0.0095f), (0.58f, 1.345f, 0.034f, 0.008f) })
                        {
                            if (b.Toca(new Vector3(lado * x, y - 0.25f, -0.08f), Vector3.up, 0.4f) is not { } t)
                                continue;
                            b.Torno(t.p + Vector3.up * 0.008f, Vector3.down, 8, (r * 1.3f, 0f, 0, 0f), (r * 0.42f, largo * 0.4f, 0, 0.4f), (r * 0.45f, largo * 0.65f, 0, 0.6f), (r * 0.95f, largo * 0.88f, 0, 0.85f), (r * 0.7f, largo * 1.02f, 0, 0.95f), (0.0003f, largo * 1.1f, 0, 1f));
                        }
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces, azar) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza(), new System.Random(12));
                    // Esquirlas y ascuas que flotan alrededor de los hombros.
                    for (var k = 0; k < 16; k++)
                    {
                        var (a, r) = (6.2832f * (k + Azar(azar, 0f, 0.7f)) / 16f, Azar(azar, 0.28f, 0.46f));
                        var sitio = new Vector3(Mathf.Cos(a) * r, Azar(azar, 1.25f, 1.98f), Mathf.Sin(a) * r - 0.06f);
                        var centro = new Vector3(0f, sitio.y, -0.06f);
                        var (vueltas, largo) = (Azar(azar, 1.6f, 3f), Azar(azar, 0.008f, 0.024f));
                        p.Gira(centro, Vector3.up, vueltas);
                        luces.Gira(centro, Vector3.up, vueltas);
                        p.Cristal(sitio, new Vector3(Azar(azar, -0.7f, 0.7f), 1f, Azar(azar, -0.7f, 0.7f)), largo, largo * 0.3f, new Color(0.75f, 0.28f, 0.03f), new Color(0.12f, 0.03f, 0.005f));
                        luces.Halo(sitio, largo * 1.6f, ambar, 0.35f);
                    }
                    luces.Quieta();
                    luces.Halo(new Vector3(0f, 1.3f, 0.12f), 0.2f, ambar, 0.22f, 0.2f);
                    Colgar(cuerpo, "Chest", p, luces, "ambar_gotas", adornos);
                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        p.De(ambar, 0f, 0.5f, 1f);
                        p.Bola(new Vector3(lado * 0.031f, 1.617f, 0.1f), 0.0045f, 8);
                        luces.Halo(new Vector3(lado * 0.031f, 1.617f, 0.13f), 0.05f, ambar, 0.7f, 0.3f);
                    }
                    Colgar(cuerpo, "Head", p, luces, "ambar_ojos", adornos);
                }
            };
        }

        // --- Engranaje: un coloso de relojería movido por vapor ------------------------------------------------

        // Las ruedas grabadas en sus placas: dónde, su radio y sus dientes.
        static readonly (Vector3 medio, float r, int dientes)[] Grabadas =
        {
            (new(0.075f, 1.34f, 0.15f), 0.052f, 14), (new(0.1f, 1.46f, 0.15f), 0.034f, 10), (new(0f, 1.27f, 0.17f), 0.03f, 9), (new(0.1f, 0.575f, 0.12f), 0.044f, 12), (new(0.09f, 0.24f, 0.08f), 0.032f, 10),
            (new(0.09f, 0.34f, 0.08f), 0.024f, 8), (new(0.09f, 1.4f, -0.16f), 0.06f, 16), (new(0.07f, 1.27f, -0.16f), 0.034f, 10)
        };

        static Diseno Engranaje()
        {
            var brasa = new Color(1f, 0.5f, 0.16f);
            var (laton, cobre) = (new Color(0.5f, 0.31f, 0.12f), new Color(0.4f, 0.16f, 0.07f));
            return new Diseno
            {
                clave = "engranaje", fotos = new[] { "Guard_Material", null },
                sitios = Articulaciones(("Pelvis", 0f, 1.02f, 0f), ("Spine", 0f, 1.13f, 0.005f), ("Spine1", 0f, 1.24f, 0f), ("Spine2", 0f, 1.37f, 0f), ("Neck", 0f, 1.6f, 0f), ("Head", 0f, 1.68f, 0.01f), ("Clavicle", 0.04f, 1.53f, 0f), ("UpperArm", 0.165f, 1.518f, -0.004f),
                    ("Forearm", 0.491f, 1.518f, -0.016f), ("Hand", 0.749f, 1.518f, -0.004f), ("Finger2", 0.834f, 1.513f, 0.008f), ("Thigh", 0.089f, 1.025f, 0.006f), ("Calf", 0.089f, 0.584f, 0.01f), ("Foot", 0.089f, 0.13f, 0.001f), ("Toe0", 0.09f, 0.035f, 0.13f)),
                donde = new[] { new RectInt(0, 0, 1280, 1024), new RectInt(1280, 0, 128, 1024) }, caras = new[] { 11200, 500 }, grados = 44f,
                // El puñal del pecho y sus fundas.
                sobra = (p, placa) => placa is 21 or 34 or 33 or 5 or 6,
                rigida = (_, placa, _) => placa is 4 or 7 or 1 or 2 or 24 or 25 or 17 or 20 or 15 or 16 or 9 or 10 or 12 or 14,
                fijas = new() { [4] = "Spine2" },
                modo = (_, placa) => placa is 26 or 41 ? -0.03f : placa is 1 or 2 or 31 or 32 ? 2f : 1f, falda = (_, placa) => placa is 26 or 41,
                borde = new Color(1f, 0.6f, 0.3f), luz = brasa,
                guante = new[] { Tono(0x090706), Tono(0x221811), Tono(0x59412a) }, laminas = Tono(0x2c1f14), filo = Tono(0x9a7440),
                pinta = s =>
                {
                    var p = s.p;
                    if (s.mat == 1)
                        return new Mancha(Tono(0x0a0705), 0.3f, 0f);
                    if (s.placa is 26 or 41)
                    {
                        var cenefa = Mathf.Max(Raya(s.filo, 0.007f, 0.0025f), Raya(s.filo, 0.013f, 0.0015f));
                        return new Mancha(Color.Lerp(Escala(s.gris, Tono(0x1c0a08), Tono(0x4a1a14), Tono(0x7a3022)), Tono(0x8a6430), cenefa), 0.25f + 0.4f * cenefa, 0f, 0f, 0.75f * (1f - cenefa));
                    }
                    var (max, min) = (Mathf.Max(s.foto.r, Mathf.Max(s.foto.g, s.foto.b)), Mathf.Min(s.foto.r, Mathf.Min(s.foto.g, s.foto.b)));
                    var viva = max - min;
                    // Los ojos del yelmo eran de otro metal: aquí son la caldera.
                    if (s.placa is 7 or 8 && max > 0.4f && s.foto.b > s.foto.r - 0.02f)
                        return new Mancha(brasa, 0.5f, 0f, 1f);
                    if (max < 0.42f)
                    {
                        // Cuero y malla: remaches en fila y costuras.
                        var trama = 0.5f + 0.5f * Mathf.Sin((p.x + p.y) * 520f) * Mathf.Sin((p.y - p.x) * 520f + p.z * 300f);
                        var cuero = new Mancha(Escala(s.gris * 1.4f + 0.25f * Suma(p * 34f) - 0.05f, Tono(0x080605), Tono(0x1e1611), Tono(0x4a3524), Tono(0x7a5a3a)), 0.3f + 0.15f * trama, 0f) { hondo = trama * 0.6f };
                        return Mezcla(cuero, new Mancha(Tono(0xa87434), 0.7f, 1f), Paso(0.12f, 0.2f, viva) * 0.8f);
                    }
                    var orilla = Paso(0.2f, 0.34f, viva / max);
                    // La placa: cobre tostado por el fuego, con manchas de aceite. La orilla: latón pulido.
                    var tostado = Suma(Torcido(p, 7f, 0.1f) * 12f);
                    var m = new Mancha(Escala(tostado * 1.15f - 0.08f, Tono(0x090808), Tono(0x171413), Tono(0x2f2520), Tono(0x553e2c)), 0.64f, 1f);
                    m = Mezcla(m, new Mancha(Tono(0x4a2614), 0.2f, 0.3f), 0.6f * Paso(0.58f, 0.7f, Suma(p * 17f + Vector3.one * 4f)));
                    m = Mezcla(m, new Mancha(Escala(s.gris * 0.5f + 0.5f * Suma(p * 20f), Tono(0x1e1409), Tono(0x4e3616), Tono(0x8f6a34)), 0.74f, 1f), orilla);
                    // Ruedas grabadas en el metal, con la caldera asomando entre los dientes.
                    var q = Lado(p);
                    foreach (var (medio, r, dientes) in Grabadas)
                    {
                        if (Mathf.Sign(medio.z) != Mathf.Sign(s.n.z) || Mathf.Abs(s.n.z) < 0.35f || (q - medio).magnitude > r * 2.4f + 0.05f)
                            continue;
                        var (x, y) = (q.x - medio.x, q.y - medio.y);
                        var (d, a) = (Mathf.Sqrt(x * x + y * y), Mathf.Atan2(y, x));
                        if (d > r * 1.35f)
                            continue;
                        var corona = r * (1f + 0.1f * Mathf.Clamp(Mathf.Sin(a * dientes) * 3f, -1f, 1f));
                        var linea = Mathf.Max(Raya(d, corona, 0.0026f), Mathf.Max(Raya(d, r * 0.72f, 0.0022f), Raya(d, r * 0.24f, 0.0022f)));
                        if (d < r * 0.72f && d > r * 0.24f)
                            linea = Mathf.Max(linea, Raya(Mathf.Abs(Mathf.Repeat(a / 6.2832f * 6f, 1f) - 0.5f) * 6.2832f / 6f * d, 0f, 0.0026f));
                        m = Mezcla(m, new Mancha(brasa * 0.7f, 0.4f, 0.3f, 0.92f) { hondo = -1.2f }, linea);
                        if (d < corona && d > r * 0.75f)
                            m = Mezcla(m, new Mancha(Tono(0x5e4220), 0.75f, 1f), 0.7f * (1f - linea));
                    }
                    // Remaches a lo largo del borde.
                    if (s.filo is > 0.006f and < 0.02f)
                    {
                        var celda = Vector3Int.FloorToInt(p / 0.026f);
                        var remache = (p - ((Vector3)celda + Vector3.one * 0.5f) * 0.026f).magnitude;
                        m = Mezcla(m, new Mancha(Tono(0x86663a), 0.8f, 1f) { hondo = 1.4f }, 1f - Paso(0.0042f, 0.0058f, remache));
                    }
                    m = Mezcla(m, new Mancha(Tono(0xa8845a), 0.8f, 1f), 0.6f * Gastado(s, 0.004f));
                    if (s.hueco < 0.004f)
                        m = Mezcla(m, new Mancha(brasa * 0.6f, 0.3f, 0.2f, 0.6f), (1f - Paso(0.001f, 0.0035f, s.hueco)) * Paso(0.4f, 0.55f, Suma(p * 6f)));
                    return m;
                },
                tira = (cual, u, v) => cual switch
                {
                    0 => new Mancha(Escala(Suma(new Vector3(u * 20f, v * 5f, 0f)), Tono(0x1c0f0a), Tono(0x4a2a18), Tono(0x80573a)), 0.75f, 1f) { hondo = 0.8f * Mathf.Abs(Mathf.Sin(u * 30f)) },
                    _ => new Mancha(Escala(Mathf.Abs(Mathf.Sin(u * 60f)), Tono(0x241808), Tono(0x7a5c2c)), 0.8f, 1f)
                },
                brotes = b =>
                {
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        // Tubos de vapor a lo largo de los brazos y de las piernas.
                        b.Rama(new[] { new Vector3(lado * 0.2f, 1.57f, -0.09f), new Vector3(lado * 0.34f, 1.575f, -0.085f), new Vector3(lado * 0.5f, 1.565f, -0.085f), new Vector3(lado * 0.6f, 1.55f, -0.07f), new Vector3(lado * 0.68f, 1.53f, -0.05f) }, _ => 0.0085f, 6, 0, null, 2f);
                        b.Rama(new[] { new Vector3(lado * 0.36f, 1.47f, -0.095f), new Vector3(lado * 0.5f, 1.455f, -0.09f), new Vector3(lado * 0.64f, 1.48f, -0.06f) }, _ => 0.0065f, 5, 1, null, 2f);
                        b.Rama(new[] { new Vector3(lado * 0.17f, 0.95f, -0.06f), new Vector3(lado * 0.19f, 0.76f, -0.08f), new Vector3(lado * 0.17f, 0.56f, -0.095f), new Vector3(lado * 0.15f, 0.36f, -0.09f), new Vector3(lado * 0.12f, 0.2f, -0.07f) }, _ => 0.0095f, 6, 0, null, 2f);
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    var oscuro = new Color(0.06f, 0.035f, 0.02f);
                    // El reloj del pecho: esfera encendida, marco dentado y dos agujas que corren.
                    var frente = choque.Raycast(new Ray(new Vector3(0f, 1.415f, 0.8f), Vector3.back), out var pecho, 1f) ? pecho.point : new Vector3(0f, 1.415f, 0.17f);
                    var eje = new Vector3(0f, 0.12f, 1f).normalized;
                    var reloj = frente + eje * 0.006f;
                    p.De(oscuro, 1f, 0.8f);
                    p.Aro(reloj - eje * 0.004f, eje, 0.035f, 0.075f, 0.022f, 30);
                    p.De(brasa, 0f, 0.5f, 0.75f);
                    p.Aro(reloj + eje * 0.0075f, eje, 0.027f, 0.052f, 0.004f, 30);
                    Rueda(p, reloj + eje * 0.002f, eje, 0.082f, 0.022f, 20, 0, laton, cobre);
                    p.De(new Color(0.9f, 0.62f, 0.25f), 1f, 0.92f);
                    p.Aro(reloj + eje * 0.012f, eje, 0.0555f, 0.006f, 0.01f, 30);
                    var (arriba, alLado) = (Vector3.Cross(eje, Vector3.right).normalized, Vector3.right);
                    for (var k = 0; k < 12; k++)
                    {
                        var d = Quaternion.AngleAxis(k * 30f, eje) * arriba;
                        var w = Vector3.Cross(eje, d);
                        var largo = k % 3 == 0 ? 0.012f : 0.007f;
                        p.De(oscuro, 0.5f, 0.7f);
                        p.Plancha(new[] { reloj + d * 0.05f - w * 0.0014f, reloj + d * (0.05f - largo) - w * 0.0014f }, new[] { reloj + d * 0.05f + w * 0.0014f, reloj + d * (0.05f - largo) + w * 0.0014f }, eje, 0.0115f, 0.0004f);
                    }
                    foreach (var (largo, ancho, vueltas, alto) in new[] { (0.028f, 0.0036f, 2f, 0.0125f), (0.043f, 0.0024f, 24f, 0.015f) })
                    {
                        p.Gira(reloj, eje, vueltas);
                        p.De(oscuro, 0.8f, 0.8f);
                        p.Plancha(new[] { reloj - arriba * 0.01f - alLado * ancho, reloj + arriba * (largo * 0.7f) - alLado * ancho, reloj + arriba * largo - alLado * 0.0004f }, new[] { reloj - arriba * 0.01f + alLado * ancho, reloj + arriba * (largo * 0.7f) + alLado * ancho, reloj + arriba * largo + alLado * 0.0004f }, eje, alto, 0.0006f);
                    }
                    p.Quieta();
                    p.De(new Color(0.9f, 0.62f, 0.25f), 1f, 0.92f);
                    p.Bola(reloj + eje * 0.015f, 0.006f, 8);
                    luces.Halo(reloj + eje * 0.02f, 0.15f, brasa, 0.4f, 0.1f);

                    // La maquinaria de la espalda: cada rueda empuja a la siguiente.
                    var medio = new Vector3(0f, 1.42f, -0.225f);
                    var atras = Vector3.back;
                    p.De(oscuro, 1f, 0.7f);
                    p.Aro(medio + Vector3.forward * 0.02f, atras, 0.055f, 0.11f, 0.05f, 24);
                    foreach (var (sitio, radio, dientes, radios, vueltas, color) in new[]
                    {
                        (medio, 0.155f, 24, 6, 4f, laton), (medio + new Vector3(0.196f, 0.115f, 0.004f), 0.074f, 12, 4, -8f, cobre), (medio + new Vector3(-0.185f, 0.13f, 0.004f), 0.068f, 11, 4, -8.7f, new Color(0.5f, 0.42f, 0.32f)),
                        (medio + new Vector3(-0.12f, -0.185f, 0.004f), 0.066f, 10, 5, -9.6f, cobre), (medio + new Vector3(0.11f, -0.17f, 0.004f), 0.052f, 8, 4, -12f, laton), (medio + new Vector3(0f, 0f, -0.024f), 0.075f, 14, 5, -11f, new Color(0.8f, 0.55f, 0.24f))
                    })
                    {
                        p.Gira(sitio, atras, vueltas);
                        Rueda(p, sitio, atras, radio, 0.018f, dientes, radios, color, new Color(0.85f, 0.62f, 0.3f));
                    }
                    p.Quieta();
                    p.De(brasa, 0f, 0.5f, 1f);
                    p.Bola(medio + atras * 0.03f, 0.021f, 12);
                    luces.Halo(medio + atras * 0.045f, 0.2f, brasa, 0.5f, 0.1f);
                    // Dos chimeneas que suben por detrás de los hombros.
                    foreach (var lado in new[] { -1f, 1f })
                    foreach (var (x, y, grueso) in new[] { (0.135f, 1.88f, 0.024f), (0.195f, 1.79f, 0.018f) })
                    {
                        var boca = new Vector3(lado * (x + 0.035f), y, -0.25f);
                        var camino = PrepararRelieves.Curva(new[] { new Vector3(lado * 0.07f, 1.22f, -0.2f), new Vector3(lado * x, 1.38f, -0.235f), new Vector3(lado * (x + 0.015f), 1.6f, -0.24f), boca }, 14);
                        p.VarillaPintada(camino, _ => grueso, 10, t => p.De(Color.Lerp(cobre * 0.7f, new Color(0.12f, 0.06f, 0.04f), Mathf.SmoothStep(0f, 1f, t * 1.6f - 0.6f)), 1f, 0.8f));
                        var sube = (camino[^1] - camino[^2]).normalized;
                        foreach (var t in new[] { 0.35f, 0.62f, 1f })
                        {
                            p.De(laton, 1f, 0.88f);
                            p.Aro(camino[Mathf.RoundToInt(t * 14f)], sube, grueso + 0.003f, 0.01f, 0.014f, 14);
                        }
                        p.De(brasa, 0f, 0.5f, 1f);
                        p.Bola(boca - sube * grueso * 0.55f, grueso * 0.93f, 10);
                        luces.Halo(boca + sube * 0.02f, grueso * 4.2f, brasa, 0.55f, 0.1f);
                    }
                    Colgar(cuerpo, "Chest", p, luces, "engranaje_maquina", adornos);
                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    p.De(laton, 1f, 0.8f);
                    // Una cresta de ruedas sobre el yelmo.
                    foreach (var (y, z, r, v) in new[] { (1.945f, 0.03f, 0.04f, 14f), (1.92f, -0.055f, 0.048f, -11.7f) })
                    {
                        p.Gira(new Vector3(0f, y, z), Vector3.right, v);
                        Rueda(p, new Vector3(0f, y, z), Vector3.right, r, 0.012f, 10, 4, laton, cobre);
                    }
                    luces.Halo(new Vector3(0f, 1.79f, 0.19f), 0.13f, brasa, 0.45f, 0.1f);
                    // En el hueco del yelmo solo hay dos bocas de horno.
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        var hondo = choque.Raycast(new Ray(new Vector3(lado * 0.036f, 1.785f, 0.6f), Vector3.back), out var toca, 0.62f) ? toca.point.z + 0.002f : 0.07f;
                        p.Quieta();
                        p.De(brasa, 0f, 0.5f, 1f);
                        p.Plancha(new[] { new Vector3(lado * 0.036f - 0.022f, 1.785f + lado * -0.009f + 0.001f, hondo), new Vector3(lado * 0.036f, 1.792f, hondo + 0.004f), new Vector3(lado * 0.036f + 0.022f, 1.785f + lado * 0.009f + 0.001f, hondo) },
                            new[] { new Vector3(lado * 0.036f - 0.022f, 1.785f + lado * -0.009f, hondo), new Vector3(lado * 0.036f, 1.779f, hondo + 0.004f), new Vector3(lado * 0.036f + 0.022f, 1.785f + lado * 0.009f, hondo) }, Vector3.forward, 0.002f, 0.0005f);
                        luces.Halo(new Vector3(lado * 0.036f, 1.785f, hondo + 0.02f), 0.05f, brasa, 0.6f, 0.3f);
                    }
                    Colgar(cuerpo, "Head", p, luces, "engranaje_cresta", adornos);
                }
            };
        }

        // --- Marea: una armadura que pasó siglos en el fondo del mar -------------------------------------------

        static Diseno Marea()
        {
            var abismo = new Color(0.15f, 0.9f, 1f);
            return new Diseno
            {
                clave = "marea", fotos = new[] { "knight", "cloth" },
                sitios = Articulaciones(("Pelvis", 0f, 0.985f, 0.035f), ("Spine", 0f, 1.1f, 0.05f), ("Spine1", 0f, 1.21f, 0.055f), ("Spine2", 0f, 1.36f, 0.042f), ("Neck", 0f, 1.616f, 0.048f), ("Head", 0f, 1.68f, 0.09f), ("Clavicle", 0.05f, 1.545f, 0.033f), ("UpperArm", 0.215f, 1.522f, 0.033f),
                    ("Forearm", 0.434f, 1.354f, 0.082f), ("Hand", 0.533f, 1.162f, 0.245f), ("Finger2", 0.548f, 1.06f, 0.319f), ("Thigh", 0.161f, 0.933f, 0.038f), ("Calf", 0.161f, 0.538f, 0.043f), ("Foot", 0.161f, 0.13f, -0.04f), ("Toe0", 0.17f, 0.041f, 0.08f)),
                donde = new[] { new RectInt(0, 0, 1024, 1024), new RectInt(1024, 0, 384, 1024) }, caras = new[] { 9000, 440 }, grados = 55f,
                rigida = (mat, placa, _) => mat == 0 && placa is 6 or 12 or 15 or 14 or 17 or 13 or 16 or 9 or 10 or 11 or 7 or 8,
                fijas = new() { [9] = "Pelvis", [10] = "Spine2", [11] = "Spine2", [7] = "Spine2", [8] = "Spine2" },
                modo = (mat, _) => mat == 1 ? -0.045f : 1f, falda = (mat, _) => mat == 1,
                borde = new Color(0.2f, 0.75f, 0.9f), luz = abismo, sombra = 0.72f,
                guante = new[] { Tono(0x07100f), Tono(0x1e3530), Tono(0x5f8272) }, laminas = Tono(0x2f5a52), filo = Tono(0xa8dcc4),
                pinta = s =>
                {
                    var p = s.p;
                    // Los reflejos del agua, como en el fondo de una piscina.
                    var (red, _) = Pedazos(Torcido(p, 6f, 0.13f), new Vector3(0.12f, 0.15f, 0.12f), 17);
                    var honda = Paso(0.4f, 0.55f, Suma(p * 3.2f + Vector3.one * 9f));
                    var agua = honda * Mathf.Max(1f - Paso(0.001f, 0.0042f, red), 0.26f * Mathf.Exp(-red / 0.009f));
                    if (s.mat == 1)
                    {
                        // Los faldones, de algas: nervio, bordes comidos y luz en las puntas.
                        var baja = Mathf.Clamp01((1f - p.y) / 0.6f);
                        var alga = Suma(new Vector3(p.x * 60f, p.y * 8f, p.z * 60f));
                        var filo = Raya(s.filo, 0.004f, 0.006f);
                        return new Mancha(Color.Lerp(Escala(alga * 1.1f, Tono(0x04120f), Tono(0x0f332b), Tono(0x2a6650), Tono(0x5aa07a)), Tono(0x9af0d8), filo * baja * 0.8f), 0.55f, 0f, Mathf.Max(agua * 0.55f * baja, 0.8f * filo * baja), 0.55f * (1f - baja * 0.6f));
                    }
                    var metal = Paso(0.24f, 0.36f, s.metal);
                    var g = Mathf.Clamp01(s.metal * 1.15f);
                    // El metal: bronce negro con verdín, corroído en las hondonadas.
                    var verdin = Paso(0.36f, 0.62f, Suma(Torcido(p, 8f, 0.06f) * 10f) + 0.35f * (g - 0.5f));
                    var m = new Mancha(Escala(g * 0.9f + 0.2f * (Suma(p * 45f) - 0.5f), Tono(0x05090b), Tono(0x0f1f21), Tono(0x223c3b), Tono(0x4a6d66)), 0.58f, 0.9f);
                    m = Mezcla(m, new Mancha(Escala(Suma(p * 38f) * 0.8f + g * 0.4f - 0.1f, Tono(0x061714), Tono(0x103a32), Tono(0x2a6656), Tono(0x5f9a84)), 0.2f, 0.2f) { hondo = Suma(p * 90f) }, verdin * 0.8f);
                    m = Mezcla(m, new Mancha(Tono(0x7a3a16), 0.15f, 0.1f), 0.7f * Paso(0.56f, 0.68f, Suma(p * 14f + Vector3.one * 31f)));
                    m = Mezcla(m, new Mancha(Tono(0x86a89c), 0.7f, 1f), 0.5f * Gastado(s, 0.0045f));
                    // La tela y el cuero, empapados.
                    var pano = new Mancha(Escala(s.gris * 0.9f + 0.25f * (Suma(p * 26f) - 0.5f), Tono(0x050c0f), Tono(0x10262c), Tono(0x28494c), Tono(0x5f8078)), 0.5f, 0.05f);
                    m = Mezcla(pano, m, metal);
                    // Lapas y percebes agarrados en grupos.
                    var grupo = Paso(0.55f, 0.6f, Suma(p * 6.5f + Vector3.one * 41f));
                    if (grupo > 0f)
                    {
                        var (canto, suya) = Pedazos(p, new Vector3(0.022f, 0.022f, 0.022f), 23);
                        var t = canto / 0.0085f;
                        if (suya > 0.3f)
                            m = Mezcla(m, new Mancha(t > 0.72f ? Tono(0x10100c) : Color.Lerp(Tono(0x4a5a50), Tono(0xe0dcc4), Paso(0.05f, 0.6f, t)), 0.2f, 0f) { hondo = t > 0.72f ? -1f : t * 2.5f }, grupo * Paso(0f, 0.12f, t));
                    }
                    m.c = Color.Lerp(m.c, abismo * 0.5f, agua * 0.7f);
                    m.luz = agua * (0.55f + 0.45f * metal);
                    // La rendija del yelmo y sus respiraderos.
                    if (s.placa == 6 && p.z > 0.1f && s.metal < 0.14f && p.y > 1.69f)
                        m = new Mancha(abismo, 0.4f, 0f, Paso(0.14f, 0.05f, s.metal));
                    return m;
                },
                tira = (cual, u, v) =>
                {
                    var grano = Suma(new Vector3(u * 16f, v * 12f, cual * 5f));
                    return cual switch
                    {
                        // Coral rojo, claro en las puntas.
                        0 => new Mancha(Escala(u * 0.8f + 0.35f * grano, Tono(0x3a0c14), Tono(0x9a2430), Tono(0xe85a50), Tono(0xffc8b0)), 0.35f, 0f, 0.35f * Paso(0.75f, 1f, u)) { hondo = grano * 2f },
                        // Tubos y anémonas.
                        1 => new Mancha(Escala(u, Tono(0x0a3a3c), Tono(0x1f8a8c), Tono(0x8af0f0)), 0.5f, 0f, 0.9f * Paso(0.45f, 1f, u)) { hondo = grano },
                        // Percebes.
                        _ => new Mancha(Escala(0.4f + 0.6f * grano - 0.25f * Mathf.Abs(Mathf.Sin(v * 6.2832f * 6f)), Tono(0x3a4238), Tono(0x9aa08a), Tono(0xe8e4d0)), 0.2f, 0f) { hondo = Mathf.Abs(Mathf.Sin(v * 6.2832f * 6f)) * 2f }
                    };
                },
                brotes = b =>
                {
                    void Coral(Vector3 raiz, Vector3 hacia, float largo, float grueso, int nivel)
                    {
                        var otro = Vector3.Cross(hacia, new Vector3(b.Azar(-1f), b.Azar(-1f), b.Azar(-1f))).normalized;
                        var (medio, punta) = (raiz + hacia * (largo * 0.5f) + otro * (largo * 0.12f), raiz + hacia * largo);
                        b.Rama(new[] { raiz - hacia * 0.008f, medio, punta }, t => grueso * Mathf.Lerp(1f, nivel == 0 ? 0.35f : 0.65f, t), nivel == 0 ? 4 : 5, 0, null, nivel == 0 ? 1f : 0.75f);
                        if (nivel == 0)
                            return;
                        for (var k = 0; k < 3; k++)
                        {
                            var t = 0.45f + 0.27f * k;
                            var gira = Quaternion.AngleAxis(b.Azar(28f, 55f) * (k % 2 == 0 ? 1f : -1f), Vector3.Cross(hacia, otro)) * hacia;
                            Coral(t < 0.5f ? medio : Vector3.Lerp(medio, punta, (t - 0.5f) * 2f), gira, largo * b.Azar(0.5f, 0.7f), grueso * 0.6f, nivel - 1);
                        }
                    }
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        if (b.Toca(new Vector3(lado * 0.27f, 2.2f, 0.02f), Vector3.down) is { } hombro)
                            Coral(hombro.p, new Vector3(lado * 0.45f, 1f, -0.25f).normalized, 0.13f, 0.013f, 2);
                        if (b.Toca(new Vector3(lado * 0.2f, 1.5f, -0.6f), Vector3.forward) is { } espalda)
                            Coral(espalda.p, new Vector3(lado * 0.7f, 0.6f, -0.6f).normalized, 0.12f, 0.012f, 2);
                        if (b.Toca(new Vector3(lado * 0.3f, 2.2f, 0.12f), Vector3.down) is { } otro)
                            for (var k = 0; k < 4; k++)
                                b.Rama(new[] { otro.p, otro.p + new Vector3(lado * 0.012f * k, 0.03f, 0.01f * k), otro.p + new Vector3(lado * (0.02f + 0.014f * k), 0.05f + 0.012f * k, 0.016f * k - 0.01f) }, t => Mathf.Lerp(0.0075f, 0.0098f, t), 6, 1);
                    }
                    // Percebes de bulto en el yelmo, los hombros y la pierna.
                    foreach (var (desde, hacia, cuantos) in new[] { (new Vector3(0.07f, 2.4f, 0.07f), Vector3.down, 6), (new Vector3(-0.6f, 1.85f, 0.05f), new Vector3(0.7f, -0.3f, 0f), 7), (new Vector3(0.5f, 1.8f, 0.4f), new Vector3(-0.5f, -0.4f, -0.8f), 5), (new Vector3(0.16f, 0.28f, 0.6f), Vector3.back, 5), (new Vector3(-0.2f, 0.55f, 0.6f), Vector3.back, 5), (new Vector3(-0.1f, 1.3f, 0.7f), Vector3.back, 6) })
                    for (var k = 0; k < cuantos; k++)
                    {
                        var d = Quaternion.AngleAxis(k * 137.5f, hacia) * Vector3.Cross(hacia, Vector3.up + Vector3.right * 0.3f).normalized * (0.017f * Mathf.Sqrt(k));
                        if (b.Toca(desde + d, hacia) is not { } t)
                            continue;
                        var r = b.Azar(0.008f, 0.014f);
                        b.Torno(t.p, t.n, 8, (r * 1.15f, -0.003f, 2, 0f), (r * 0.72f, r * 1.1f, 2, 0.6f), (r * 0.5f, r * 1.15f, 2, 0.7f), (r * 0.36f, r * 0.5f, 2, 0f), (0.0003f, r * 0.45f, 2, 0f));
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces, azar) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza(), new System.Random(21));
                    // A la espalda carga el ancla de su barco.
                    var giro = Quaternion.Euler(0f, 0f, 14f);
                    var medio = new Vector3(0f, 1.32f, -0.265f);
                    Vector3 En(float x, float y, float z = 0f) => medio + giro * new Vector3(x, y, z);
                    void Hierro(float claro) => p.De(Color.Lerp(new Color(0.035f, 0.07f, 0.07f), new Color(0.1f, 0.3f, 0.26f), claro), 0.85f, 0.55f);
                    p.VarillaPintada(new[] { En(0f, 0.52f), En(0f, 0.2f), En(0f, -0.1f), En(0f, -0.4f) }, t => Mathf.Lerp(0.019f, 0.028f, t), 8, t => Hierro(0.5f + 0.5f * Mathf.Sin(t * 9f)));
                    p.VarillaPintada(PrepararRelieves.Curva(new[] { En(-0.3f, -0.16f), En(-0.21f, -0.31f), En(0f, -0.41f), En(0.21f, -0.31f), En(0.3f, -0.16f) }, 20), t => Mathf.Lerp(0.012f, 0.032f, Mathf.Sin(t * Mathf.PI)), 8, t => Hierro(0.5f + 0.5f * Mathf.Sin(t * 13f)));
                    p.VarillaPintada(new[] { En(-0.19f, 0.4f), En(0f, 0.405f), En(0.19f, 0.4f) }, _ => 0.0155f, 8, t => Hierro(t));
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        Hierro(0.8f);
                        p.Bola(En(lado * 0.195f, 0.4f), 0.026f, 10);
                        // Las uñas del ancla.
                        foreach (var cara in new[] { 1f, -1f })
                        {
                            Hierro(cara * 0.3f + 0.5f);
                            p.Plancha(new[] { En(lado * 0.36f, -0.1f), En(lado * 0.285f, -0.12f), En(lado * 0.2f, -0.17f) }, new[] { En(lado * 0.36f, -0.101f), En(lado * 0.315f, -0.2f), En(lado * 0.27f, -0.27f) }, Vector3.forward * cara, 0.013f, 0.008f);
                        }
                    }
                    Hierro(0.6f);
                    p.Aro(En(0f, 0.565f), Vector3.forward, 0.046f, 0.016f, 0.016f, 18);
                    // La cadena da la vuelta por encima del hombro y cruza el pecho.
                    var guia = new List<Vector3> { En(0f, 0.61f) };
                    foreach (var (x, y) in new[] { (-0.1f, 1.63f), (-0.12f, 1.52f), (-0.06f, 1.4f), (0.02f, 1.29f), (0.1f, 1.19f), (0.17f, 1.1f) })
                        guia.Add(choque.Raycast(new Ray(new Vector3(x, y, 0.9f), Vector3.back), out var toca, 1.2f) ? toca.point + Vector3.forward * 0.013f : new Vector3(x, y, 0.2f));
                    guia.Insert(1, new Vector3(-0.1f, 1.745f, -0.06f));
                    var cadena = PrepararRelieves.Curva(guia, 200);
                    var (ultimo, cual) = (cadena[0], 0);
                    for (var i = 1; i < cadena.Count; i++)
                    {
                        if ((cadena[i] - ultimo).magnitude < 0.03f)
                            continue;
                        var hacia = (cadena[i] - ultimo).normalized;
                        var lado = Vector3.Cross(hacia, Mathf.Abs(hacia.z) < 0.8f ? Vector3.forward : Vector3.up).normalized;
                        if (cual % 2 == 1)
                            lado = Vector3.Cross(hacia, lado);
                        var centro = (cadena[i] + ultimo) / 2f;
                        Hierro((float)azar.NextDouble());
                        p.Varilla(Enumerable.Range(0, 11).Select(k => centro + hacia * (Mathf.Cos(k * 0.62832f) * 0.0215f) + lado * (Mathf.Sin(k * 0.62832f) * 0.0125f)).ToArray(), _ => 0.0044f, 4);
                        (ultimo, cual) = (cadena[i], cual + 1);
                    }
                    // Burbujas que suben girando.
                    for (var k = 0; k < 16; k++)
                    {
                        var (a, r) = (Azar(azar, 0f, 6.28f), Azar(azar, 0.3f, 0.5f));
                        var sitio = new Vector3(Mathf.Cos(a) * r, Azar(azar, 1f, 2.1f), Mathf.Sin(a) * r);
                        var eje = new Vector3(Azar(azar, -0.25f, 0.25f), 1f, Azar(azar, -0.25f, 0.25f));
                        p.Gira(new Vector3(0f, sitio.y, 0f), eje, Azar(azar, 1.5f, 3.5f));
                        luces.Gira(new Vector3(0f, sitio.y, 0f), eje, p.vueltas);
                        var radio = Azar(azar, 0.004f, 0.011f);
                        p.De(new Color(0.2f, 0.65f, 0.75f), 0.3f, 0.98f, 0.3f);
                        p.Bola(sitio, radio, 8);
                        luces.Halo(sitio, radio * 3.5f, abismo, 0.35f);
                    }
                    Colgar(cuerpo, "Chest", p, luces, "marea_ancla", adornos);

                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    // El farol de los peces del abismo.
                    var raiz = new Vector3(0f, 1.9f, 0.1f);
                    var cana = PrepararRelieves.Curva(new[] { raiz, new Vector3(0f, 2.03f, 0.1f), new Vector3(0f, 2.1f, 0.19f), new Vector3(0f, 2.075f, 0.31f), new Vector3(0f, 2.0f, 0.36f) }, 18);
                    p.Bate(raiz, new Vector3(0.3f, 0f, 1f), 7f, 0.3f);
                    luces.Bate(raiz, new Vector3(0.3f, 0f, 1f), 7f, 0.3f);
                    p.VarillaPintada(cana, t => Mathf.Lerp(0.0135f, 0.004f, t), 7, t => p.De(Color.Lerp(new Color(0.03f, 0.12f, 0.12f), new Color(0.1f, 0.45f, 0.45f), t), 0.1f, 0.7f, 0.25f * t));
                    p.De(abismo, 0f, 0.5f, 1f);
                    p.Bola(cana[^1] + Vector3.down * 0.02f, 0.026f, 14);
                    for (var k = 0; k < 5; k++)
                        p.VarillaPintada(new[] { cana[^1] + Vector3.down * 0.03f, cana[^1] + new Vector3(0.018f * Mathf.Cos(k * 1.257f), -0.07f, 0.018f * Mathf.Sin(k * 1.257f)), cana[^1] + new Vector3(0.024f * Mathf.Cos(k * 1.257f + 0.5f), -0.105f, 0.024f * Mathf.Sin(k * 1.257f + 0.5f)) }, t => Mathf.Lerp(0.0032f, 0.0006f, t), 4, t => p.De(abismo * Mathf.Lerp(0.5f, 1f, t), 0f, 0.6f, 0.5f + 0.4f * t));
                    luces.Halo(cana[^1] + Vector3.down * 0.02f, 0.2f, abismo, 0.8f, 0.2f);
                    luces.Quieta();
                    luces.Halo(new Vector3(0f, 1.8f, 0.27f), 0.12f, abismo, 0.4f, 0.1f);
                    Colgar(cuerpo, "Head", p, luces, "marea_farol", adornos);
                }
            };
        }

        // --- Panal: la guardia de una colmena que arde por dentro -----------------------------------------------

        static Diseno Panal()
        {
            var miel = new Color(1f, 0.68f, 0.1f);
            return new Diseno
            {
                clave = "panal", fotos = new[] { "Boots_low", "LegGuards_low", "ShoulderPads_low", "Pants_low", "TorsoPlate_low", "Helmet_low", "Arms_low" },
                sitios = Articulaciones(("Pelvis", 0f, 1.02f, 0f), ("Spine", 0f, 1.1f, 0f), ("Spine1", 0f, 1.2f, 0f), ("Spine2", 0f, 1.35f, 0f), ("Neck", 0f, 1.55f, 0f), ("Head", 0f, 1.62f, 0f), ("Clavicle", 0.05f, 1.49f, -0.03f), ("UpperArm", 0.2f, 1.48f, -0.06f),
                    ("Forearm", 0.417f, 1.31f, -0.08f), ("Hand", 0.58f, 1.148f, 0.04f), ("Finger2", 0.65f, 1.016f, 0.09f), ("Thigh", 0.1f, 0.955f, 0.02f), ("Calf", 0.122f, 0.51f, -0.01f), ("Foot", 0.183f, 0.15f, -0.06f), ("Toe0", 0.2f, 0.04f, 0.1f)),
                donde = new[] { new RectInt(0, 0, 352, 512), new RectInt(352, 0, 352, 512), new RectInt(960, 512, 448, 512), new RectInt(704, 0, 352, 512), new RectInt(0, 512, 480, 512), new RectInt(480, 512, 480, 512), new RectInt(1056, 0, 352, 512) },
                caras = new[] { 1500, 900, 1900, 2200, 3100, 2700, 1900 }, grados = 52f,
                // El castillo que llevaba de emblema.
                sobra = (_, placa) => placa is 4 or 5 or 24 or 25,
                rigida = (mat, placa, _) => mat == 5 || mat == 2 && placa is 10 or 11 || mat == 1,
                modo = (_, placa) => placa == 12 ? -0.03f : 1f, falda = (_, placa) => placa == 12,
                borde = new Color(1f, 0.7f, 0.25f), luz = miel, sombra = 0.8f,
                guante = new[] { Tono(0x0a0805), Tono(0x2a2114), Tono(0x7a6236) }, laminas = Tono(0x1c160c), filo = Tono(0xffc23a),
                pinta = s =>
                {
                    var p = s.p;
                    var (max, min) = (Mathf.Max(s.foto.r, Mathf.Max(s.foto.g, s.foto.b)), Mathf.Min(s.foto.r, Mathf.Min(s.foto.g, s.foto.b)));
                    var azul = s.foto.b > s.foto.r * 1.25f && s.foto.b > 0.2f;
                    var blanco = min > 0.5f;
                    if (s.mat == 5 && p.z > 0.02f && s.foto.b > s.foto.r && s.foto.g > s.foto.r && max < 0.5f)
                    {
                        // La visera es un ojo compuesto: cientos de celdas y cada una mira a un sitio.
                        var (canto, suya) = Panales(p, Vector3.forward, 0.0068f);
                        var dentro = Paso(0.0006f, 0.0018f, canto);
                        // Dos ojos de avispa, rasgados, y el resto casi negro.
                        var (ox, oy) = (Mathf.Abs(p.x) - 0.043f, p.y - 1.712f);
                        var ojo = new Vector2((ox * 0.87f + oy * 0.5f) / 0.043f, (oy * 0.87f - ox * 0.5f) / 0.0205f).magnitude;
                        var viva = Paso(1.12f, 0.8f, ojo + 0.25f * (suya - 0.5f));
                        var tono = Mathf.Clamp01(1.05f - 0.55f * ojo + 0.3f * (suya - 0.5f));
                        return new Mancha(Color.Lerp(Tono(0x060402), Color.Lerp(Escala(suya, Tono(0x140a03), Tono(0x3a1e06)), Escala(tono, Tono(0x7a2a04), Tono(0xe08a10), Tono(0xffd860)), viva), dentro), 0.95f, 0.3f, dentro * viva * (0.35f + 0.6f * tono)) { hondo = dentro };
                    }
                    var (borde, suyo) = Panales(p, s.n, 0.0235f);
                    var celda = Paso(0.0012f, 0.0034f, borde);
                    // Hay zonas de panal lleno, donde la miel arde.
                    var lleno = Paso(0.47f, 0.62f, Suma(p * 4.4f + Vector3.one * 17f)) * (suyo > 0.36f ? 1f : 0.12f);
                    var quitina = new Mancha(Escala(s.gris * 0.55f + 0.55f * Suma(p * 24f) - 0.08f, Tono(0x060504), Tono(0x14100a), Tono(0x2e2412), Tono(0x5a4622)), 0.74f, 0.75f) { hondo = celda * 0.9f };
                    if (azul)
                        quitina = new Mancha(Escala(0.3f + 0.7f * Suma(p * 18f), Tono(0x1c1206), Tono(0x4a3210), Tono(0x86622a)), 0.72f, 0.95f) { hondo = celda * 0.6f };
                    else if (blanco && s.mat != 0)
                    {
                        // Lo blanco pasa a franjas de abeja, con pelillo.
                        var franja = Paso(0.42f, 0.58f, 0.5f + 0.5f * Mathf.Sin((s.mat == 6 ? Mathf.Abs(p.x) * 1.15f - p.y * 0.85f : p.y) * 95f));
                        var pelo = Suma(new Vector3(p.x * 130f, p.y * 45f, p.z * 130f));
                        quitina = new Mancha(Color.Lerp(Escala(pelo, Tono(0x080604), Tono(0x2a2010)), Escala(pelo, Tono(0x2c1c06), Tono(0x6a4a14), Tono(0xa07a34)), franja), 0.22f, 0f) { hondo = pelo * 1.6f };
                        lleno *= 0.25f;
                    }
                    if (s.placa == 12)
                    {
                        // El faldón, como dos pares de alas plegadas.
                        var nervio = Paso(0.0045f, 0.002f, Panales(Torcido(p, 9f, 0.02f), s.n, 0.05f).borde);
                        var filo = Raya(s.filo, 0.004f, 0.005f);
                        return new Mancha(Color.Lerp(Escala(Suma(p * 14f), Tono(0x171006), Tono(0x4a3410), Tono(0x9a7428)), Tono(0xffc850), Mathf.Max(nervio, filo) * 0.8f), 0.7f, 0f, Mathf.Max(0.6f * nervio, 0.8f * filo), 0.5f);
                    }
                    var m = Mezcla(quitina, new Mancha(Escala(suyo * 0.6f + 0.4f * Paso(0.002f, 0.015f, borde), Tono(0xb85a02), Tono(0xffa414), Tono(0xffe07a)), 0.92f, 0.1f, 0.5f + 0.42f * suyo) { hondo = -0.4f }, lleno * celda);
                    // El hilo de cera entre celdas, encendido cerca de la miel.
                    m = Mezcla(m, new Mancha(miel * 0.6f, 0.5f, 0.3f, 0.75f), (1f - celda) * Paso(0.42f, 0.56f, Suma(p * 4.4f + Vector3.one * 17f)) * 0.9f);
                    // Los filetes claros del original, en oro.
                    if (!blanco && min > 0.3f && max - min < 0.25f)
                        m = Mezcla(m, new Mancha(Tono(0x8a682c), 0.75f, 1f), 0.7f);
                    return Mezcla(m, new Mancha(Tono(0x8f7038), 0.75f, 1f), 0.55f * Gastado(s, 0.004f));
                },
                tira = (cual, u, v) => cual switch
                {
                    // Los costados de las celdas y su hueco.
                    0 => new Mancha(Escala(u + 0.2f * Suma(new Vector3(u * 9f, v * 20f, 0f)), Tono(0x080604), Tono(0x1e150a), Tono(0x4e3812), Tono(0x9a742c)), 0.7f, 0.7f, 0.3f * Paso(0.9f, 1f, u)),
                    1 => new Mancha(u > 0.75f ? Tono(0x7a5a20) : Escala(u, Tono(0xfff0a0), Tono(0xffb020), Tono(0xc06004)), 0.92f, 0.2f, u > 0.77f ? 0.1f : Mathf.Lerp(1f, 0.6f, u)),
                    // Celdas vacías: oscuras, con un resto de luz.
                    2 => new Mancha(u > 0.75f ? Tono(0x5e4416) : Tono(0x1a0f04), 0.6f, 0.5f, u > 0.77f ? 0f : 0.25f * (1f - u)),
                    // Púas y antenas.
                    _ => new Mancha(Escala(u, Tono(0x0a0806), Tono(0x2a1f0c), Tono(0xe09a14)), 0.8f, 0.6f, 0.8f * Paso(0.85f, 1f, u))
                },
                brotes = b =>
                {
                    void Colmena(Vector3 desde, Vector3 hacia, Vector3 eje, float radio, float alto, int vueltas, float inclina)
                    {
                        if (b.Toca(desde, hacia) is not { } t)
                            return;
                        eje = eje.normalized;
                        var u = Vector3.Cross(eje, Vector3.up).sqrMagnitude > 0.05f ? Vector3.Cross(eje, Vector3.up).normalized : Vector3.right;
                        var w = Vector3.Cross(eje, u);
                        for (var i = -vueltas; i <= vueltas; i++)
                        for (var j = Mathf.Max(-vueltas, -i - vueltas); j <= Mathf.Min(vueltas, -i + vueltas); j++)
                        {
                            var lejos = Mathf.Max(Mathf.Abs(i), Mathf.Max(Mathf.Abs(j), Mathf.Abs(i + j)));
                            if (lejos == vueltas && b.Azar() < 0.25f)
                                continue;
                            var d = (u * (1.5f * i) + w * (1.7320508f * (j + i / 2f))) * (radio * 1.03f);
                            if (b.Toca(t.p + d + eje * 0.2f, -eje, 0.45f) is not { } s)
                                continue;
                            b.Celda(s.p, (eje + d * inclina).normalized, radio * 0.97f, alto * (1f - 0.55f * lejos / (vueltas + 0.5f)) * b.Azar(0.65f, 1.15f), 0, b.Azar() < 0.65f ? 1 : 2, 0f);
                        }
                    }
                    Colmena(new Vector3(0f, 1.36f, -0.7f), Vector3.forward, new Vector3(0f, 0.15f, -1f), 0.0265f, 0.055f, 3, 1.5f);
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        Colmena(new Vector3(lado * 0.24f, 1.9f, -0.03f), Vector3.down, new Vector3(lado * 0.55f, 1f, 0f), 0.0225f, 0.05f, 2, 4f);
                        Colmena(new Vector3(lado * 0.8f, 1.27f, -0.05f), Vector3.left * lado, new Vector3(lado * 0.75f, 0.65f, -0.1f), 0.0145f, 0.022f, 1, 4f);
                        Colmena(new Vector3(lado * 0.17f, 0.36f, 0.6f), Vector3.back, new Vector3(0f, 0.2f, 1f), 0.0155f, 0.02f, 1, 4f);
                        // Púas en los codos y en las botas.
                        b.Racimo(new Vector3(lado * 0.42f, 1.33f, -0.6f), Vector3.forward, 3, 0.09f, 0.011f, 0.022f, 3, new Vector3(lado * 0.3f, 0.35f, 0f));
                        b.Racimo(new Vector3(lado * 0.5f, 0.4f, -0.02f), Vector3.left * lado, 3, 0.07f, 0.01f, 0.02f, 3, new Vector3(0f, 0.7f, -0.3f));
                    }
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces, azar) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza(), new System.Random(17));
                    // El enjambre: cada abeja da vueltas por su cuenta.
                    for (var k = 0; k < 15; k++)
                    {
                        var (a, r) = (Azar(azar, 0f, 6.28f), Azar(azar, 0.3f, 0.52f));
                        var centro = new Vector3(0f, Azar(azar, 1.25f, 1.95f), -0.05f);
                        var eje = new Vector3(Azar(azar, -0.45f, 0.45f), 1f, Azar(azar, -0.45f, 0.45f)).normalized;
                        var radial = Vector3.ProjectOnPlane(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), eje).normalized;
                        var vueltas = Azar(azar, 6f, 13f) * (k % 2 == 0 ? 1f : -1f);
                        var (sitio, hacia) = (centro + radial * r, Vector3.Cross(eje, radial) * Mathf.Sign(vueltas));
                        p.Gira(centro, eje, vueltas);
                        luces.Gira(centro, eje, vueltas);
                        const float t = 0.0085f;
                        p.De(new Color(0.03f, 0.02f, 0.01f), 0.3f, 0.7f);
                        p.Bola(sitio + hacia * t, t * 0.85f, 6);
                        p.De(miel, 0f, 0.6f, 0.95f);
                        p.Gema(sitio - hacia * (t * 0.6f), hacia, t * 1.7f, t * 0.9f);
                        foreach (var lado in new[] { -1f, 1f })
                        {
                            var ala = (eje * 0.6f + radial * lado).normalized;
                            p.De(new Color(0.9f, 0.75f, 0.4f), 0.2f, 0.9f, 0.25f);
                            p.Cara(sitio, sitio + ala * (t * 2.6f) + hacia * (t * 0.6f), sitio + ala * (t * 2.4f) - hacia * (t * 0.9f), sitio - hacia * (t * 0.5f));
                            p.Cara(sitio - hacia * (t * 0.5f), sitio + ala * (t * 2.4f) - hacia * (t * 0.9f), sitio + ala * (t * 2.6f) + hacia * (t * 0.6f), sitio);
                        }
                        luces.Halo(sitio, 0.034f, miel, 0.5f);
                    }
                    luces.Quieta();
                    luces.Halo(new Vector3(0f, 1.36f, -0.24f), 0.26f, miel, 0.3f, 0.1f);
                    Colgar(cuerpo, "Chest", p, luces, "panal_enjambre", adornos);
                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    foreach (var lado in new[] { -1f, 1f })
                    {
                        var raiz = new Vector3(lado * 0.045f, 1.835f, 0.075f);
                        p.Bate(raiz, new Vector3(1f, 0f, lado * 0.5f), 6f, 0.7f);
                        luces.Bate(raiz, new Vector3(1f, 0f, lado * 0.5f), 6f, 0.7f);
                        var punta = raiz + new Vector3(lado * 0.1f, 0.12f, 0.15f);
                        p.VarillaPintada(PrepararRelieves.Curva(new[] { raiz, raiz + new Vector3(lado * 0.04f, 0.09f, 0.015f), raiz + new Vector3(lado * 0.075f, 0.135f, 0.07f), punta }, 14), t => Mathf.Lerp(0.0075f, 0.0036f, t) * (1f + 0.22f * Mathf.Sin(t * 60f)), 6, t => p.De(Color.Lerp(new Color(0.02f, 0.015f, 0.01f), new Color(0.8f, 0.42f, 0.05f), t * t), 0.6f, 0.8f));
                        p.De(miel, 0f, 0.5f, 1f);
                        p.Bola(punta, 0.0085f, 8);
                        luces.Halo(punta, 0.06f, miel, 0.6f);
                    }
                    luces.Quieta();
                    luces.Halo(new Vector3(0f, 1.69f, 0.19f), 0.16f, miel, 0.35f, 0.1f);
                    Colgar(cuerpo, "Head", p, luces, "panal_antenas", adornos);
                }
            };
        }

        // --- Vitral: la dama de la catedral, con la luz pasando a través --------------------------------------------

        // Los vidrios de una catedral de noche: rubí, violeta, vino y algún topacio.
        static readonly Color[] Vidrios = { Tono(0x9c0a1c), Tono(0x10309c), Tono(0x7a0818), Tono(0xc2680a), Tono(0x3c1486), Tono(0xb01224), Tono(0x162a86), Tono(0x6a0c3c) };

        static Mancha Vidrio(float borde, float suyo, Vector3 p, float plomo = 0.0032f)
        {
            var junta = 1f - Paso(plomo * 0.8f, plomo * 1.3f, borde);
            var c = Vidrios[Mathf.Min((int)(suyo * Vidrios.Length), Vidrios.Length - 1)];
            var agua = 0.7f + 0.55f * Suma(p * 34f + Vector3.one * suyo * 50f);
            // Más claro hacia el centro de cada vidrio.
            var luz = (0.32f + 0.24f * Paso(0f, 0.022f, borde)) * agua;
            return Mezcla(new Mancha(c * agua, 0.93f, 0.05f, luz) { hondo = Suma(p * 34f) * 0.7f }, new Mancha(Tono(0x15151b), 0.55f, 0.6f) { hondo = 1.2f }, junta);
        }

        static float YelmoDeVitral(Vector3 p)
        {
            var q = Lado(p) - new Vector3(0f, 1.655f, 0.005f);
            var forma = PrepararRelieves.Elipse(q, Vector3.zero, new(0.083f, 0.115f, 0.104f));
            // La cara, en quilla, y la barbilla en punta.
            forma = PrepararRelieves.Junto(forma, PrepararRelieves.Tramo(q, new(0f, 0.045f, 0.06f), new(0f, -0.105f, 0.075f), 0.056f, 0.022f), 0.035f);
            // El cuello, dentro de la gola.
            forma = PrepararRelieves.Junto(forma, PrepararRelieves.Tramo(q, new(0f, -0.06f, -0.01f), new(0f, -0.17f, -0.01f), 0.047f, 0.05f), 0.03f);
            forma = PrepararRelieves.Junto(forma, PrepararRelieves.Tramo(q, new(0f, -0.17f, -0.01f), new(0f, -0.26f, 0.0f), 0.05f, 0.088f), 0.02f);
            // La cresta y las dos aletas góticas.
            forma = PrepararRelieves.Junto(forma, PrepararRelieves.Tramo(q, new(0f, 0.1f, 0.06f), new(0f, 0.15f, -0.075f), 0.007f, 0.004f), 0.022f);
            forma = PrepararRelieves.Junto(forma, PrepararRelieves.Tramo(q, new(0.07f, 0.015f, 0.01f), new(0.112f, 0.115f, -0.06f), 0.014f, 0.003f), 0.02f);
            return forma;
        }

        static Diseno Vitral()
        {
            var blanca = new Color(1f, 0.85f, 0.6f);
            var oro = Tono(0xd8a84a);
            return new Diseno
            {
                clave = "vitral", fotos = new[] { "FemaleNobleKnightlambert8SG1", "FemaleNobleKnightlambert9SG1", "FemaleNobleKnightshouldercloth_lowSG1", null }, sinManos = true,
                // Sin los volantes de los puños: al doblar la muñeca se clavaban en el arma.
                sobra = (medio, _) => Mathf.Abs(medio.x) > 0.3f && (Mathf.Abs(medio.x) - 0.343f) * 0.588f + (1.18f - medio.y) * 0.808f > 0.196f,
                sitios = Articulaciones(("Pelvis", 0f, 0.98f, 0f), ("Spine", 0f, 1.06f, 0f), ("Spine1", 0f, 1.15f, 0f), ("Spine2", 0f, 1.26f, 0f), ("Neck", 0f, 1.47f, 0f), ("Head", 0f, 1.54f, 0f), ("Clavicle", 0.04f, 1.39f, -0.01f), ("UpperArm", 0.185f, 1.355f, -0.01f),
                    ("Forearm", 0.343f, 1.18f, -0.01f), ("Hand", 0.485f, 0.985f, -0.005f), ("Finger2", 0.545f, 0.88f, 0.015f), ("Thigh", 0.095f, 0.95f, 0f), ("Calf", 0.105f, 0.52f, 0f), ("Foot", 0.115f, 0.1f, -0.03f), ("Toe0", 0.125f, 0.03f, 0.1f)),
                donde = new[] { new RectInt(0, 0, 448, 1024), new RectInt(448, 0, 448, 1024), new RectInt(896, 0, 256, 512), new RectInt(896, 512, 512, 512) }, piernas = new RectInt(1152, 0, 256, 512),
                caras = new[] { 3000, 4700, 2900, 1500 }, grados = 56f,
                extra = m => Tallar(m, YelmoDeVitral, new(0f, 1.41f, 0.004f), new(0f, 1.835f, -0.02f), 0.2f, 54, 60, 3),
                rigida = (mat, placa, caja) => mat == 3 || mat == 0 && placa != 26 && placa != 17 && caja.size.y < 0.15f,
                modo = (mat, placa) => placa == 27 || placa is 43 or 44 or 45 or 46 ? -0.02f : placa is 47 ? -3e-5f : 1f, falda = (_, placa) => placa is 27 or 43 or 44 or 45 or 46,
                borde = new Color(1f, 0.8f, 0.6f), luz = blanca, luzPropia = 1f,
                guante = new[] { Tono(0x060609), Tono(0x15151d), Tono(0x3a3a4a) }, laminas = Tono(0x14141c), filo = oro,
                pinta = s =>
                {
                    var (p, q) = (s.p, Lado(s.p));
                    var dorado = new Mancha(Escala(0.25f + 0.75f * Suma(p * 28f), Tono(0x2c1e0a), Tono(0x6e5222), Tono(0xae8a4a)), 0.76f, 1f);
                    var hierro = new Mancha(Escala(s.gris * 0.8f + 0.25f * Suma(p * 30f), Tono(0x07070b), Tono(0x16161f), Tono(0x2a2a3a), Tono(0x6c6c86)), 0.6f, 1f);
                    if (s.mat == 3)
                    {
                        // El yelmo: hierro negro con filigrana, y por cara un vitral con forma de ojiva.
                        var (x, y) = (q.x, p.y - 1.655f);
                        var ojiva = p.z > 0.03f && y is > -0.092f and < 0.075f ? Mathf.Min(y + 0.092f, (Mathf.Lerp(0.052f, 0.012f, Mathf.Pow(Mathf.Clamp01((y + 0.01f) / 0.085f), 1.4f)) * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((y + 0.092f) / 0.06f)) - x) * 0.9f) : -0.02f;
                        if (ojiva > 0f)
                        {
                            // Una calavera hecha de vidrios de topacio sobre una noche violeta. En las cuencas, dos brasas.
                            var frente = new Vector2(x / 0.0405f, (y - 0.021f) / 0.0425f).magnitude;
                            var quijada = y < 0.005f && y > -0.074f ? x / Mathf.Lerp(0.0225f, 0.0335f, Mathf.Clamp01((y + 0.074f) / 0.06f)) : 9f;
                            var orilla = Mathf.Max((1f - frente) * 0.04f, (1f - quijada) * 0.028f);
                            var cuenca = new Vector2((x - 0.0185f) / 0.0128f, (y - 0.006f + 0.18f * (x - 0.0185f)) / 0.0112f).magnitude;
                            var nariz = y is > -0.026f and < -0.009f && x < (-0.0075f - y) * 0.42f;
                            if (orilla > 0f)
                            {
                                if (cuenca < 0.36f)
                                    return new Mancha(Tono(0xff7a20), 0.5f, 0f, 1f - 0.4f * Paso(0.1f, 0.36f, cuenca));
                                if (cuenca < 1f || nariz)
                                    return new Mancha(Color.Lerp(Tono(0x3a0a04), Tono(0x050305), Paso(0.4f, 0.8f, nariz ? 1f : cuenca)), 0.4f, 0f, nariz ? 0f : 0.25f * (1f - Paso(0.36f, 0.75f, cuenca)));
                                var boca = y is > -0.059f and < -0.038f;
                                var (junta, _) = Pedazos(new Vector3(x + 0.4f, y, 0f), new Vector3(0.021f, 0.023f, 1f), 9);
                                if (boca)
                                    junta = Mathf.Min(Mathf.Abs(y + 0.0485f), Mathf.Abs(Mathf.Repeat(p.x / 0.0088f, 1f) - 0.5f) * 0.0088f);
                                junta = Mathf.Min(junta, Mathf.Min(orilla, (cuenca - 1f) * 0.011f));
                                var hueso = new Mancha(Color.Lerp(Tono(0xb06a1c), Tono(0xe8c88a), 0.35f + 0.65f * Suma(p * 45f)), 0.9f, 0f, (0.3f + 0.2f * Paso(0f, 0.01f, junta)) * (0.7f + 0.3f * Mathf.Clamp01((y + 0.08f) / 0.1f)));
                                return Mezcla(hueso, new Mancha(Tono(0x0a0a0e), 0.55f, 0.6f) { hondo = 1.2f }, 1f - Paso(0.0008f, 0.0016f, junta));
                            }
                            var (canto, cual) = Pedazos(new Vector3(x + 0.7f, y, 0f), new Vector3(0.024f, 0.027f, 1f), 12);
                            return Vidrio(Mathf.Min(canto, Mathf.Min(ojiva, -orilla)), cual < 0.6f ? 0.55f : 0.95f, p, 0.0015f);
                        }
                        if (ojiva > -0.0065f)
                            return dorado;
                        var rizo = Raya(Mathf.Sin(Mathf.Atan2(p.z, x) * 9f + Mathf.Sin(p.y * 90f) * 1.6f) * 0.01f, 0f, 0.0024f) * (y < 0.08f ? 1f : 0f);
                        return Mezcla(hierro, dorado, Mathf.Max(rizo * 0.8f, Gastado(s, 0.005f)));
                    }
                    if (s.mat == 0)
                    {
                        // Peto y cinturón: hierro negro. Lo que era dorado sigue siéndolo, y arde un poco.
                        var amarillo = Paso(0.16f, 0.32f, s.foto.r - s.foto.b) * (Rojizo(s.foto) ? 0f : 1f);
                        var m = Mezcla(hierro, Mezcla(dorado, new Mancha(Tono(0xc08a3a), 0.7f, 0.8f, 0.3f), 0.4f), amarillo);
                        if (Rojizo(s.foto) || s.placa == 17)
                            m = Mezcla(new Mancha(Escala(s.gris, Tono(0x0a0608), Tono(0x2a1418), Tono(0x5a3034)), 0.35f, 0f), dorado, amarillo);
                        return Mezcla(m, dorado, 0.8f * Gastado(s, 0.004f));
                    }
                    if (s.placa == 27)
                    {
                        // Seda negra con catorce ventanas en ojiva, encendidas por dentro como si ardiera la nave, y un friso de rosetas.
                        var a = Mathf.Atan2(p.x, p.z) / 6.2832f + 0.5f;
                        var paso = Mathf.Repeat(a * 14f, 1f) - 0.5f;
                        var ancho = 6.2832f / 14f * new Vector2(p.x, p.z).magnitude;
                        var x = Mathf.Abs(paso) * ancho;
                        var dibujo = Suma(new Vector3(paso * 6f, p.y * 22f, 3f)) > 0.52f ? 1f : 0f;
                        var seda = new Mancha(Color.Lerp(Escala(s.gris * 0.6f + 0.4f * Suma(p * 40f), Tono(0x050508), Tono(0x0e0e15), Tono(0x1f1f2c)), Tono(0x2a2a3a), 0.35f * dibujo), 0.3f + 0.25f * dibujo, 0.1f);
                        if (p.y < 0.24f)
                        {
                            var r = new Vector2(paso * ancho, p.y - 0.15f);
                            var (d, g) = (r.magnitude, Mathf.Atan2(r.y, r.x));
                            var hoja = 0.032f + 0.013f * Mathf.Abs(Mathf.Cos(g * 2f));
                            var friso = d < hoja ? Vidrio(Mathf.Min(hoja - d, Mathf.Min(Mathf.Abs(d - 0.013f), Mathf.Abs(Mathf.Sin(g * 2f)) * d)), d < 0.013f ? 0.45f : (int)(a * 14f) % 2 == 0 ? 0.02f : 0.55f, p, 0.0022f) : seda;
                            return Mezcla(friso, dorado, Mathf.Max(Raya(d, hoja + 0.003f, 0.0035f), Mathf.Max(Raya(p.y, 0.235f, 0.004f), Raya(s.filo, 0.004f, 0.005f))));
                        }
                        // Medio ancho de la ventana a esta altura: recta por abajo, en punta por arriba.
                        var alta = (int)(a * 14f) % 2 == 0 ? 0.76f : 0.66f;
                        var medio = p.y < 0.285f ? -1f : 0.3f * ancho * (p.y < alta - 0.13f ? 1f : 1f - Mathf.Pow(Mathf.Clamp01((p.y - alta + 0.13f) / 0.13f), 1.7f));
                        var orilla = Mathf.Min(medio - x, p.y - 0.285f);
                        if (orilla < 0f)
                            return Mezcla(seda, dorado, 1f - Paso(0.003f, 0.0055f, -orilla) * 1f);
                        var (canto, suyo) = Pedazos(new Vector3(paso * ancho * 1.2f, p.y, Mathf.Floor(a * 14f) * 3f), new Vector3(0.055f, 0.075f, 0.5f), 31);
                        // Abajo, brasas y rubíes; arriba, noche.
                        var sube = Mathf.InverseLerp(0.3f, alta - 0.08f, p.y) + 0.35f * (suyo - 0.5f);
                        return Vidrio(Mathf.Min(Mathf.Min(canto, orilla), x + 0.0005f), sube < 0.2f ? 0.45f : sube < 0.5f ? (suyo < 0.5f ? 0.02f : 0.65f) : sube < 0.75f ? (suyo < 0.5f ? 0.3f : 0.95f) : suyo < 0.6f ? 0.55f : 0.95f, p, 0.0026f);
                    }
                    if (s.placa is 43 or 44 or 45 or 46)
                    {
                        // Los paños: un arco gótico de vidrio en marco de oro.
                        var deFrente = s.placa is 43 or 45;
                        var u = deFrente ? p.x : p.z - 0.03f;
                        if (s.filo < 0.018f)
                            return Mezcla(hierro, dorado, Mathf.Max(Raya(s.filo, 0.004f, 0.005f), Raya(s.filo, 0.0155f, 0.0025f)));
                        var fila = Mathf.Repeat(p.y / 0.115f, 1f);
                        var rombo = Mathf.Abs(u) / 0.052f + Mathf.Abs(fila - 0.5f) * 2f;
                        var (junta, n) = (Mathf.Min(Mathf.Abs(rombo - 0.55f), Mathf.Abs(rombo - 1f)) * 0.034f, (rombo < 0.55f ? 0 : rombo < 1f ? 1 : u > 0f ? 2 : 3) + 4 * Mathf.FloorToInt(p.y / 0.115f));
                        return rombo < 0.55f ? Vidrio(junta, 0.45f, p, 0.0024f) : rombo < 1f ? Vidrio(junta, n % 8 < 4 ? 0.02f : 0.55f, p, 0.0024f) : new Mancha(Escala(s.gris * 0.6f + 0.4f * Suma(p * 40f), Tono(0x050508), Tono(0x101018), Tono(0x242432)), 0.3f, 0f);
                    }
                    if (s.placa == 28)
                    {
                        // La gola rizada, negra con filo de oro.
                        return Mezcla(new Mancha(Escala(s.gris * 0.7f + 0.3f * Suma(p * 40f), Tono(0x07070b), Tono(0x14141d), Tono(0x2e2e40)), 0.35f, 0f), dorado, Paso(0.004f, 0.002f, s.filo));
                    }
                    if (s.mat == 1)
                    {
                        // Mangas de seda negra; los puños, como la gola.
                        if (q.x > 0.44f)
                            return new Mancha(Escala(s.gris, Tono(0x07070b), Tono(0x14141d), Tono(0x2c2c3c)), 0.35f, 0f);
                        return new Mancha(Escala(s.gris * 0.9f, Tono(0x08080d), Tono(0x15151f), Tono(0x2e2e40)), 0.32f, 0f);
                    }
                    // La chaqueta y las hombreras toman el color del jugador, con cenefa de oro.
                    var cenefa = Paso(0.03f, 0.1f, s.foto.g - s.foto.b) * (Rojizo(s.foto) ? 0f : 1f);
                    if (s.placa == 47)
                        return Mezcla(new Mancha(Escala(s.gris * 0.9f + 0.15f * Suma(p * 40f), Tono(0x16040a), Tono(0x4a0e1e), Tono(0x8a2438)), 0.3f, 0f, 0f, 0.8f), new Mancha(oro * 0.55f, 0.6f, 0f), cenefa);
                    var (e, w) = Pedazos(q, new Vector3(0.05f, 0.05f, 0.05f), 14);
                    return Mezcla(w < 0.42f ? Vidrio(e, w < 0.2f ? 0.02f : w < 0.32f ? 0.55f : 0.45f, p, 0.0024f) : hierro, dorado, Mathf.Max(cenefa * 0.9f, 1f - Paso(0.003f, 0.005f, s.filo)));
                },
                adornos = (cuerpo, choque, adornos) =>
                {
                    var (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    var medio = new Vector3(0f, 1.66f, -0.205f);
                    var plomo = new Color(0.03f, 0.03f, 0.045f);
                    var vidrio = new[] { new Color(0.34f, 0.006f, 0.018f), new Color(0.07f, 0.003f, 0.02f), new Color(0.2f, 0.004f, 0.02f), new Color(0.05f, 0.004f, 0.035f), new Color(0.4f, 0.12f, 0.006f), new Color(0.1f, 0.006f, 0.05f) };
                    // Un rosetón de hierro detrás de la cabeza, con agujas: dos coronas de vidrio que giran despacio, cada una hacia un lado.
                    Vector3 En(float r, float g, float z = 0f) => medio + new Vector3(Mathf.Sin(g) * r, Mathf.Cos(g) * r, z);
                    void Vidriera(float g0, float g1, float r0, float r1, Color c, float punta)
                    {
                        // Un gajo con el canto de fuera en arco apuntado, en cuatro tiras.
                        for (var k = 0; k < 4; k++)
                        {
                            var (a, b) = (k / 4f, (k + 1) / 4f);
                            float Fuera(float t) => r1 - punta * Mathf.Pow(Mathf.Abs(2f * t - 1f), 1.6f);
                            var (ga, gb) = (Mathf.Lerp(g0, g1, a), Mathf.Lerp(g0, g1, b));
                            foreach (var z in new[] { 0.002f, -0.002f })
                            {
                                p.De(c * (0.6f + 0.7f * Mathf.Sin(b * Mathf.PI)), 0f, 0.9f, 0.42f);
                                var (x, y, m, n) = (En(r0, ga, z), En(r0, gb, z), En(Fuera(b), gb, z), En(Fuera(a), ga, z));
                                if (z > 0f)
                                    p.Cara(n, m, y, x);
                                else
                                    p.Cara(x, y, m, n);
                            }
                        }
                        p.De(plomo, 0.9f, 0.7f);
                        p.Varilla(Enumerable.Range(0, 5).Select(k => En(r1 + 0.002f - punta * Mathf.Pow(Mathf.Abs(2f * k / 4f - 1f), 1.6f), Mathf.Lerp(g0, g1, k / 4f))).ToArray(), _ => 0.0058f, 4);
                        p.Varilla(new[] { En(r0, g0), En(r1 - punta, g0) }, _ => 0.0052f, 4);
                    }
                    p.Gira(medio, Vector3.forward, 1.4f);
                    for (var k = 0; k < 24; k++)
                        Vidriera(6.2832f * k / 24f, 6.2832f * (k + 1) / 24f, 0.192f, 0.262f, vidrio[k % 4], 0f);
                    p.De(new Color(0.12f, 0.1f, 0.1f), 1f, 0.75f);
                    p.Aro(medio, Vector3.forward, 0.264f, 0.008f, 0.012f, 48);
                    p.Aro(medio, Vector3.forward, 0.228f, 0.0035f, 0.006f, 48);
                    p.De(new Color(0.36f, 0.23f, 0.08f), 1f, 0.82f);
                    p.Aro(medio, Vector3.forward, 0.183f, 0.009f, 0.013f, 48);
                    for (var k = 0; k < 12; k++)
                    {
                        // Una aguja en cada pico.
                        var g = 6.2832f * k / 12f;
                        p.De(new Color(0.36f, 0.23f, 0.08f), 1f, 0.82f);
                        p.Gema(En(k % 3 == 0 ? 0.31f : 0.285f, g), En(1f, g) - medio, k % 3 == 0 ? 0.062f : 0.032f, k % 3 == 0 ? 0.0085f : 0.006f);
                    }
                    p.Gira(medio, Vector3.forward, -2f);
                    for (var k = 0; k < 16; k++)
                        Vidriera(6.2832f * k / 16f, 6.2832f * (k + 1) / 16f, 0.105f, 0.176f, vidrio[k % 2 == 0 ? 4 : 5], 0f);
                    p.Quieta();
                    p.De(new Color(0.36f, 0.23f, 0.08f), 1f, 0.82f);
                    p.Aro(medio, Vector3.forward, 0.101f, 0.008f, 0.013f, 36);
                    luces.Halo(medio + Vector3.back * 0.02f, 0.36f, new Color(1f, 0.45f, 0.15f), 0.14f, -0.6f);
                    // Esquirlas de vidrio sueltas junto a los hombros.
                    var azar = new System.Random(6);
                    for (var k = 0; k < 9; k++)
                    {
                        var a = 6.2832f * (k + Azar(azar, 0f, 0.6f)) / 9f;
                        var sitio = new Vector3(Mathf.Cos(a) * 0.4f, Azar(azar, 1.35f, 1.85f), Mathf.Sin(a) * 0.36f);
                        p.Gira(new Vector3(0f, sitio.y, 0f), Vector3.up, Azar(azar, 1.6f, 2.8f));
                        p.De(vidrio[k % 6], 0f, 0.95f, 0.5f);
                        p.Gema(sitio, new Vector3(Azar(azar, -0.4f, 0.4f), 1f, Azar(azar, -0.4f, 0.4f)), Azar(azar, 0.014f, 0.028f), 0.0065f);
                    }
                    Colgar(cuerpo, "Chest", p, luces, "vitral_roseton", adornos);
                    (p, luces) = (new PrepararRelieves.Pieza(), new PrepararRelieves.Pieza());
                    foreach (var lado in new[] { -1f, 1f })
                        luces.Halo(new Vector3(lado * 0.019f, 1.661f, 0.13f), 0.05f, new Color(1f, 0.35f, 0.08f), 0.6f, 0.3f);
                    p.De(new Color(0.36f, 0.23f, 0.08f), 1f, 0.82f);
                    p.Gema(new Vector3(0f, 1.772f, 0.088f), Vector3.up, 0.02f, 0.008f);
                    Colgar(cuerpo, "Head", p, luces, "vitral_ojos", adornos);
                }
            };
        }
    }
}
