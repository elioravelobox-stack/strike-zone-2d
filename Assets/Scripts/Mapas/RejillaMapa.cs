using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>
    /// Por dónde se puede caminar, en sitios separados un metro: el suelo, las rampas y escaleras y las azoteas a las que llevan. Se
    /// calcula al entrar en el mapa.
    /// </summary>
    public sealed class RejillaMapa
    {
        // Lo que se sube o se baja de un paso, y lo empinada que puede ser una cuesta: como quien juega.
        const float Escalon = 0.38f;
        // Lo que se baja de un salto yendo de frente.
        const float Bajada = 0.75f;
        const float Cuesta = 0.68f;
        const float Techo = 30f;
        // Entre un sitio y el siguiente se mira el suelo cada tantos metros: una lona o una baranda caben entre dos sitios libres.
        const float Tramo = 0.25f;
        // Lo que se aparta de las paredes: menos al moverse que al elegir por dónde ir, para que siempre quepa.
        const float AnchoAlElegir = 0.45f;
        const float AnchoAlPasar = 0.42f;
        const float AnchoAlAndar = 0.35f;

        static readonly RaycastHit[] golpes = new RaycastHit[24];

        readonly int medio;
        readonly int lado;
        // Los sitios de cada cuadro van seguidos: desde primero[cuadro] hasta primero[cuadro + 1].
        readonly int[] primero;
        readonly List<Vector3> sitios = new();
        readonly List<int>[] vecinos;
        // Lo que está unido entre sí. Un patio cerrado queda fuera: de ahí no se sale andando.
        readonly bool[] unido;
        readonly int[] unidos;

        /// <param name="medio">Metros del centro del mapa al borde.</param>
        public RejillaMapa(float medio)
        {
            this.medio = Mathf.FloorToInt(medio) - 1;
            lado = this.medio * 2 + 1;
            primero = new int[lado * lado + 1];
            for (var i = 0; i < lado * lado; i++)
            {
                primero[i] = sitios.Count;
                BuscarSuelos(new Vector3(i % lado - this.medio, 0f, i / lado - this.medio));
            }
            primero[^1] = sitios.Count;

            vecinos = new List<int>[sitios.Count];
            for (var a = 0; a < vecinos.Length; a++)
                vecinos[a] = new List<int>(4);
            for (var i = 0; i < lado * lado; i++)
            {
                if (i % lado + 1 < lado)
                    Unir(i, i + 1);
                if (i + lado < lado * lado)
                    Unir(i, i + lado);
            }

            var visto = new bool[sitios.Count];
            var mayor = new List<int>();
            for (var i = 0; i < visto.Length; i++)
            {
                if (visto[i])
                    continue;
                visto[i] = true;
                var trozo = new List<int> { i };
                for (var k = 0; k < trozo.Count; k++)
                    foreach (var j in vecinos[trozo[k]])
                        if (!visto[j])
                        {
                            visto[j] = true;
                            trozo.Add(j);
                        }
                if (trozo.Count > mayor.Count)
                    mayor = trozo;
            }
            unido = new bool[sitios.Count];
            foreach (var i in mayor)
                unido[i] = true;
            unidos = mayor.ToArray();
        }

        /// <summary>Todos los sitios a los que se llega andando.</summary>
        public IEnumerable<Vector3> Sitios
        {
            get
            {
                foreach (var i in unidos)
                    yield return sitios[i];
            }
        }

        // En un mismo cuadro puede haber varios, uno encima de otro: la calle y la azotea.
        void BuscarSuelos(Vector3 cuadro)
        {
            var cuantos = Physics.RaycastNonAlloc(cuadro + Vector3.up * Techo, Vector3.down, golpes, Techo + 2f, Capas.Mapa);
            System.Array.Sort(golpes, 0, cuantos, PorAltura.Uno);
            var ultimo = float.MaxValue;
            for (var k = 0; k < cuantos; k++)
            {
                var y = golpes[k].point.y;
                if (golpes[k].normal.y < Cuesta || ultimo - y < 1f || !Cabe(new Vector3(cuadro.x, y, cuadro.z), AnchoAlElegir))
                    continue;
                sitios.Add(new Vector3(cuadro.x, y, cuadro.z));
                ultimo = y;
            }
        }

        sealed class PorAltura : IComparer<RaycastHit>
        {
            public static readonly PorAltura Uno = new();
            public int Compare(RaycastHit a, RaycastHit b) => b.point.y.CompareTo(a.point.y);
        }

        void Unir(int cuadroA, int cuadroB)
        {
            for (var a = primero[cuadroA]; a < primero[cuadroA + 1]; a++)
                for (var b = primero[cuadroB]; b < primero[cuadroB + 1]; b++)
                {
                    if (Mathf.Abs(sitios[a].y - sitios[b].y) > 1.1f || !SePasa(sitios[a], sitios[b], AnchoAlPasar))
                        continue;
                    vecinos[a].Add(b);
                    vecinos[b].Add(a);
                }
        }

        /// <summary>Si se va andando en línea recta de un sitio a otro sin chocar, subir de golpe ni caerse.</summary>
        static bool SePasa(Vector3 a, Vector3 b, float ancho)
        {
            var hacia = Vector3.ProjectOnPlane(b - a, Vector3.up);
            var pasos = Mathf.Max(1, Mathf.CeilToInt(hacia.magnitude / Tramo));
            var p = a;
            for (var k = 1; k <= pasos; k++)
            {
                var q = a + hacia * (k / (float)pasos);
                q.y = p.y;
                if (!Pisar(ref q) || k < pasos && !Cabe(q, ancho))
                    return false;
                p = q;
            }
            return Mathf.Abs(p.y - b.y) < Escalon;
        }

        /// <summary>Pone los pies en el suelo que haya a su altura. False si es un escalón muy alto o no hay donde pisar.</summary>
        static bool Pisar(ref Vector3 p)
        {
            if (!Physics.Raycast(p + Vector3.up * 0.7f, Vector3.down, out var suelo, 0.7f + Escalon, Capas.Mapa)
                || suelo.normal.y < Cuesta || suelo.point.y > p.y + Escalon)
                return false;
            p.y = suelo.point.y;
            return true;
        }

        // Por debajo queda libre lo que se sube de un paso, también en una cuesta.
        static bool Cabe(Vector3 p, float ancho) =>
            !Physics.CheckCapsule(p + Vector3.up * (ancho + Escalon), p + Vector3.up * 1.5f, ancho, Capas.Mapa | Capas.Limite);

        /// <summary>Si alguien puede estar de pie ahí.</summary>
        public bool Cabe(Vector3 p) => Mathf.Abs(p.x) < medio + 0.5f && Mathf.Abs(p.z) < medio + 0.5f && Cabe(p, AnchoAlAndar);

        /// <summary>
        /// El mismo sitio si desde él se puede ir andando al resto del mapa; si no, el más cercano desde el que sí. Rozando una pared
        /// tampoco vale: de ahí no cabría ningún paso.
        /// </summary>
        /// <param name="alCentro">Al centro del cuadro más cercano aunque el sitio parezca bueno.</param>
        public Vector3 AlCamino(Vector3 p, bool alCentro = false)
        {
            var cerca = Cercano(p);
            var mismo = p;
            return !alCentro && Llano(sitios[cerca] - p).magnitude < 0.75f && Pisar(ref mismo) && Mathf.Abs(mismo.y - sitios[cerca].y) < 1f && Cabe(mismo)
                ? mismo : sitios[cerca];
        }

        static Vector3 Llano(Vector3 v) => new(v.x, 0f, v.z);

        int Cuadro(Vector3 p) =>
            (Mathf.Clamp(Mathf.RoundToInt(p.z), -medio, medio) + medio) * lado + Mathf.Clamp(Mathf.RoundToInt(p.x), -medio, medio) + medio;

        // Arriba o abajo cuenta más: a dos metros por la escalera no se llega como a dos metros por la calle.
        static float Lejania(Vector3 a, Vector3 b) => Llano(a - b).sqrMagnitude + (a.y - b.y) * (a.y - b.y) * 4f;

        /// <summary>El sitio más cercano a un punto desde el que se llega al resto. El punto puede estar dentro de una pared.</summary>
        int Cercano(Vector3 p)
        {
            var (mejor, lejos) = (-1, 2.2f);
            var (x, z) = (Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.z));
            for (var dx = -1; dx <= 1; dx++)
            for (var dz = -1; dz <= 1; dz++)
            {
                if (Mathf.Abs(x + dx) > medio || Mathf.Abs(z + dz) > medio)
                    continue;
                var cuadro = Cuadro(new Vector3(x + dx, 0f, z + dz));
                for (var i = primero[cuadro]; i < primero[cuadro + 1]; i++)
                    if (unido[i] && Lejania(sitios[i], p) is var d && d < lejos)
                        (mejor, lejos) = (i, d);
            }
            if (mejor >= 0)
                return mejor;
            lejos = float.MaxValue;
            foreach (var i in unidos)
                if (Lejania(sitios[i], p) is var d && d < lejos)
                    (mejor, lejos) = (i, d);
            return mejor;
        }

        public Vector3 LugarLibre() => sitios[unidos[Random.Range(0, unidos.Length)]];

        /// <summary>Un sitio y los libres más cercanos a los que se llega andando desde él, sin que nadie quede encima de otro.</summary>
        public List<Vector3> Alrededor(Vector3 centro, int cuantos)
        {
            const float separacion = 1.9f;
            var lugares = new List<Vector3> { centro };
            var visto = new bool[sitios.Count];
            var cola = new Queue<int>();
            var aqui = Cercano(centro);
            cola.Enqueue(aqui);
            visto[aqui] = true;
            while (cola.Count > 0 && lugares.Count < cuantos)
            {
                var i = cola.Dequeue();
                if (lugares.TrueForAll(l => (l - sitios[i]).magnitude >= separacion))
                    lugares.Add(sitios[i]);
                foreach (var j in vecinos[i])
                {
                    if (visto[j])
                        continue;
                    visto[j] = true;
                    cola.Enqueue(j);
                }
            }
            return lugares;
        }

        /// <summary>Como <see cref="Ruta"/>, pero sin esquinas de sobra: cada tramo va recto hasta el punto más lejano al que se llega.</summary>
        public List<Vector3> Camino(Vector3 desde, Vector3 hasta)
        {
            var fin = Cercano(hasta);
            var ruta = Ruta(Cercano(desde), fin);
            var camino = new List<Vector3>();
            var aqui = desde;
            // Pegado a una esquina, primero se separa de ella.
            if (ruta.Count > 0 && !Recto(aqui, ruta[0]) && Despegue(aqui) is { } claro)
            {
                camino.Add(aqui = sitios[claro]);
                ruta = Ruta(claro, fin);
            }
            for (var i = 0; i < ruta.Count;)
            {
                var j = Mathf.Min(i + 14, ruta.Count - 1);
                while (j > i && !Recto(aqui, ruta[j]))
                    j -= j - i > 5 ? 2 : 1;
                camino.Add(aqui = ruta[j]);
                i = j + 1;
            }
            return camino;
        }

        /// <summary>El sitio más cercano al que se llega sin tropezar, o null.</summary>
        int? Despegue(Vector3 p)
        {
            int? mejor = null;
            var cerca = 2.6f;
            for (var x = -2; x <= 2; x++)
            for (var z = -2; z <= 2; z++)
            {
                var cuadro = Cuadro(p + new Vector3(x, 0f, z));
                for (var i = primero[cuadro]; i < primero[cuadro + 1]; i++)
                {
                    var hacia = Llano(sitios[i] - p);
                    if (!unido[i] || hacia.magnitude >= cerca)
                        continue;
                    var (cabe, q) = (true, p);
                    for (var d = 0.08f; cabe && d < hacia.magnitude; d += 0.08f)
                    {
                        q = new Vector3(p.x, q.y, p.z) + hacia.normalized * d;
                        cabe = Pisar(ref q) && Cabe(q);
                    }
                    if (cabe && Mathf.Abs(q.y - sitios[i].y) < Escalon)
                        (mejor, cerca) = (i, hacia.magnitude);
                }
            }
            return mejor;
        }

        /// <summary>
        /// Un paso al andar, siempre con los pies en el suelo: sube y baja las cuestas y no se tira de una azotea. Si algo estorba, resbala
        /// por la pared o lo rodea en vez de quedarse empujando.
        /// </summary>
        /// <param name="lado">Por dónde lo rodea, 1 o -1: siempre por el mismo, para no ir y venir.</param>
        public Vector3 Paso(Vector3 p, Vector3 paso, ref float lado)
        {
            if (Dar(p, paso, out var q) || Bajar(p, paso, out q))
                return q;
            var (x, z) = (new Vector3(paso.x, 0f, 0f), new Vector3(0f, 0f, paso.z));
            var minimo = paso.magnitude * 0.35f;
            if (x.magnitude > minimo && Dar(p, x, out q) || z.magnitude > minimo && Dar(p, z, out q))
                return q;
            for (var k = 0; k < 2; k++, lado = -lado)
                for (var angulo = 35f; angulo < 110f; angulo += 35f)
                    if (Dar(p, Quaternion.Euler(0f, angulo * lado, 0f) * paso, out q))
                        return q;
            return p;
        }

        bool Dar(Vector3 p, Vector3 paso, out Vector3 q)
        {
            q = p + paso;
            return Pisar(ref q) && Cabe(q);
        }

        // Bajarse de algo más alto que un escalón, para no quedarse subido. El cuerpo sigue a su altura hasta dejar atrás el borde.
        bool Bajar(Vector3 p, Vector3 paso, out Vector3 q)
        {
            q = p + paso;
            if (!Physics.Raycast(q + Vector3.up * 0.7f, Vector3.down, out var suelo, 0.7f + Bajada, Capas.Mapa) || suelo.point.y > p.y)
                return false;
            var abajo = new Vector3(q.x, suelo.point.y, q.z);
            if (suelo.normal.y >= Cuesta && Cabe(abajo))
                q = abajo;
            return Cabe(q);
        }

        static bool Recto(Vector3 a, Vector3 b)
        {
            // Por lo llano basta un barrido. Por una cuesta o en alto hay que mirar además dónde se pisa.
            if (Mathf.Abs(a.y - b.y) > 0.3f || a.y > 0.5f)
                return SePasa(a, b, AnchoAlPasar);
            var hacia = Llano(b - a);
            var (abajo, arriba) = (Vector3.up * (0.4f + Escalon), Vector3.up * 1.5f);
            // El barrido no ve lo que ya está rozando al empezar: pegado a una pared, la daría por libre.
            return Cabe(a, 0.4f) && !Physics.CapsuleCast(a + abajo, a + arriba, 0.4f, hacia.normalized, hacia.magnitude, Capas.Mapa | Capas.Limite)
                && SePisa(a, hacia);
        }

        // Un bordillo que no se puede subir no llega a estorbar al cuerpo.
        static bool SePisa(Vector3 a, Vector3 hacia)
        {
            var pasos = Mathf.CeilToInt(hacia.magnitude / 0.5f);
            var p = a;
            for (var k = 1; k <= pasos; k++)
            {
                var q = a + hacia * (k / (float)pasos);
                q.y = p.y;
                if (!Pisar(ref q))
                    return false;
                p = q;
            }
            return true;
        }

        /// <summary>Un sitio cercano donde no lo vean desde un punto, o null si no encuentra ninguno.</summary>
        public Vector3? Escondite(Vector3 desde, Vector3 peligro)
        {
            Vector3? mejor = null;
            var nota = float.MaxValue;
            for (var n = 0; n < 40; n++)
            {
                var azar = Random.insideUnitCircle * 13f;
                var cuadro = Cuadro(desde + new Vector3(azar.x, 0f, azar.y));
                for (var i = primero[cuadro]; i < primero[cuadro + 1]; i++)
                {
                    var sitio = sitios[i];
                    if (!unido[i] || Mathf.Abs(sitio.y - desde.y) > 1.5f || !Physics.Linecast(peligro, sitio + Vector3.up * 1.5f, Capas.Vista)
                        || !Physics.Linecast(peligro, sitio + Vector3.up * 0.7f, Capas.Vista))
                        continue;
                    // Cerca de aquí y sin tener que pasar por delante de él.
                    var suya = (sitio - desde).magnitude - 0.35f * (sitio - peligro).magnitude;
                    if (suya < nota)
                        (mejor, nota) = (sitio, suya);
                }
            }
            return mejor;
        }

        /// <summary>Camino más corto, o vacío si no se puede llegar.</summary>
        List<Vector3> Ruta(int inicio, int fin)
        {
            // Se busca desde el final, para leer el camino ya en orden.
            var siguiente = new int[sitios.Count];
            System.Array.Fill(siguiente, -1);
            var cola = new Queue<int>();
            siguiente[fin] = fin;
            cola.Enqueue(fin);
            while (cola.Count > 0 && siguiente[inicio] < 0)
            {
                var i = cola.Dequeue();
                foreach (var j in vecinos[i])
                {
                    if (siguiente[j] >= 0)
                        continue;
                    siguiente[j] = i;
                    cola.Enqueue(j);
                }
            }

            var ruta = new List<Vector3>();
            if (siguiente[inicio] < 0)
                return ruta;
            for (var i = inicio; i != fin;)
            {
                i = siguiente[i];
                ruta.Add(sitios[i]);
            }
            return ruta;
        }
    }
}
