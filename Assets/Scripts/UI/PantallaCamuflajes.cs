using System;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;

namespace LightWars.UI
{
    /// <summary>Camuflajes para el arma equipada. Cada arma puede llevar uno distinto.</summary>
    public sealed class PantallaCamuflajes : PantallaColeccion
    {
        const string Original = "";

        protected override string Titulo => "Camuflajes  ·  " + Progreso.Arma.Nombre;
        protected override string Aviso => Progreso.Camuflajes.Length == 0
            ? "Falta ejecutar 06_camuflajes.sql en Supabase." : "Se ganan con logros y sirven para todas tus armas.";
        protected override string Puesto => Progreso.Camuflaje?.Clave ?? Original;

        // De cerca, para que se vea bien el arma.
        public void Construir(Transform lienzo, ControlProgreso progreso, ControlSala sala) =>
            Montar(lienzo, progreso, sala, "Camuflajes", 4, 1340f, new Vector2(590f, -420f));

        protected override void Pintar(string visto)
        {
            var arma = Progreso.Arma;
            var elegido = CatalogoCamuflajes.Buscar(visto);
            Figura.Vestir(Progreso.Personaje, arma, elegido, null);
            if (Progreso.Camuflajes.Length == 0)
                return;

            Tarjeta(Original, "Original", null, muestra => muestra.color = new Color(0.16f, 0.17f, 0.18f));
            foreach (var logro in Progreso.Camuflajes)
            {
                var camuflaje = CatalogoCamuflajes.Buscar(logro.clave);
                Tarjeta(camuflaje.Clave, camuflaje.Nombre, logro, muestra => FiguraSoldado.Muestra(muestra, camuflaje, Proporcion));
            }
            Ficha(elegido?.Nombre ?? "Original", elegido?.Historia ?? "Tal como salió de fábrica.", Array.Find(Progreso.Camuflajes, l => l.clave == visto),
                "Es el que lleva ahora", () => Progreso.ElegirCamuflajeAsync(arma.Clave, visto));
        }
    }
}
