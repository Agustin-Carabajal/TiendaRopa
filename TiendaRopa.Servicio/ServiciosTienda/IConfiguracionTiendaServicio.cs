using TiendaRopa.Shared.DTO.Producto_y_mas;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Servicio.ServiciosTienda;

public interface IConfiguracionTiendaServicio
{
    Task<List<BannerTiendaDTO>> ListarBannersAsync();
    Task<List<PromocionDTO>> ListarPromocionesAsync();
    Task<List<ProductoMostrarDTO>> ListarProductosAsync();

    Task<ResultadoOperacionTiendaDTO> CrearBannerAsync(BannerTiendaDTO dto);
    Task<ResultadoOperacionTiendaDTO> ActualizarBannerAsync(int id, BannerTiendaDTO dto);
    Task<ResultadoOperacionTiendaDTO> EliminarBannerAsync(int id);

    Task<ResultadoOperacionTiendaDTO> CrearPromocionAsync(PromocionDTO dto);
    Task<ResultadoOperacionTiendaDTO> ActualizarPromocionAsync(int id, PromocionDTO dto);
    Task<ResultadoOperacionTiendaDTO> EliminarPromocionAsync(int id);
}
