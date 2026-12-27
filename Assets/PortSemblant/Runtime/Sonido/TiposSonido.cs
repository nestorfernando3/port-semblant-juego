namespace PortSemblant.Sonido
{
    /// <summary>Tres candidatas originales para la melodía del simulacro.</summary>
    public enum CandidataSimulacro
    {
        Vitrina = 0,
        Altavoz = 1,
        Espejo = 2,
    }

    /// <summary>Versión viva del puesto según la persona con quien se rehace el signo.</summary>
    public enum TipoPuestoVivo
    {
        Secador = 0,
        Pescador = 1,
    }

    /// <summary>Superficie bajo la figura para elegir el timbre de paso.</summary>
    public enum SuperficiePaso
    {
        Madera = 0,
        Piedra = 1,
        Sal = 2,
        Baldosa = 3,
        PiedraEscalera = 4,
        Tierra = 5,
    }

    /// <summary>Un gesto sonoro compuesto en el momento por el sonido vivo.</summary>
    public readonly struct EventoVivo
    {
        public readonly int Indice;
        public readonly float Espera;
        public readonly float Altura;
        public readonly float Intensidad;

        public EventoVivo(int indice, float espera, float altura, float intensidad)
        {
            Indice = indice;
            Espera = espera;
            Altura = altura;
            Intensidad = intensidad;
        }
    }
}
