using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public interface IBannerTiendaRepositorio
{
    Task<List<BannerTiendaDTO>> ListarAsync();
    Task<ResultadoConfiguracionTienda> CrearAsync(BannerTiendaDTO dto);
    Task<ResultadoConfiguracionTienda> ActualizarAsync(int id, BannerTiendaDTO dto);
    Task<ResultadoConfiguracionTienda> EliminarAsync(int id);
}
