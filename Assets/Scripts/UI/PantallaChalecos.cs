using System;
using LightWars.Combate;
using LightWars.Partida;
using UnityEngine;

namespace LightWars.UI
{
    /// <summary>Los chalecos que paran parte del daño antes de que baje la vida.</summary>
    public sealed class PantallaChalecos : PantallaColeccion
    {
        protected override string Titulo => "Chalecos";
        protected override string Aviso => Progreso.Chalecos.Length == 0
            ? "Falta ejecutar 10_chalecos_granadas_y_armas.sql en Supabase."
            : "El chaleco se gasta antes que la vida. Los mejores se ganan con logros.";
        protected override string Puesto => Progreso.Chaleco.Clave;

        public void Construir(Transform lienzo, ControlProgreso progreso, ControlSala sala) =>
            Montar(lienzo, progreso, sala, "Chalecos", 5, 890f, new Vector2(590f, 30f));

        protected override void Pintar(string visto)
        {
            foreach (var logro in Progreso.Chalecos)
            {
                var chaleco = CatalogoChalecos.Buscar(logro.clave);
                Tarjeta(chaleco.Clave, chaleco.Nombre, logro, cara => Dibujar(cara, chaleco.Imagen));
            }
            var elegido = CatalogoChalecos.Buscar(visto);
            Figura.Vestir(Progreso.Personaje, Progreso.Arma, Progreso.Camuflaje, null);
            if (Array.Find(Progreso.Chalecos, l => l.clave == elegido.Clave) is { } suyo)
                Ficha(elegido.Nombre, elegido.Ventaja + ". " + elegido.Historia, suyo, "Llevas puesto este · " + elegido.Ventaja, () => Progreso.EquiparChalecoAsync(elegido.Clave));
        }
    }
}
