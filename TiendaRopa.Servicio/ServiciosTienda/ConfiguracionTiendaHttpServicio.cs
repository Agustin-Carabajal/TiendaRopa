using TiendaRopa.Servicio.ServiciosHttp;
using TiendaRopa.Shared.DTO.Producto_y_mas;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Servicio.ServiciosTienda;

public sealed class ConfiguracionTiendaHttpServicio(IHttpServicio http) : IConfiguracionTiendaServicio
{
    private const string Ruta = "api/ConfiguracionTienda";

    public Task<List<BannerTiendaDTO>> ListarBannersAsync()
        => ObtenerAsync<List<BannerTiendaDTO>>($"{Ruta}/banners");

    public Task<List<PromocionDTO>> ListarPromocionesAsync()
        => ObtenerAsync<List<PromocionDTO>>($"{Ruta}/promociones");

    public Task<List<ProductoMostrarDTO>> ListarProductosAsync()
        => ObtenerAsync<List<ProductoMostrarDTO>>($"{Ruta}/productos");

    public async Task<ResultadoOperacionTiendaDTO> CrearBannerAsync(BannerTiendaDTO dto)
    {
        var respuesta = await http.Post<BannerTiendaDTO, int>($"{Ruta}/banners", dto);
        return respuesta.Error
            ? await FalloAsync(respuesta)
            : new ResultadoOperacionTiendaDTO { Exito = true, Id = respuesta.Respuesta };
    }

    public async Task<ResultadoOperacionTiendaDTO> ActualizarBannerAsync(int id, BannerTiendaDTO dto)
        => await EjecutarAsync(await http.Put($"{Ruta}/banners/{id}", dto));

    public async Task<ResultadoOperacionTiendaDTO> EliminarBannerAsync(int id)
        => await EjecutarAsync(await http.Delete($"{Ruta}/banners/{id}"));

    public async Task<ResultadoOperacionTiendaDTO> CrearPromocionAsync(PromocionDTO dto)
    {
        var respuesta = await http.Post<PromocionDTO, int>($"{Ruta}/promociones", dto);
        return respuesta.Error
            ? await FalloAsync(respuesta)
            : new ResultadoOperacionTiendaDTO { Exito = true, Id = respuesta.Respuesta };
    }

    public async Task<ResultadoOperacionTiendaDTO> ActualizarPromocionAsync(int id, PromocionDTO dto)
        => await EjecutarAsync(await http.Put($"{Ruta}/promociones/{id}", dto));

    public async Task<ResultadoOperacionTiendaDTO> EliminarPromocionAsync(int id)
        => await EjecutarAsync(await http.Delete($"{Ruta}/promociones/{id}"));

    private async Task<T> ObtenerAsync<T>(string url)
    {
        var respuesta = await http.Get<T>(url);
        if (respuesta.Error)
            throw new InvalidOperationException(await MensajeSeguroAsync(respuesta));

        return respuesta.Respuesta ?? throw new InvalidOperationException("La API devolvió una respuesta vacía.");
    }

    private async Task<ResultadoOperacionTiendaDTO> EjecutarAsync(HttpRespuesta<object> respuesta)
        => respuesta.Error
            ? await FalloAsync(respuesta)
            : new ResultadoOperacionTiendaDTO { Exito = true };

    private async Task<ResultadoOperacionTiendaDTO> FalloAsync<T>(HttpRespuesta<T> respuesta)
        => new() { Exito = false, Mensaje = await MensajeSeguroAsync(respuesta) };

    private static async Task<string> MensajeSeguroAsync<T>(HttpRespuesta<T> respuesta)
    {
        var tipoContenido = respuesta.HttpResponseMessage.Content.Headers.ContentType?.MediaType;
        if (string.Equals(tipoContenido, "text/html", StringComparison.OrdinalIgnoreCase))
            return $"La solicitud falló ({(int)respuesta.HttpResponseMessage.StatusCode}).";

        return await respuesta.ObtenerMensajeAsync();
    }
}
