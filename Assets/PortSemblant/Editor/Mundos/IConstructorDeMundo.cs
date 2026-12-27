using PortSemblant.Datos;

namespace PortSemblant.Edicion.Mundos
{
    /// <summary>
    /// Contrato que implementa cada constructor de mundo en <c>Editor/Mundos/</c>.
    /// <see cref="ConstruirEscenas"/> descubre automáticamente todas las implementaciones ordenadas por <see cref="Orden"/>.
    /// </summary>
    public interface IConstructorDeMundo
    {
        int Orden { get; }
        string NombreEscena { get; }
        DatosDeMundo Construir(MaterialesBase materiales);
    }
}
