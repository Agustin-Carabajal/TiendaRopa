using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public interface IPromocionRepositorio
{
    Task<List<PromocionDTO>> ListarAsync();
    Task<ResultadoConfiguracionTienda> CrearAsync(PromocionDTO dto);
    Task<ResultadoConfiguracionTienda> ActualizarAsync(int id, PromocionDTO dto);
    Task<ResultadoConfiguracionTienda> EliminarAsync(int id);
}
