using System;
using System.Collections.Generic;
using LightWars.Backend;
using UnityEngine;

namespace LightWars.Vision
{
    /// <summary>
    /// Dice a qué jugador se apunta comparando su ropa con la que se registró en la sala. Si no está claro no elige a nadie:
    /// es peor quitarle vida a quien no está ahí que perder un disparo.
    /// </summary>
    public sealed class QuienEs
    {
        // Parte de lo visto antes que se conserva en cada análisis, para que el nombre no salte de uno a otro.
        const float Memoria = 0.5f;

        // Cuánto más debe parecerse a uno que al siguiente para estar seguros.
        const float Ventaja = 0.035f;

        // Con más diferencia puede que ni siquiera sea una persona, o que no juegue.
        const float Rara = 0.53f;
        const float Ajena = 0.67f;

        // Si hay que aclarar la imagen más que esto, los colores ya no dicen nada.
        const float AclaradoSinColor = 5.5f;

        readonly Dictionary<string, (string datos, FirmaRopa firma)> firmas = new();
        readonly Dictionary<string, (float suma, float peso)> vistas = new();

        /// <summary>El rival vivo que está en la foto, o null.</summary>
        public JugadorSala Rival { get; private set; }

        /// <summary>Por qué no cuenta el disparo, o "".</summary>
        public string Aviso { get; private set; } = "";

        /// <summary>False si su ropa se parece poco a la registrada.</summary>
        public bool VaDeSuColor { get; private set; }

        /// <summary>True si se registró la ropa de todos los rivales. Contra uno solo no hace falta.</summary>
        public bool Sirve(EstadoSala sala, string yoId)
        {
            var rivales = 0;
            foreach (var jugador in sala?.jugadores ?? Array.Empty<JugadorSala>())
            {
                if (jugador.id == yoId)
                    continue;
                if (Firma(jugador) == null)
                    return false;
                rivales++;
            }
            return rivales > 1;
        }

        public void Olvidar()
        {
            vistas.Clear();
            (Rival, Aviso, VaDeSuColor) = (null, "", false);
        }

        /// <summary>Compara a la persona de la foto con todos los rivales, también los eliminados: suelen seguir ahí.</summary>
        public void Mirar(Color32[] imagen, Rect persona, float ampliacion, EstadoSala sala, string yoId)
        {
            (Rival, Aviso, VaDeSuColor) = (null, "", false);
            var vista = FirmaRopa.Medir(imagen, persona, ampliacion);
            if (vista == null)
                return;

            var rivales = Array.FindAll(sala.jugadores, j => j.id != yoId);
            var conPantalon = vista.ConPantalon && Array.TrueForAll(rivales, r => Firma(r).ConPantalon);
            JugadorSala primero = null, segundo = null;
            var (menor, siguiente) = (float.MaxValue, float.MaxValue);
            foreach (var rival in rivales)
            {
                var (suma, peso) = vistas.GetValueOrDefault(rival.id);
                suma = suma * Memoria + vista.Distancia(Firma(rival), conPantalon);
                peso = peso * Memoria + 1f;
                vistas[rival.id] = (suma, peso);

                var distancia = suma / peso;
                if (distancia < menor)
                {
                    (segundo, siguiente) = (primero, menor);
                    (primero, menor) = (rival, distancia);
                }
                else if (distancia < siguiente)
                {
                    (segundo, siguiente) = (rival, distancia);
                }
            }

            if (menor > Ajena)
                Aviso = Recorte.Aclarado(imagen) > AclaradoSinColor
                    ? "Está muy oscuro para saber quién es." : "No se parece a nadie de la partida.";
            else if (siguiente - menor < Ventaja && (primero.Vivo || segundo.Vivo))
                Aviso = $"¿{primero.gamertag} o {segundo.gamertag}? Apúntale al pecho.";
            else if (!primero.Vivo)
                Aviso = $"{primero.gamertag} ya está fuera de la partida.";
            else
                (Rival, VaDeSuColor) = (primero, menor < Rara);
        }

        FirmaRopa Firma(JugadorSala jugador)
        {
            if (!firmas.TryGetValue(jugador.id, out var guardada) || guardada.datos != jugador.ropa)
                firmas[jugador.id] = guardada = (jugador.ropa, FirmaRopa.Leer(jugador.ropa));
            return guardada.firma;
        }
    }
}
