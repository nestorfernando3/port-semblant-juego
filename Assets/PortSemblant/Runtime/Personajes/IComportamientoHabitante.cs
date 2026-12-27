namespace PortSemblant.Personajes
{
    /// <summary>
    /// Contrato común entre <c>HabitanteEnEscena</c> y cualquier cuerpo articulado de la ciudad.
    /// Los comportamientos de todos los mundos pueden adoptarlo para que un único responsable
    /// dirija pose de cartel y gesto propio, y evite doble balanceo en la raíz.
    /// </summary>
    public interface IComportamientoHabitante
    {
        /// <summary>Cierto cuando el cuerpo tiene esqueleto articulado y la raíz no debe balancearse.</summary>
        bool TieneEsqueleto { get; }

        /// <summary>Avance actual hacia el gesto propio (0 cooptado, 1 propio).</summary>
        float Libertad { get; }

        /// <summary>
        /// Fija el estado dirigido por <c>HabitanteEnEscena</c>.
        /// Si <paramref name="inmediato"/> es falso, la transición arranca desde las manos.
        /// </summary>
        void FijarEstadoDesdeHabitante(bool propio, bool inmediato = false);
    }
}
