using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LightWars.UI
{
    /// <summary>Un botón de la partida que se puede cambiar de sitio.</summary>
    public sealed class TipoMando
    {
        public readonly string Clave;
        /// <summary>Lo que se lee en el botón.</summary>
        public readonly string Rotulo;
        public readonly string Icono;
        public readonly bool SeDuplica;
        public readonly bool SeQuita;
        /// <summary>Dónde está mientras nadie lo mueva.</summary>
        public readonly PiezaMando Inicial;

        public TipoMando(string clave, string rotulo, string icono, bool seDuplica, bool seQuita, bool derecha, bool arriba, float x, float y, float tamano)
        {
            (Clave, Rotulo, Icono, SeDuplica, SeQuita) = (clave, rotulo, icono, seDuplica, seQuita);
            Inicial = new PiezaMando { clave = clave, derecha = derecha, arriba = arriba, x = x, y = y, tamano = tamano };
        }
    }

    /// <summary>Sitio y tamaño de un botón, medidos desde la esquina más cercana para que valgan en cualquier pantalla.</summary>
    [Serializable]
    public sealed class PiezaMando
    {
        public string clave;
        public bool derecha;
        public bool arriba;
        /// <summary>Del centro del botón a su esquina.</summary>
        public float x;
        public float y;
        public float tamano;

        public PiezaMando Copiar() => (PiezaMando)MemberwiseClone();

        /// <summary>Centro del botón, contado desde abajo a la izquierda.</summary>
        public Vector2 Centro(Vector2 pantalla) => new(derecha ? pantalla.x - x : x, arriba ? pantalla.y - y : y);

        public void Mover(Vector2 centro, Vector2 pantalla)
        {
            (derecha, arriba) = (centro.x > pantalla.x / 2f, centro.y > pantalla.y / 2f);
            (x, y) = (derecha ? pantalla.x - centro.x : centro.x, arriba ? pantalla.y - centro.y : centro.y);
        }

        public void Colocar(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(derecha ? 1f : 0f, arriba ? 1f : 0f);
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = new Vector2(derecha ? -x : x, arriba ? -y : y);
            rect.sizeDelta = Vector2.one * tamano;
        }
    }

    /// <summary>Dónde tiene cada uno sus botones. Se cambian en Ajustes, en Controles, y se guardan en el teléfono.</summary>
    public static class Mandos
    {
        const string PrefMandos = "lightwars_mandos";
        public const int CopiasComoMucho = 2;

        public static readonly TipoMando[] Tipos =
        {
            new("disparar", "DISPARAR", "bala", true, false, true, false, 210f, 220f, 280f),
            new("recargar", "RECARGAR", "recarga", true, true, true, false, 450f, 130f, 170f),
            // Encima de Vista, al alcance del mismo pulgar.
            new("apuntar", "MIRA", "mira", true, true, true, false, 450f, 475f, 160f),
            new("vista", "VISTA", "vista", true, true, true, false, 450f, 305f, 140f),
            // Uno encima del otro, a la izquierda de los demás.
            new("saltar", "SALTAR", "saltar", true, true, true, false, 690f, 280f, 135f),
            new("agachar", "AGACHAR", "agacharse", true, true, true, false, 690f, 120f, 135f),
            new("granada", "GRANADA", "granada", true, true, true, false, 690f, 445f, 140f),
            // Más ancho que alto: ver TarjetaArmas.
            new("cambiar", "ARMAS", "cambiar", false, true, true, false, 200f, 590f, TarjetaArmas.Ancho),
            new("palanca", "CAMINAR", null, false, false, false, false, 290f, 270f, 300f),
            new("mapa", "MAPA", null, false, true, false, true, 365f, 195f, 330f),
            // Solo salen en las partidas con más gente.
            new("microfono", "HABLAR", "microfono", false, true, true, true, 110f, 106f, 130f),
            new("altavoz", "VOCES", "altavoz", false, true, true, true, 255f, 106f, 130f)
        };

        [Serializable]
        class Guardado
        {
            public PiezaMando[] piezas;
            // Los que ya existían al guardar: uno nuevo aparece en su sitio, y uno quitado no vuelve.
            public string[] conocidos;
        }

        static List<PiezaMando> piezas;

        public static IReadOnlyList<PiezaMando> Piezas => piezas ??= Leer();

        public static TipoMando Tipo(string clave) => Array.Find(Tipos, t => t.Clave == clave);

        /// <summary>Todas las copias de un botón. Ninguna si se quitó.</summary>
        public static PiezaMando[] De(string clave) => Piezas.Where(p => p.clave == clave).ToArray();

        /// <summary>La primera, o null si se quitó.</summary>
        public static PiezaMando Uno(string clave) => Piezas.FirstOrDefault(p => p.clave == clave);

        public static void Poner(PiezaMando pieza)
        {
            _ = Piezas;
            piezas.Add(pieza);
            Guardar();
        }

        public static void Quitar(PiezaMando pieza)
        {
            piezas.Remove(pieza);
            Guardar();
        }

        /// <summary>Todos en su sitio, como la primera vez.</summary>
        public static void Restaurar()
        {
            piezas = null;
            PlayerPrefs.DeleteKey(PrefMandos);
            PlayerPrefs.Save();
        }

        public static void Guardar()
        {
            PlayerPrefs.SetString(PrefMandos, JsonUtility.ToJson(new Guardado { piezas = piezas.ToArray(), conocidos = Tipos.Select(t => t.Clave).ToArray() }));
            PlayerPrefs.Save();
        }

        static List<PiezaMando> Leer()
        {
            Guardado guardado = null;
            try
            {
                guardado = JsonUtility.FromJson<Guardado>(PlayerPrefs.GetString(PrefMandos, ""));
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning("Mandos guardados ilegibles: " + e.Message);
            }
            var leidas = (guardado?.piezas ?? Array.Empty<PiezaMando>()).Where(p => Tipo(p.clave) != null && p.tamano > 0f).ToList();
            var conocidos = guardado?.conocidos ?? Array.Empty<string>();
            leidas.AddRange(Tipos.Where(t => !leidas.Exists(p => p.clave == t.Clave) && (!t.SeQuita || !conocidos.Contains(t.Clave)))
                .Select(t => t.Inicial.Copiar()));
            return leidas;
        }
    }
}
