using TiendaRopa.Repositorio.Repositorios.ProductoRep;
using TiendaRopa.Repositorio.Repositorios.TiendaWebRep;
using TiendaRopa.Servicio.ServiciosTienda;
using TiendaRopa.Shared.DTO.Producto_y_mas;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Server.Servicios;

/// <summary>
/// Acceso local a los repositorios para componentes ejecutados en el servidor.
/// Evita que el servidor se haga peticiones HTTP a su propia API sin la cookie del navegador.
/// </summary>
public sealed class ConfiguracionTiendaServidorServicio(
    IBannerTiendaRepositorio banners,
    IPromocionRepositorio promociones,
    IProductoRepositorio productos) : IConfiguracionTiendaServicio
{
    public Task<List<BannerTiendaDTO>> ListarBannersAsync() => banners.ListarAsync();
    public Task<List<PromocionDTO>> ListarPromocionesAsync() => promociones.ListarAsync();
    public Task<List<ProductoMostrarDTO>> ListarProductosAsync() => productos.GetListaActivos();

    public async Task<ResultadoOperacionTiendaDTO> CrearBannerAsync(BannerTiendaDTO dto)
        => Mapear(await banners.CrearAsync(dto));

    public async Task<ResultadoOperacionTiendaDTO> ActualizarBannerAsync(int id, BannerTiendaDTO dto)
        => Mapear(await banners.ActualizarAsync(id, dto));

    public async Task<ResultadoOperacionTiendaDTO> EliminarBannerAsync(int id)
        => Mapear(await banners.EliminarAsync(id));

    public async Task<ResultadoOperacionTiendaDTO> CrearPromocionAsync(PromocionDTO dto)
        => Mapear(await promociones.CrearAsync(dto));

    public async Task<ResultadoOperacionTiendaDTO> ActualizarPromocionAsync(int id, PromocionDTO dto)
        => Mapear(await promociones.ActualizarAsync(id, dto));

    public async Task<ResultadoOperacionTiendaDTO> EliminarPromocionAsync(int id)
        => Mapear(await promociones.EliminarAsync(id));

    private static ResultadoOperacionTiendaDTO Mapear(ResultadoConfiguracionTienda resultado)
        => new()
        {
            Exito = resultado.Exito,
            Mensaje = resultado.Error,
            Id = resultado.Id
        };
}
