using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public interface ITiendaCatalogoRepositorio
{
    Task<ResultadoCatalogoTiendaDTO> BuscarAsync(
        string? texto, IReadOnlyCollection<int>? etiquetaIds, IReadOnlyCollection<int>? marcaIds,
        IReadOnlyCollection<int>? colorIds, int pagina, int tamanoPagina);
    Task<List<VarianteCatalogoTiendaDTO>> SugerenciasAsync(string texto);
    Task<FiltrosTiendaDTO> ObtenerFiltrosAsync();
    Task<ProductoDetalleTiendaDTO?> ObtenerDetalleAsync(int productoId);
    Task<ProductoDetalleTiendaDTO?> ObtenerDetallePorVarianteAsync(int varianteId);
    Task<List<BannerTiendaPublicoDTO>> ListarBannersAsync();
    Task<List<VarianteCatalogoTiendaDTO>> ListarDestacadosAsync();
}
