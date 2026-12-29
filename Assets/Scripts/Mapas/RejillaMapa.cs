using System.Collections.Generic;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Por dónde se puede caminar a ras de suelo, en cuadros de un metro. Se calcula al entrar en el mapa.</summary>
    public sealed class RejillaMapa
    {
        readonly int medio;
        readonly int lado;
        readonly bool[] libre;
        // Si se pasa de cada cuadro al siguiente hacia la derecha y hacia delante. Una lona o una baranda caben entre dos cuadros libres.
        readonly bool[] derecha, delante;
        // Lo que está unido entre sí. Un patio cerrado queda fuera: de ahí no se sale andando.
        readonly bool[] unido;

        /// <param name="medio">Metros del centro del mapa al borde.</param>
        public RejillaMapa(float medio)
        {
            this.medio = Mathf.FloorToInt(medio) - 1;
            lado = this.medio * 2 + 1;
            libre = new bool[lado * lado];
            for (var i = 0; i < libre.Length; i++)
            {
                var pie = Centro(i);
                libre[i] = !Physics.CheckCapsule(pie + Vector3.up * 0.6f, pie + Vector3.up * 1.5f, 0.45f, Capas.Mapa | Capas.Limite);
            }

            (derecha, delante) = (new bool[libre.Length], new bool[libre.Length]);
            for (var i = 0; i < libre.Length; i++)
            {
                derecha[i] = i % lado + 1 < lado && Pasa(i, i + 1);
                delante[i] = i + lado < libre.Length && Pasa(i, i + lado);
            }

            var visto = new bool[libre.Length];
            var mayor = new List<int>();
            for (var i = 0; i < libre.Length; i++)
            {
                if (!libre[i] || visto[i])
                    continue;
                visto[i] = true;
                var trozo = new List<int> { i };
                for (var k = 0; k < trozo.Count; k++)
                    foreach (var j in Vecinos(trozo[k]))
                        if (libre[j] && !visto[j])
                        {
                            visto[j] = true;
                            trozo.Add(j);
                        }
                if (trozo.Count > mayor.Count)
                    mayor = trozo;
            }
            unido = new bool[libre.Length];
            foreach (var i in mayor)
                unido[i] = true;
        }

        /// <summary>
        /// El mismo sitio si desde él se puede ir andando al resto del mapa; si no, el más cercano desde el que sí. Rozando una pared
        /// tampoco vale: de ahí no cabría ningún paso.
        /// </summary>
        /// <param name="alCentro">Al centro del cuadro más cercano aunque el sitio parezca bueno.</param>
        public Vector3 AlCamino(Vector3 p, bool alCentro = false)
        {
            var cuadro = Cuadro(p);
            if (!alCentro && unido[cuadro] && Cabe(p))
                return p;
            var (mejor, lejos) = (cuadro, float.MaxValue);
            for (var i = 0; i < unido.Length; i++)
            {
                var d = (Centro(i) - p).sqrMagnitude;
                if (unido[i] && d < lejos)
                    (mejor, lejos) = (i, d);
            }
            return Centro(mejor);
        }

        bool Pasa(int a, int b)
        {
            var medio = (Centro(a) + Centro(b)) / 2f;
            return !Physics.CheckCapsule(medio + Vector3.up * 0.6f, medio + Vector3.up * 1.5f, libre[a] && libre[b] ? 0.4f : 0.3f, Capas.Mapa | Capas.Limite);
        }

        Vector3 Centro(int i) => new(i % lado - medio, 0f, i / lado - medio);

        int Cuadro(Vector3 p) =>
            (Mathf.Clamp(Mathf.RoundToInt(p.z), -medio, medio) + medio) * lado + Mathf.Clamp(Mathf.RoundToInt(p.x), -medio, medio) + medio;

        public Vector3 LugarLibre()
        {
            int i;
            do
                i = Random.Range(0, libre.Length);
            while (!unido[i]);
            return Centro(i);
        }

        /// <summary>Un sitio y los libres más cercanos a los que se llega andando desde él, sin que nadie quede encima de otro.</summary>
        public List<Vector3> Alrededor(Vector3 centro, int cuantos)
        {
            const float separacion = 1.9f;
            var lugares = new List<Vector3> { centro };
            var visto = new bool[libre.Length];
            var cola = new Queue<int>();
            cola.Enqueue(Cuadro(centro));
            visto[Cuadro(centro)] = true;
            while (cola.Count > 0 && lugares.Count < cuantos)
            {
                var i = cola.Dequeue();
                if (lugares.TrueForAll(l => (l - Centro(i)).magnitude >= separacion))
                    lugares.Add(Centro(i));
                foreach (var j in Vecinos(i))
                {
                    if (visto[j] || !libre[j])
                        continue;
                    visto[j] = true;
                    cola.Enqueue(j);
                }
            }
            return lugares;
        }

        /// <summary>Si alguien puede estar de pie ahí.</summary>
        public bool Cabe(Vector3 p) => Mathf.Abs(p.x) < medio + 0.5f && Mathf.Abs(p.z) < medio + 0.5f
            && !Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.5f, 0.3f, Capas.Mapa | Capas.Limite);

        /// <summary>Como <see cref="Ruta"/>, pero sin esquinas de sobra: cada tramo va recto hasta el punto más lejano al que se llega.</summary>
        public List<Vector3> Camino(Vector3 desde, Vector3 hasta)
        {
            var ruta = Ruta(desde, Cercano(hasta));
            var camino = new List<Vector3>();
            var aqui = Vector3.ProjectOnPlane(desde, Vector3.up);
            // Pegado a una esquina, primero se separa de ella.
            if (ruta.Count > 0 && !Recto(aqui, ruta[0]) && Despegue(aqui) is { } claro)
            {
                camino.Add(aqui = claro);
                ruta = Ruta(claro, Cercano(hasta));
            }
            for (var i = 0; i < ruta.Count;)
            {
                var j = Mathf.Min(i + 14, ruta.Count - 1);
                while (j > i && !Recto(aqui, ruta[j]))
                    j--;
                camino.Add(aqui = ruta[j]);
                i = j + 1;
            }
            return camino;
        }

        /// <summary>El centro de cuadro más cercano al que se llega sin tropezar, o null.</summary>
        Vector3? Despegue(Vector3 p)
        {
            Vector3? mejor = null;
            var cerca = 2.6f;
            for (var x = -2; x <= 2; x++)
            for (var z = -2; z <= 2; z++)
            {
                var i = Cuadro(p + new Vector3(x, 0f, z));
                var hacia = Centro(i) - p;
                if (!unido[i] || hacia.magnitude >= cerca)
                    continue;
                var cabe = true;
                for (var d = 0.08f; cabe && d < hacia.magnitude; d += 0.08f)
                    cabe = Cabe(p + hacia.normalized * d);
                if (cabe)
                    (mejor, cerca) = (Centro(i), hacia.magnitude);
            }
            return mejor;
        }

        /// <summary>Un paso al andar. Si algo estorba, resbala por la pared o lo rodea en vez de quedarse empujando.</summary>
        /// <param name="lado">Por dónde lo rodea, 1 o -1: siempre por el mismo, para no ir y venir.</param>
        public Vector3 Paso(Vector3 p, Vector3 paso, ref float lado)
        {
            if (Cabe(p + paso))
                return p + paso;
            var (x, z) = (new Vector3(paso.x, 0f, 0f), new Vector3(0f, 0f, paso.z));
            var minimo = paso.magnitude * 0.35f;
            if (x.magnitude > minimo && Cabe(p + x))
                return p + x;
            if (z.magnitude > minimo && Cabe(p + z))
                return p + z;
            for (var k = 0; k < 2; k++, lado = -lado)
                for (var angulo = 35f; angulo < 110f; angulo += 35f)
                {
                    var q = p + Quaternion.Euler(0f, angulo * lado, 0f) * paso;
                    if (Cabe(q))
                        return q;
                }
            return p;
        }

        static bool Recto(Vector3 a, Vector3 b)
        {
            var hacia = b - a;
            // El barrido no ve lo que ya está rozando al empezar: pegado a una pared, la daría por libre.
            return !Physics.CheckCapsule(a + Vector3.up * 0.6f, a + Vector3.up * 1.5f, 0.4f, Capas.Mapa | Capas.Limite)
                && !Physics.CapsuleCast(a + Vector3.up * 0.6f, a + Vector3.up * 1.5f, 0.4f, hacia.normalized, hacia.magnitude, Capas.Mapa | Capas.Limite);
        }

        /// <summary>El sitio libre más cercano a un punto, que puede estar dentro de una pared.</summary>
        Vector3 Cercano(Vector3 p)
        {
            var centro = Cuadro(p);
            if (libre[centro])
                return Centro(centro);
            var (mejor, lejos) = (centro, float.MaxValue);
            for (var i = 0; i < libre.Length; i++)
            {
                var d = (Centro(i) - p).sqrMagnitude;
                if (libre[i] && d < lejos)
                    (mejor, lejos) = (i, d);
            }
            return Centro(mejor);
        }

        /// <summary>Un sitio cercano donde no lo vean desde un punto, o null si no encuentra ninguno.</summary>
        public Vector3? Escondite(Vector3 desde, Vector3 peligro)
        {
            Vector3? mejor = null;
            var nota = float.MaxValue;
            for (var n = 0; n < 40; n++)
            {
                var azar = Random.insideUnitCircle * 13f;
                var i = Cuadro(desde + new Vector3(azar.x, 0f, azar.y));
                var sitio = Centro(i);
                if (!libre[i] || !Physics.Linecast(peligro, sitio + Vector3.up * 1.5f, Capas.Mapa) || !Physics.Linecast(peligro, sitio + Vector3.up * 0.7f, Capas.Mapa))
                    continue;
                // Cerca de aquí y sin tener que pasar por delante de él.
                var suya = (sitio - desde).magnitude - 0.35f * (sitio - peligro).magnitude;
                if (suya < nota)
                    (mejor, nota) = (sitio, suya);
            }
            return mejor;
        }

        IEnumerable<int> Vecinos(int i)
        {
            if (derecha[i])
                yield return i + 1;
            if (i % lado > 0 && derecha[i - 1])
                yield return i - 1;
            if (delante[i])
                yield return i + lado;
            if (i >= lado && delante[i - lado])
                yield return i - lado;
        }

        /// <summary>Camino más corto, o vacío si no se puede llegar.</summary>
        public List<Vector3> Ruta(Vector3 desde, Vector3 hasta)
        {
            // Se busca desde el final, para leer el camino ya en orden.
            var (inicio, fin) = (Cuadro(desde), Cuadro(hasta));
            var siguiente = new int[libre.Length];
            System.Array.Fill(siguiente, -1);
            var cola = new Queue<int>();
            siguiente[fin] = fin;
            cola.Enqueue(fin);
            while (cola.Count > 0 && siguiente[inicio] < 0)
            {
                var i = cola.Dequeue();
                foreach (var j in Vecinos(i))
                {
                    if (siguiente[j] >= 0 || !libre[j] && j != inicio)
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
                ruta.Add(Centro(i));
            }
            return ruta;
        }
    }
}
