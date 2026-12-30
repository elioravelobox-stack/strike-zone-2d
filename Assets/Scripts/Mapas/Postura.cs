namespace LightWars.Mapas
{
    /// <summary>Cómo lleva el cuerpo un personaje.</summary>
    public enum Postura
    {
        DePie,
        Agachado,
        Deslizandose,
        /// <summary>Tumbado boca abajo, arrastrándose.</summary>
        Tumbado
    }

    /// <summary>Las medidas de cada postura, iguales para quien juega, para los demás y para los contrincantes de la práctica.</summary>
    public static class Medidas
    {
        /// <summary>Altura de los ojos sobre los pies.</summary>
        public static float Ojos(Postura postura) => postura switch
        {
            Postura.Agachado => 1.04f,
            Postura.Deslizandose => 0.82f,
            Postura.Tumbado => 0.42f,
            _ => 1.62f
        };

        /// <summary>De los pies a la cabeza, sin contar el margen que se da para acertar. Tumbado, lo que levanta del suelo.</summary>
        public static float Alto(Postura postura) => postura switch
        {
            Postura.Agachado => 1.25f,
            Postura.Deslizandose => 1.02f,
            Postura.Tumbado => 0.52f,
            _ => 1.82f
        };

        /// <summary>Tumbado, los pies quedan esto por detrás de donde está y la cabeza un poco por delante, en metros.</summary>
        public const float PiesTumbado = -1.3f, CabezaTumbado = 0.3f;
    }
}
