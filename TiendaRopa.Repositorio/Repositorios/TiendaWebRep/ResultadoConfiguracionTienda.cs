namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public sealed record ResultadoConfiguracionTienda(bool Exito, string? Error = null, int Id = 0)
{
    public static ResultadoConfiguracionTienda Ok(int id = 0) => new(true, null, id);
    public static ResultadoConfiguracionTienda Falla(string error) => new(false, error);
}
