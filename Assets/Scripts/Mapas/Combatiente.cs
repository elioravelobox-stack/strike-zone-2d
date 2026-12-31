using LightWars.Combate;
using UnityEngine;

namespace LightWars.Mapas
{
    /// <summary>Quien pelea en una práctica, sea quien juega o un contrincante: dónde está, qué se oye de él y cuánta vida le queda.</summary>
    public class Combatiente
    {
        public const int VidaCompleta = 100;
        const float SegundosProtegido = 2f;
        const float Radio = 0.32f;

        public string Nombre { get; set; }
        /// <summary>Los pies.</summary>
        public Vector3 Lugar { get; set; }
        public Vector3 Velocidad { get; set; }
        public Postura Postura { get; set; }
        /// <summary>Hacia dónde mira, en grados.</summary>
        public float Giro { get; set; }
        public int Vida { get; private set; } = VidaCompleta;
        /// <summary>El chaleco que lleva. Null si ninguno.</summary>
        public DatosChaleco Chaleco
        {
            get => chaleco;
            set => (chaleco, Blindaje) = (value, value?.Blindaje ?? 0);
        }
        DatosChaleco chaleco;
        /// <summary>Lo que aún aguanta el chaleco. Se gasta antes que la vida.</summary>
        public int Blindaje { get; private set; }
        /// <summary>Las granadas que le quedan en esta vida.</summary>
        public int Granadas { get; set; } = Granada.PorVida;
        public int Bajas { get; private set; }
        public int Caidas { get; private set; }
        public float UltimoDisparo { get; set; } = float.MinValue;
        /// <summary>Quién le dio por última vez y cuándo.</summary>
        public Combatiente Agresor { get; private set; }
        public float UltimaHerida { get; private set; } = float.MinValue;
        float finProteccion;

        float Alto => Medidas.Alto(Postura);
        public Vector3 Ojos => Lugar + Vector3.up * Medidas.Ojos(Postura);
        public Vector3 Cabeza => Lugar + Vector3.up * (Alto - 0.14f);
        public Vector3 Pecho => Lugar + Vector3.up * (Alto * 0.7f);
        public bool Protegido => Time.time < finProteccion;

        /// <returns>True si esa bala lo eliminó.</returns>
        public bool Herir(int dano, Combatiente quien, bool conGranada = false)
        {
            if (Protegido)
                return false;
            // Las mismas cuentas que hace el servidor en privado.herir.
            if (conGranada && chaleco != null)
                dano = Mathf.RoundToInt(dano * chaleco.Granadas);
            var para = Mathf.Min(Blindaje, dano);
            Blindaje -= para;
            (Vida, Agresor, UltimaHerida) = (Vida - dano + para, quien, Time.time);
            if (Vida > 0)
                return false;
            Caidas++;
            quien.Bajas++;
            (Vida, finProteccion, Agresor) = (VidaCompleta, Time.time + SegundosProtegido, null);
            (Blindaje, Granadas) = (chaleco?.Blindaje ?? 0, Granada.PorVida);
            return true;
        }

        /// <summary>A cuántos metros le da un disparo, o infinito si pasa de largo. El cuerpo es una cápsula.</summary>
        public float Alcanzado(Vector3 desde, Vector3 hacia)
        {
            var (abajo, arriba) = (Lugar + Vector3.up * Radio, Lugar + Vector3.up * (Alto - Radio));
            if (Postura == Postura.Tumbado)
            {
                // Tendido en el suelo, a lo largo de hacia donde mira.
                // En una escalera, inclinado como ella.
                var (grados, alza) = Apoyo.Medir(Lugar, Giro);
                var (medio, frente) = (Lugar + Vector3.up * (Alto / 2f + alza), Quaternion.Euler(-grados, Giro, 0f) * Vector3.forward);
                (abajo, arriba) = (medio + frente * (Medidas.PiesTumbado + Radio), medio + frente * (Medidas.CabezaTumbado - Radio));
            }
            // El punto del eje más cercano a la bala.
            var (eje, w) = (arriba - abajo, desde - abajo);
            var (a, b, d, e) = (Vector3.Dot(hacia, eje), eje.sqrMagnitude, Vector3.Dot(hacia, w), Vector3.Dot(eje, w));
            var t = Mathf.Clamp01((e - a * d) / Mathf.Max(b - a * a, 1e-4f));
            var punto = abajo + eje * t;
            var lejos = Vector3.Dot(punto - desde, hacia);
            return lejos > 0f && (desde + hacia * lejos - punto).sqrMagnitude < Radio * Radio ? lejos : float.PositiveInfinity;
        }
    }
}
