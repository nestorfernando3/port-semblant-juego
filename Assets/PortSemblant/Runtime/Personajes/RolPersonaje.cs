namespace PortSemblant.Personajes
{
    /// <summary>Los seis cuerpos que habitan y recorren el Mercado de Hierro.</summary>
    public enum RolPersonaje
    {
        SecaPescado,
        TraeVivo,
        FriePescado,
        VendeHielo,
        TranseunteParaguas,
        TranseunteMochila,
    }

    public static class DatosRolPersonaje
    {
        public static bool EsVendedor(RolPersonaje rol) =>
            rol is RolPersonaje.SecaPescado
                or RolPersonaje.TraeVivo
                or RolPersonaje.FriePescado
                or RolPersonaje.VendeHielo;

        public static string NombreArchivo(RolPersonaje rol) => rol switch
        {
            RolPersonaje.SecaPescado => "QuienSeca",
            RolPersonaje.TraeVivo => "QuienTraeVivo",
            RolPersonaje.FriePescado => "QuienFrie",
            RolPersonaje.VendeHielo => "QuienVendeHielo",
            RolPersonaje.TranseunteParaguas => "TranseunteParaguas",
            RolPersonaje.TranseunteMochila => "TranseunteMochila",
            _ => "Personaje",
        };
    }
}
