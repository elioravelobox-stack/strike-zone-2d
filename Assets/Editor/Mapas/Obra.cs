using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LightWars.Mapas;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LightWars.EditorTools
{
    /// <summary>
    /// Junta las piezas de un mapa y calcula su luz de antemano: sol con sombras, cielo, un rebote y las antorchas. En el
    /// teléfono solo hay que pintar texturas, sin luces ni sombras que calcular.
    /// </summary>
    public sealed partial class Obra
    {
        const float PuntosPorMetro = 16.4f;
        const int LadoDeLuz = 2560;
        // La luz se guarda como raíz cuadrada y hasta este tope, para que las sombras no salgan a escalones.
        const float TopeDeLuz = 3f;
        const int RayosDeCielo = 28;

        /// <summary>Superficie de cuatro esquinas: abajo a la izquierda, abajo a la derecha, arriba a la derecha y arriba a la izquierda.</summary>
        sealed class Cara
        {
            public string material;
            public Vector3[] esquinas;
            public Vector3[] normales;
            public Vector2[] uv;
            public Color tono = Color.white;
            public int nu = 1, nv = 1;
            public float musgo;
            /// <summary>Sustituye al musgo: cuánto se ve la segunda textura en cada punto.</summary>
            public Func<Vector3, float> capa;
            public Func<Vector3, Vector3> relieve;
            /// <summary>Hacia dónde mira cada punto, si la superficie tiene cuestas.</summary>
            public Func<Vector3, Vector3> cuesta;
            public RectInt sitio;
            /// <summary>Las dos últimas esquinas son la misma.</summary>
            public bool EsTriangulo => esquinas[2] == esquinas[3];

            public Vector3 Punto(float s, float t)
            {
                var p = Vector3.Lerp(Vector3.Lerp(esquinas[0], esquinas[1], s), Vector3.Lerp(esquinas[3], esquinas[2], s), t);
                return relieve == null ? p : relieve(p);
            }

            public Vector3 Normal(float s, float t) => cuesta != null ? cuesta(Punto(s, t)) : Vector3.Lerp(Vector3.Lerp(normales[0], normales[1], s),
                Vector3.Lerp(normales[3], normales[2], s), t).normalized;
        }

        /// <summary>Malla con forma propia. Su luz se guarda en cada punto.</summary>
        sealed class Libre
        {
            public string material;
            public Vector3[] puntos, normales;
            public Vector2[] uv;
            public Color[] tonos;
            public int[] triangulos;
            public float musgo;
            public bool esHoja;
        }

        struct Bloqueo
        {
            public Vector3 centro, medio;
            public Quaternion giro;
        }

        readonly List<Cara> caras = new();
        readonly List<Libre> libres = new();
        readonly List<Bloqueo> solidos = new();
        readonly List<(Vector3 centro, Vector3 medida, Quaternion giro)> choques = new();
        readonly List<(Vector3 centro, float radio, float alto, float ocupa)> troncos = new();
        readonly List<(Mesh malla, Vector3 lugar, Quaternion giro, float tamano, bool redonda)> choquesDeMalla = new();
        readonly List<(Vector3 lugar, Color color, float alcance)> antorchas = new();
        readonly List<(Mesh malla, string sombreado, Action<Material> ajustar)> extras = new();
        readonly List<(Vector3 centro, Vector3 medida, Quaternion giro)> limites = new();
        readonly System.Random azar;

        /// <summary>Hacia dónde está el sol.</summary>
        public Vector3 sol = Vector3.up;
        public Color colorSol, cieloAlto, cieloBajo, suelo;
        /// <summary>Cuánto sol dejan pasar las copas de los árboles sobre cada punto.</summary>
        public Func<Vector3, float> copas = _ => 1f;
        /// <summary>Más allá de esta distancia del centro, lo que mira hacia fuera no se ve.</summary>
        public float limite = 100f;
        /// <summary>Si el color de cada pieza tiñe también la segunda textura. El óxido es del mismo color en cualquier chapa.</summary>
        public bool tinteEncima = true;
        /// <summary>Cuánto más se agarra la segunda textura a lo que mira hacia arriba, como la nieve.</summary>
        public float porArriba;
        /// <summary>De dónde salen los dibujos de las hojas.</summary>
        public string imagenDeHojas = "hojas.png";
        /// <summary>Hasta dónde se mira si algo tapa la luz.</summary>
        public float lejos = 60f;
        /// <summary>El suelo sube y baja: el plano pequeño lo tiene en cuenta.</summary>
        public bool conCuestas;
        /// <summary>Cuánto destella cada material al sol, como la nieve.</summary>
        public Func<string, float> destello = _ => 0f;
        /// <summary>Cuánto pierde de su color cada material, de 0 a 1.</summary>
        public Func<string, float> gris = _ => 0f;
        /// <summary>Cuánto se marca el relieve de cada material, cuánto brilla y cuántos charcos lleva.</summary>
        public Func<string, (float hondo, float brillo, float mojado)> acabado = _ => (1f, 0.3f, 0f);
        public AireDelMapa aire;
        /// <summary>Las que se reflejan en lo que brilla.</summary>
        public List<(Vector3 lugar, Color color)> reflejos = new();
        /// <summary>Segunda textura de cada material y cuántas veces se repite por cada vez de la primera.</summary>
        public Func<string, (string textura, float escala)> encima = material => material == "suelo" ? ("losa", 0.95f) : ("musgo", 1.5f);

        public Obra(int semilla)
        {
            azar = new System.Random(semilla);
            // Al principio: abrir una escena borra las mallas sueltas que ya se hubieran hecho.
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        }

        public float Azar(float min, float max) => min + (float)azar.NextDouble() * (max - min);

        // --- Piezas ---------------------------------------------------------------

        static readonly Dictionary<string, float> MetrosPorTextura = new()
        {
            ["muro"] = 2.6f, ["arenisca"] = 2.2f, ["losa"] = 3.2f, ["roca"] = 2.2f, ["suelo"] = 3f, ["corteza"] = 1.6f,
            ["asfalto"] = 4f, ["hormigon"] = 3f, ["chapa"] = 3f, ["ladrillo"] = 1.8f, ["pintura"] = 2.5f, ["tablas"] = 1.3f,
            ["arena"] = 3.4f, ["adobe"] = 2.6f, ["cal"] = 2.6f, ["nieve"] = 5.2f, ["hielo"] = 9f
        };

        /// <summary>Superficie plana. Se da lo que mide a lo ancho y a lo alto vista de frente.</summary>
        public void Lamina(string material, Vector3 centro, Vector3 ancho, Vector3 alto, Color tono, float musgo = 0f, int nu = 1,
            int nv = 1, Vector2? corrida = null, Func<Vector3, float> capa = null, Func<Vector3, Vector3> relieve = null)
        {
            var esquinas = new[] { centro - ancho / 2f - alto / 2f, centro + ancho / 2f - alto / 2f, centro + ancho / 2f + alto / 2f, centro - ancho / 2f + alto / 2f };
            var normal = Vector3.Cross(alto, ancho).normalized;
            Cuadro(material, esquinas, Enumerable.Repeat(normal, 4).ToArray(), tono, musgo, corrida, nu, nv, capa, relieve);
        }

        void Cuadro(string material, Vector3[] esquinas, Vector3[] normales, Color tono, float musgo, Vector2? corrida = null,
            int nu = 1, int nv = 1, Func<Vector3, float> capa = null, Func<Vector3, Vector3> relieve = null)
        {
            // La textura se proyecta según hacia dónde mira la cara, seguida de una pieza a otra.
            var n = normales[0] + normales[1] + normales[2] + normales[3];
            var (ejeU, ejeV) = Ejes(n);
            var escala = 1f / MetrosPorTextura[material];
            caras.Add(new Cara
            {
                material = material, esquinas = esquinas, normales = normales, tono = tono, musgo = musgo, nu = nu, nv = nv,
                capa = capa, relieve = relieve,
                uv = esquinas.Select(e => new Vector2(Vector3.Dot(e, ejeU), Vector3.Dot(e, ejeV)) * escala + (corrida ?? Vector2.zero)).ToArray()
            });
        }

        /// <summary>Suelo con cuestas, en piezas cuadradas. Lo que se ve y con lo que se choca es la misma malla.</summary>
        /// <param name="lado">Metros de una punta a la otra.</param>
        /// <param name="paso">Metros entre un punto y el siguiente.</param>
        public void Terreno(string material, float lado, int piezas, float paso, Func<float, float, float> altura, Func<Vector3, float> capa, Color tono)
        {
            Vector3 En(Vector3 p) => new(p.x, altura(p.x, p.z), p.z);
            Vector3 Mira(Vector3 p)
            {
                const float e = 0.12f;
                return new Vector3(altura(p.x - e, p.z) - altura(p.x + e, p.z), 2f * e, altura(p.x, p.z - e) - altura(p.x, p.z + e)).normalized;
            }
            var ancho = lado / piezas;
            var cuadros = Mathf.Max(1, Mathf.RoundToInt(ancho / paso));
            for (var j = 0; j < piezas; j++)
            for (var i = 0; i < piezas; i++)
            {
                var centro = new Vector3((i + 0.5f) * ancho - lado / 2f, 0f, (j + 0.5f) * ancho - lado / 2f);
                Lamina(material, centro, Vector3.right * ancho, Vector3.forward * ancho, tono, nu: cuadros, nv: cuadros, capa: capa, relieve: En);
                caras[^1].cuesta = Mira;
                var (puntos, triangulos) = (new List<Vector3>(), new List<int>());
                for (var b = 0; b <= cuadros; b++)
                for (var a = 0; a <= cuadros; a++)
                {
                    puntos.Add(caras[^1].Punto(a / (float)cuadros, b / (float)cuadros));
                    if (a == cuadros || b == cuadros)
                        continue;
                    var k = b * (cuadros + 1) + a;
                    triangulos.AddRange(new[] { k, k + cuadros + 1, k + cuadros + 2, k, k + cuadros + 2, k + 1 });
                }
                var malla = new Mesh { name = $"suelo{j * piezas + i}", vertices = puntos.ToArray(), triangles = triangulos.ToArray() };
                malla.hideFlags = HideFlags.DontUnloadUnusedAsset;
                choquesDeMalla.Add((malla, Vector3.zero, Quaternion.identity, 1f, false));
            }
        }

        static (Vector3 u, Vector3 v) Ejes(Vector3 n)
        {
            n.Normalize();
            if (Mathf.Abs(n.y) > 0.72f)
                return (Vector3.right, Vector3.forward);
            var u = Vector3.Cross(n, Vector3.up).normalized;
            return (u, Vector3.Cross(u, n));
        }

        /// <summary>Piedra tallada con los cantos gastados.</summary>
        /// <param name="bisel">Con 0 los cantos quedan vivos: basta para lo fino y ahorra muchas caras.</param>
        /// <param name="base">Con false no se dibuja la cara de abajo.</param>
        public void Bloque(string material, Vector3 centro, Vector3 medida, Quaternion giro, float bisel = 0.035f, float musgo = 0f,
            Color? tono = null, bool choca = true, bool conBase = false, bool corrida = true)
        {
            var medio = medida / 2f;
            bisel = Mathf.Min(bisel, Mathf.Min(medio.x, Mathf.Min(medio.y, medio.z)) * 0.6f);
            var color = (tono ?? Color.white) * Azar(0.88f, 1.08f);
            color.a = 1f;
            Vector2? salto = corrida ? new Vector2(Azar(0f, 1f), Azar(0f, 1f)) : null;
            Vector3 En(float x, float y, float z) => centro + giro * new Vector3(x, y, z);

            var ejes = new[] { Vector3.right, Vector3.up, Vector3.forward };
            for (var eje = 0; eje < 3; eje++)
            for (var signo = -1; signo <= 1; signo += 2)
            {
                if (eje == 1 && signo < 0 && !conBase)
                    continue;
                var n = ejes[eje] * signo;
                var v = eje == 1 ? Vector3.forward : Vector3.up;
                var u = Vector3.Cross(n, v);
                var fuera = Vector3.Scale(n, medio);
                var (mu, mv) = (Mathf.Abs(Vector3.Dot(u, medio)) - bisel, Mathf.Abs(Vector3.Dot(v, medio)) - bisel);
                // Sin cara de abajo, los lados llegan hasta el suelo: por una rendija se colaría el sol.
                var baja = eje != 1 && !conBase ? bisel : 0f;
                var c = En(fuera.x, fuera.y - baja / 2f, fuera.z);
                Lamina(material, c, giro * u * (mu * 2f), giro * v * (mv * 2f + baja), color, musgo, corrida: salto);
            }

            // Cantos: uno por cada par de caras que se tocan.
            for (var eje = 0; eje < 3 && bisel > 0f; eje++)
            for (var sa = -1; sa <= 1; sa += 2)
            for (var sb = -1; sb <= 1; sb += 2)
            {
                var (a, b) = (ejes[(eje + 1) % 3] * sa, ejes[(eje + 2) % 3] * sb);
                if (!conBase && (a.y < -0.5f || b.y < -0.5f))
                    continue;
                var largo = ejes[eje] * (medio[eje] - bisel);
                var corto = eje == 1 && !conBase ? ejes[eje] * medio[eje] : largo;
                var (ladoA, ladoB) = (Vector3.Scale(a, medio) + b * (Mathf.Abs(Vector3.Dot(b, medio)) - bisel),
                    Vector3.Scale(b, medio) + a * (Mathf.Abs(Vector3.Dot(a, medio)) - bisel));
                if (sa * sb < 0)
                    (ladoA, ladoB) = (ladoB, ladoA);
                var esquinas = new[] { ladoA + largo, ladoA - corto, ladoB - corto, ladoB + largo }.Select(p => centro + giro * p).ToArray();
                var n = giro * (a + b).normalized;
                if (Vector3.Dot(Vector3.Cross(esquinas[3] - esquinas[0], esquinas[1] - esquinas[0]), n) < 0f)
                    esquinas = new[] { esquinas[1], esquinas[0], esquinas[3], esquinas[2] };
                Cuadro(material, esquinas, Enumerable.Repeat(n, 4).ToArray(), color * 1.06f, musgo, salto);
            }

            for (var i = 0; i < 8 && bisel > 0f; i++)
            {
                var s = new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1);
                if (s.y < 0f && !conBase)
                    continue;
                var dentro = medio - Vector3.one * bisel;
                Vector3 Punta(int eje)
                {
                    var p = Vector3.Scale(s, dentro);
                    p[eje] = s[eje] * medio[eje];
                    return centro + giro * p;
                }
                var (x, y, z) = (Punta(0), Punta(1), Punta(2));
                var n = giro * s.normalized;
                if (Vector3.Dot(Vector3.Cross(z - x, y - x), n) < 0f)
                    (y, z) = (z, y);
                Cuadro(material, new[] { x, y, z, z }, Enumerable.Repeat(n, 4).ToArray(), color, musgo, salto);
            }

            solidos.Add(new Bloqueo { centro = centro, medio = medio, giro = giro });
            if (choca)
                choques.Add((centro, medida, giro));
        }

        /// <summary>Malla con su propio sombreado y sin luz calculada, como el agua o el cielo.</summary>
        public void Extra(Mesh malla, string sombreado, Action<Material> ajustar = null)
        {
            malla.hideFlags = HideFlags.DontUnloadUnusedAsset;
            extras.Add((malla, sombreado, ajustar));
        }

        /// <summary>Si ahí hay algo construido a la altura del suelo.</summary>
        public bool Ocupado(float x, float z, float margen)
        {
            foreach (var s in solidos)
            {
                if (s.centro.y - s.medio.y > 0.6f)
                    continue;
                var q = Quaternion.Inverse(s.giro) * (new Vector3(x, s.centro.y, z) - s.centro);
                if (Mathf.Abs(q.x) < s.medio.x + margen && Mathf.Abs(q.z) < s.medio.z + margen)
                    return true;
            }
            foreach (var (centro, _, _, ocupa) in troncos)
                if (new Vector2(centro.x - x, centro.z - z).magnitude < ocupa + margen)
                    return true;
            return false;
        }

        /// <summary>A qué altura acaba lo construido en ese punto.</summary>
        public float Cima(Vector3 p)
        {
            var cima = 0f;
            foreach (var s in solidos)
            {
                var q = Quaternion.Inverse(s.giro) * (new Vector3(p.x, s.centro.y, p.z) - s.centro);
                if (Mathf.Abs(q.x) < s.medio.x && Mathf.Abs(q.z) < s.medio.z)
                    cima = Mathf.Max(cima, s.centro.y + s.medio.y);
            }
            return cima;
        }

        /// <summary>Obstáculo que no se ve, como la rampa que hay debajo de una escalera.</summary>
        public void Choque(Vector3 centro, Vector3 medida, Quaternion giro) => choques.Add((centro, medida, giro));
        /// <summary>Tope para los jugadores que las balas atraviesan.</summary>
        public void Limite(Vector3 centro, Vector3 medida, Quaternion? giro = null) => limites.Add((centro, medida, giro ?? Quaternion.identity));

        /// <summary>Tope de ocho lados: en uno cuadrado las balas se pararían en el aire, delante de lo redondo.</summary>
        /// <param name="centro">A media altura.</param>
        public void ChoqueRedondo(Vector3 centro, float radio, float alto, Quaternion giro)
        {
            for (var k = 0; k < 4; k++)
                choques.Add((centro, new Vector3(radio * 1.86f, alto, radio * 0.77f), giro * Quaternion.Euler(0f, k * 45f, 0f)));
        }

        /// <summary>Lo que hay debajo de una rampa, macizo: nadie se mete dentro ni por los lados ni por detrás.</summary>
        /// <param name="pie">Centro del borde de abajo.</param>
        public void Relleno(Vector3 pie, Quaternion giro, float ancho, float alto, float fondo, int peldanos)
        {
            // Una caja dentro de otra, cada una un poco más alta y más corta. Ninguna asoma por encima de la rampa.
            for (var k = 1; k < peldanos; k += 2)
            {
                var (h, z) = (alto * k / peldanos, fondo * k / peldanos);
                Choque(pie + giro * new Vector3(0f, h / 2f, (z + fondo) / 2f), new Vector3(ancho, h, fondo - z), giro);
            }
        }

        /// <param name="ocupa">El sitio que se deja libre alrededor para las plantas, si es más que el tronco.</param>
        public void ChoqueDeTronco(Vector3 centro, float radio, float alto, float ocupa = 0f) => troncos.Add((centro, radio, alto, Mathf.Max(radio, ocupa)));
        public void Antorcha(Vector3 lugar, Color color, float alcance) => antorchas.Add((lugar, color, alcance));

        /// <summary>Muro en ruinas: tramos de distinta altura con piedras sueltas encima.</summary>
        /// <param name="ruina">Cuánto baja la altura de un tramo a otro, de 0 a 1.</param>
        /// <param name="huecos">Desde, hasta, abajo y arriba de cada puerta o ventana, en metros a lo largo del muro.</param>
        public void Muro(string material, Vector3 a, Vector3 b, float alto, float grosor, float ruina, float musgo,
            params (float desde, float hasta, float abajo, float arriba)[] huecos)
        {
            var largo = Vector3.Distance(a, b);
            var eje = (b - a) / largo;
            var giro = Quaternion.LookRotation(Vector3.Cross(eje, Vector3.up), Vector3.up);
            var cortes = new List<float> { 0f };
            while (cortes[^1] < largo - 0.9f)
                cortes.Add(Mathf.Min(cortes[^1] + Azar(1.1f, 2f), largo));
            cortes[^1] = largo;
            foreach (var (desde, hasta, _, _) in huecos)
                cortes.AddRange(new[] { desde, hasta });
            cortes = cortes.Distinct().OrderBy(c => c).ToList();
            // Los trozos muy cortos se juntan con el de al lado, salvo en los bordes de una puerta.
            for (var i = cortes.Count - 2; i > 0; i--)
                if (!huecos.Any(h => h.desde == cortes[i] || h.hasta == cortes[i]) && (cortes[i + 1] - cortes[i] < 0.5f || cortes[i] - cortes[i - 1] < 0.5f))
                    cortes.RemoveAt(i);

            var nivel = Azar(0f, 40f);
            float Altura(float x) => alto * (1f - ruina * Mathf.Clamp01(Escultor.Ruido(new Vector3(x * 0.33f + nivel, nivel, 0f)) * 1.5f - 0.25f));
            for (var i = 0; i + 1 < cortes.Count; i++)
            {
                var (desde, hasta) = (cortes[i], cortes[i + 1]);
                var medio = (desde + hasta) / 2f;
                var cima = Mathf.Round(Altura(medio) / 0.3f) * 0.3f;
                var hueco = huecos.FirstOrDefault(h => medio > h.desde && medio < h.hasta);
                var tramos = hueco.arriba <= 0f ? new[] { (0f, cima) } : new[] { (0f, hueco.abajo), (hueco.arriba, Mathf.Max(cima, hueco.arriba + 0.5f)) };
                foreach (var (abajo, arriba) in tramos)
                {
                    if (arriba - abajo < 0.05f)
                        continue;
                    var centro = a + eje * medio + Vector3.up * ((abajo + arriba) / 2f);
                    Bloque(material, centro, new Vector3(hasta - desde + 0.005f, arriba - abajo, grosor), giro, 0.03f, musgo, conBase: abajo > 0f, corrida: false);
                    // Remate de piedras sueltas; a algunas se las llevó el tiempo.
                    if (arriba < 0.8f || arriba == hueco.abajo && hueco.arriba > 0f)
                        continue;
                    for (var x = desde; x < hasta - 0.25f;)
                    {
                        var ancho = Mathf.Min(Azar(0.45f, 0.95f), hasta - x);
                        if (Azar(0f, 1f) > ruina * 0.5f)
                        {
                            var grueso = Azar(0.16f, 0.26f);
                            Bloque("roca", a + eje * (x + ancho / 2f) + Vector3.up * (arriba + grueso / 2f - 0.01f) + giro * new Vector3(0f, 0f, Azar(-0.03f, 0.03f)),
                                new Vector3(ancho - 0.02f, grueso, grosor + Azar(0.04f, 0.14f)), giro * Quaternion.Euler(0f, Azar(-3f, 3f), Azar(-1.5f, 1.5f)), 0.045f, musgo + 0.12f, choca: false, conBase: true);
                        }
                        x += ancho;
                    }
                }
            }
        }

        /// <summary>Tronco o palo de una punta a otra, más fino al final si hace falta. No frena a nadie por sí solo.</summary>
        public void Madero(string material, Vector3 a, Vector3 b, float radioA, float radioB, int lados, Color tono, float musgo, string tapas = null)
        {
            var eje = (b - a).normalized;
            var giro = Quaternion.FromToRotation(Vector3.up, eje);
            var color = tono * Azar(0.88f, 1.08f);
            color.a = 1f;
            var (salto, escala, largo) = (new Vector2(Azar(0f, 1f), Azar(0f, 1f)), 1f / MetrosPorTextura[material], Vector3.Distance(a, b));
            Vector3 Dir(int i) => giro * new Vector3(Mathf.Cos(i * Mathf.PI * 2f / lados), 0f, Mathf.Sin(i * Mathf.PI * 2f / lados));
            var vuelta = Mathf.PI * (radioA + radioB) * escala / lados;
            for (var i = 0; i < lados; i++)
            {
                // De izquierda a derecha visto desde fuera: al revés se vería el tronco por dentro.
                var (d, e) = (Dir(i), Dir(i + 1));
                caras.Add(new Cara
                {
                    material = material, esquinas = new[] { a + d * radioA, a + e * radioA, b + e * radioB, b + d * radioB }, normales = new[] { d, e, e, d }, tono = color, musgo = musgo,
                    uv = new[] { new Vector2(i * vuelta, 0f), new Vector2((i + 1) * vuelta, 0f), new Vector2((i + 1) * vuelta, largo * escala), new Vector2(i * vuelta, largo * escala) }.Select(q => q + salto).ToArray()
                });
            }
            if (tapas == null)
                return;
            for (var i = 0; i < lados; i++)
            {
                Triangulo(tapas, a, a + Dir(i) * radioA, a + Dir(i + 1) * radioA, -eje, color, musgo);
                Triangulo(tapas, b, b + Dir(i) * radioB, b + Dir(i + 1) * radioB, eje, color, musgo);
            }
        }

        /// <param name="mira">Hacia qué lado se ve.</param>
        public void Triangulo(string material, Vector3 a, Vector3 b, Vector3 c, Vector3 mira, Color tono, float musgo)
        {
            if (Vector3.Dot(Vector3.Cross(c - a, b - a), mira) < 0f)
                (b, c) = (c, b);
            Cuadro(material, new[] { a, b, c, c }, Enumerable.Repeat(mira.normalized, 4).ToArray(), tono, musgo);
        }

        /// <summary>Escalera de piedra. Por debajo lleva una rampa lisa, para subir sin tropiezos.</summary>
        /// <param name="pie">Centro del borde de abajo.</param>
        /// <param name="sube">Hacia dónde sube.</param>
        /// <param name="alAire">Sin muros a los lados: se tapan, para que no se vea hueca.</param>
        public void Escalera(string material, Vector3 pie, Vector3 sube, float ancho, float alto, float fondo, float musgo, bool alAire = false)
        {
            var giro = Quaternion.LookRotation(sube, Vector3.up);
            var peldanos = Mathf.RoundToInt(alto / 0.25f);
            var (contra, huella) = (alto / peldanos, fondo / peldanos);
            for (var i = 0; i < peldanos; i++)
            {
                for (var x = -ancho / 2f; x < ancho / 2f - 0.05f;)
                {
                    var largo = Azar(0.8f, 1.7f);
                    if (x + largo > ancho / 2f - 0.5f)
                        largo = ancho / 2f - x;
                    var fondoReal = huella + 0.22f;
                    Bloque(material, pie + giro * new Vector3(x + largo / 2f, (i + 0.5f) * contra - 0.02f + Azar(-0.012f, 0.012f), i * huella + fondoReal / 2f + Azar(-0.02f, 0.02f)),
                        new Vector3(largo - 0.012f, contra + 0.04f, fondoReal), giro * Quaternion.Euler(0f, Azar(-0.8f, 0.8f), 0f), 0.03f, musgo, choca: false);
                    x += largo;
                }
            }
            var angulo = Mathf.Atan2(alto, fondo) * Mathf.Rad2Deg;
            var rampa = giro * Quaternion.Euler(-angulo, 0f, 0f);
            var largoRampa = Mathf.Sqrt(alto * alto + fondo * fondo);
            Choque(pie + giro * new Vector3(0f, alto / 2f, fondo / 2f) - rampa * Vector3.up * 0.3f + Vector3.up * contra * 0.35f, new Vector3(ancho, 0.6f, largoRampa + 0.1f), rampa);
            Relleno(pie, giro, ancho, alto, fondo, peldanos);
            if (!alAire)
                return;
            foreach (var lado in new[] { -1f, 1f })
            for (var i = 1; i < peldanos; i++)
                Lamina(material, pie + giro * new Vector3(lado * (ancho / 2f - 0.03f), i * contra / 2f, (i + 0.5f) * huella), giro * Vector3.forward * (lado * huella), Vector3.up * (i * contra), Color.white * 0.9f, musgo);
        }

        /// <summary>Columna de tambores. Con "rota" le falta la parte de arriba.</summary>
        public void Columna(Vector3 pie, float alto, float radio, bool rota, float musgo)
        {
            Bloque("roca", pie + Vector3.up * 0.14f, new Vector3(radio * 2.9f, 0.28f, radio * 2.9f), Quaternion.Euler(0f, Azar(-2f, 2f), 0f), 0.04f, musgo);
            var y = 0.28f;
            var fin = rota ? alto : alto - 0.3f;
            while (y < fin - 0.05f)
            {
                var h = Mathf.Min(Azar(0.55f, 0.85f), fin - y);
                var corrido = pie + new Vector3(Azar(-0.02f, 0.02f), y, Azar(-0.02f, 0.02f));
                Tambor(corrido, Quaternion.Euler(0f, Azar(0f, 360f), 0f), radio * Azar(0.97f, 1.02f), h, musgo, rota && y + h > fin - 0.05f);
                y += h;
            }
            if (!rota)
                Bloque("roca", pie + Vector3.up * (alto - 0.15f), new Vector3(radio * 2.8f, 0.3f, radio * 2.8f), Quaternion.Euler(0f, Azar(-2f, 2f), 0f), 0.05f, musgo, choca: false, conBase: true);
            ChoqueRedondo(pie + Vector3.up * (alto / 2f), radio, alto, Quaternion.identity);
        }

        public void Tambor(Vector3 pie, Quaternion giro, float radio, float alto, float musgo, bool conTapas, string material = "arenisca",
            string tapas = "roca", Color? color = null)
        {
            const int lados = 14;
            var tono = (color ?? Color.white) * Azar(0.88f, 1.08f);
            tono.a = 1f;
            var salto = new Vector2(Azar(0f, 1f), Azar(0f, 1f));
            var escala = 1f / MetrosPorTextura[material];
            Vector3 Dir(int i) => new(Mathf.Cos(i * Mathf.PI * 2f / lados), 0f, Mathf.Sin(i * Mathf.PI * 2f / lados));
            for (var i = 0; i < lados; i++)
            {
                var (a, b) = (Dir(i), Dir(i + 1));
                // Los cantos de arriba y abajo se meten un poco y marcan la junta.
                var cotas = new[] { (0f, radio * 0.965f), (0.045f, radio), (alto - 0.045f, radio), (alto, radio * 0.965f) };
                for (var k = 0; k < 3; k++)
                {
                    var ((y0, r0), (y1, r1)) = (cotas[k], cotas[k + 1]);
                    var caida = k == 0 ? -0.8f : k == 2 ? 0.8f : 0f;
                    var esquinas = new[] { a * r0 + Vector3.up * y0, b * r0 + Vector3.up * y0, b * r1 + Vector3.up * y1, a * r1 + Vector3.up * y1 };
                    var normales = new[] { a, b, b, a }.Select(d => giro * (d + Vector3.up * caida).normalized).ToArray();
                    if (Vector3.Dot(Vector3.Cross(esquinas[3] - esquinas[0], esquinas[1] - esquinas[0]), a) < 0f)
                        (esquinas, normales) = (new[] { esquinas[1], esquinas[0], esquinas[3], esquinas[2] }, new[] { normales[1], normales[0], normales[3], normales[2] });
                    float U(Vector3 p) => (Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg + 720f) % 360f;
                    var (u0, u1) = (U(esquinas[0]), U(esquinas[1]));
                    if (Mathf.Abs(u0 - u1) > 180f)
                        (u0, u1) = (u0 < u1 ? u0 + 360f : u0, u1 < u0 ? u1 + 360f : u1);
                    float V(int e) => esquinas[e].y * escala + salto.y;
                    var vuelta = radio * Mathf.Deg2Rad * escala;
                    caras.Add(new Cara
                    {
                        material = material, esquinas = esquinas.Select(e => pie + giro * e).ToArray(), normales = normales, tono = tono, musgo = musgo,
                        uv = new[] { new Vector2(u0 * vuelta, V(0)), new Vector2(u1 * vuelta, V(1)), new Vector2(u1 * vuelta, V(2)), new Vector2(u0 * vuelta, V(3)) }
                    });
                }
                if (!conTapas)
                    continue;
                foreach (var (y, arriba) in new[] { (0f, -1f), (alto, 1f) })
                {
                    var tapa = new[] { Vector3.up * y, a * radio * 0.965f + Vector3.up * y, b * radio * 0.965f + Vector3.up * y };
                    if (Vector3.Cross(tapa[2] - tapa[0], tapa[1] - tapa[0]).y * arriba < 0f)
                        (tapa[1], tapa[2]) = (tapa[2], tapa[1]);
                    Cuadro(tapas, new[] { tapa[0], tapa[1], tapa[2], tapa[2] }.Select(p => pie + giro * p).ToArray(),
                        Enumerable.Repeat(giro * Vector3.up * arriba, 4).ToArray(), tono, musgo + 0.1f);
                }
            }
        }

        // --- Formas propias -------------------------------------------------------

        /// <summary>Malla esculpida y ya aligerada, para poner varias iguales.</summary>
        public sealed class Molde
        {
            public Vector3[] puntos, normales;
            public Color[] tonos;
            public int[] triangulos;
        }

        /// <param name="caras">Triángulos que se le dejan.</param>
        public static Molde Esculpir(Func<Vector3, float> forma, Vector3 desde, Vector3 hasta, float paso, int caras, Func<Vector3, Color> pintura = null)
        {
            var pieza = new Pieza
            {
                nombre = "molde", forma = forma, desde = desde, hasta = hasta, paso = paso,
                pintura = p => new Pintura(pintura?.Invoke(p) ?? Color.white, 0f)
            };
            var malla = Escultor.Esculpir(pieza, new[] { pieza });
            var (puntos, normales, colores) = (malla.vertices, malla.normals, malla.colors);
            var (p2, t2) = Simplificador.Reducir(puntos, malla.triangles, caras, null, out var origen);
            Object.DestroyImmediate(malla);
            return new Molde
            {
                puntos = p2, triangulos = t2, normales = origen.Select(o => normales[o]).ToArray(),
                // El alfa trae los rincones, medidos de cerca.
                tonos = origen.Select(o => { var c = colores[o] * Mathf.Lerp(0.45f, 1f, colores[o].a); c.a = 1f; return c; }).ToArray()
            };
        }

        /// <param name="choca">Con true frena a los jugadores y a las balas.</param>
        /// <param name="conHuecos">Las caras con que se frena a los jugadores en lo que tiene entrantes, como las raíces de un árbol. Con 0 se redondea.</param>
        public void Poner(Molde molde, string material, Vector3 lugar, Quaternion giro, float tamano, float musgo, bool choca, bool vertical = false,
            Color? tono = null, int conHuecos = 0)
        {
            var (puntos, normales) = (molde.puntos.Select(p => lugar + giro * p * tamano).ToArray(), molde.normales.Select(n => giro * n).ToArray());
            var escala = 1f / MetrosPorTextura[material];
            // Cada punto se repite en las caras que miran a otro lado, porque ahí la textura entra por otro eje.
            var indices = new Dictionary<(int, int), int>();
            var (de, uv, triangulos) = (new List<int>(), new List<Vector2>(), new List<int>());
            for (var c = 0; c < molde.triangulos.Length; c += 3)
            {
                var (i, j, k) = (molde.triangulos[c], molde.triangulos[c + 1], molde.triangulos[c + 2]);
                var n = Vector3.Cross(puntos[j] - puntos[i], puntos[k] - puntos[i]);
                var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y) * (vertical ? 0.3f : 1f), Mathf.Abs(n.z));
                var eje = a.x > a.y && a.x > a.z ? 0 : a.y > a.z ? 1 : 2;
                foreach (var v in new[] { i, j, k })
                {
                    if (!indices.TryGetValue((v, eje), out var numero))
                    {
                        indices[(v, eje)] = numero = de.Count;
                        de.Add(v);
                        var p = puntos[v];
                        uv.Add((eje == 0 ? new Vector2(p.z, p.y) : eje == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) * escala);
                    }
                    triangulos.Add(numero);
                }
            }
            var mezcla = tono ?? Color.white;
            libres.Add(new Libre
            {
                material = material, puntos = de.Select(v => puntos[v]).ToArray(), normales = de.Select(v => normales[v]).ToArray(),
                uv = uv.ToArray(), tonos = de.Select(v => molde.tonos[v] * mezcla).ToArray(), triangulos = triangulos.ToArray(), musgo = musgo
            });
            if (choca)
                choquesDeMalla.Add((MallaDeChoque(molde, conHuecos), lugar, giro, tamano, conHuecos == 0));
        }

        readonly Dictionary<Molde, Mesh> mallasDeChoque = new();

        Mesh MallaDeChoque(Molde molde, int caras)
        {
            if (mallasDeChoque.TryGetValue(molde, out var malla))
                return malla;
            var (p, t) = Simplificador.Reducir(molde.puntos, molde.triangulos, Mathf.Min(molde.triangulos.Length / 3, caras > 0 ? caras : 160), null, out _);
            malla = new Mesh { name = "choque" + mallasDeChoque.Count, vertices = p, triangles = t };
            return mallasDeChoque[molde] = malla;
        }

        /// <summary>Hoja o ramaje: una tira que se dobla desde la base.</summary>
        /// <param name="sitio">Qué dibujo de la imagen de hojas.</param>
        /// <param name="cae">Grados que se dobla hacia abajo de la base a la punta.</param>
        /// <param name="claro">Cuánta luz llega a cada sitio. Si no se dice, al pie llega menos.</param>
        public void Hoja(Rect sitio, Vector3 pie, Quaternion giro, float ancho, float alto, int tramos, float cae, Color tono, Func<Vector3, float> claro = null)
        {
            var (puntos, normales, uv, tonos, triangulos) = (new List<Vector3>(), new List<Vector3>(), new List<Vector2>(), new List<Color>(), new List<int>());
            var (p, inclina) = (Vector3.zero, 0f);
            for (var i = 0; i <= tramos; i++)
            {
                var v = i / (float)tramos;
                var arriba = Quaternion.Euler(inclina, 0f, 0f) * Vector3.up;
                foreach (var lado in new[] { -0.5f, 0.5f })
                {
                    puntos.Add(pie + giro * (p + Vector3.right * (lado * ancho)));
                    normales.Add(giro * Quaternion.Euler(inclina, 0f, 0f) * Vector3.back);
                    uv.Add(new Vector2(sitio.x + (lado + 0.5f) * sitio.width, sitio.y + v * sitio.height));
                    tonos.Add(tono * (claro?.Invoke(puntos[^1]) ?? Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(v * 2f))));
                }
                if (i < tramos)
                    triangulos.AddRange(new[] { i * 2, i * 2 + 2, i * 2 + 3, i * 2, i * 2 + 3, i * 2 + 1 });
                p += arriba * (alto / tramos);
                inclina += cae / tramos;
            }
            libres.Add(new Libre
            {
                material = "hojas", esHoja = true, puntos = puntos.ToArray(), normales = normales.ToArray(), uv = uv.ToArray(),
                tonos = tonos.ToArray(), triangulos = triangulos.ToArray()
            });
        }
    }
}
