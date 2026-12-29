using System;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;

namespace LightWars.UI
{
    /// <summary>Retratos de todos los personajes.</summary>
    public sealed class PantallaPersonajes : PantallaColeccion
    {
        protected override string Titulo => "Personajes";
        protected override string Aviso => Progreso.Personajes.Length == 0
            ? "Falta ejecutar 04_personajes.sql en Supabase."
            : Progreso.Personajes.Length > 12 ? "Toca uno para verlo y desliza para ver más." : "Toca uno para verlo. Se ganan con logros.";
        protected override string Puesto => Progreso.Personaje.Clave;

        // De cuerpo entero, con sitio encima para cuernos y tentáculos.
        public void Construir(Transform lienzo, ControlProgreso progreso, ControlSala sala) =>
            Montar(lienzo, progreso, sala, "Personajes", 6, 890f, new Vector2(590f, 30f));

        protected override void Pintar(string visto)
        {
            foreach (var logro in Progreso.Personajes)
            {
                var personaje = CatalogoPersonajes.Buscar(logro.clave);
                Tarjeta(personaje.Clave, personaje.Nombre, logro, cara => FiguraSoldado.Retratar(cara, personaje, Proporcion));
            }
            var elegido = CatalogoPersonajes.Buscar(visto);
            Figura.Vestir(elegido, Progreso.Arma, Progreso.Camuflaje, null);
            if (Array.Find(Progreso.Personajes, l => l.clave == elegido.Clave) is { } suyo)
                Ficha(elegido.Nombre, elegido.Historia, suyo, "Es tu personaje", () => Progreso.ElegirPersonajeAsync(elegido.Clave));
        }
    }
}
