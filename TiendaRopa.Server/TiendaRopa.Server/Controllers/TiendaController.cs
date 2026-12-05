using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.Repositorio.Repositorios.TiendaWebRep;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Server.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/tienda")]
public class TiendaController : ControllerBase
{
    private readonly ITiendaCatalogoRepositorio repositorio;

    public TiendaController(ITiendaCatalogoRepositorio repositorio) => this.repositorio = repositorio;

    [HttpGet("catalogo")]
    public async Task<ActionResult<ResultadoCatalogoTiendaDTO>> GetCatalogo(
        [FromQuery] string? q,
        [FromQuery] List<int>? etiquetaId,
        [FromQuery] List<int>? marcaId,
        [FromQuery] List<int>? colorId,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanoPagina = 12)
    {
        var resultado = await repositorio.BuscarAsync(q, etiquetaId, marcaId, colorId, pagina, tamanoPagina);
        return Ok(resultado);
    }

    [HttpGet("sugerencias")]
    public async Task<ActionResult<List<VarianteCatalogoTiendaDTO>>> GetSugerencias([FromQuery] string texto)
        => Ok(await repositorio.SugerenciasAsync(texto ?? string.Empty));

    [HttpGet("filtros")]
    public async Task<ActionResult<FiltrosTiendaDTO>> GetFiltros()
        => Ok(await repositorio.ObtenerFiltrosAsync());

    [HttpGet("productos/{id:int}")]
    public async Task<ActionResult<ProductoDetalleTiendaDTO>> GetProducto(int id)
    {
        var producto = await repositorio.ObtenerDetalleAsync(id);
        return producto == null ? NotFound() : Ok(producto);
    }

    [HttpGet("variantes/{id:int}")]
    public async Task<ActionResult<ProductoDetalleTiendaDTO>> GetProductoPorVariante(int id)
    {
        var producto = await repositorio.ObtenerDetallePorVarianteAsync(id);
        return producto == null ? NotFound() : Ok(producto);
    }

    [HttpGet("banners")]
    public async Task<ActionResult<List<BannerTiendaPublicoDTO>>> GetBanners()
        => Ok(await repositorio.ListarBannersAsync());

    [HttpGet("destacados")]
    public async Task<ActionResult<List<VarianteCatalogoTiendaDTO>>> GetDestacados()
        => Ok(await repositorio.ListarDestacadosAsync());
}
