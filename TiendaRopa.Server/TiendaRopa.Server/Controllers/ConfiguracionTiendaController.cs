using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.Repositorio.Repositorios.ProductoRep;
using TiendaRopa.Repositorio.Repositorios.TiendaWebRep;
using TiendaRopa.Shared.DTO.Producto_y_mas;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Server.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/ConfiguracionTienda")]
public class ConfiguracionTiendaController : ControllerBase
{
    private readonly IBannerTiendaRepositorio bannerRepositorio;
    private readonly IPromocionRepositorio promocionRepositorio;
    private readonly IProductoRepositorio productoRepositorio;

    public ConfiguracionTiendaController(
        IBannerTiendaRepositorio bannerRepositorio,
        IPromocionRepositorio promocionRepositorio,
        IProductoRepositorio productoRepositorio)
    {
        this.bannerRepositorio = bannerRepositorio;
        this.promocionRepositorio = promocionRepositorio;
        this.productoRepositorio = productoRepositorio;
    }

    [HttpGet("productos")]
    public async Task<ActionResult<List<ProductoMostrarDTO>>> GetProductos()
        => Ok(await productoRepositorio.GetListaActivos());

    [HttpGet("banners")]
    public async Task<ActionResult<List<BannerTiendaDTO>>> GetBanners()
        => Ok(await bannerRepositorio.ListarAsync());

    [HttpPost("banners")]
    public async Task<ActionResult<int>> CrearBanner([FromBody] BannerTiendaDTO dto)
    {
        var resultado = await bannerRepositorio.CrearAsync(dto);
        if (!resultado.Exito) return BadRequest(resultado.Error);
        return Ok(resultado.Id);
    }

    [HttpPut("banners/{id:int}")]
    public async Task<IActionResult> ActualizarBanner(int id, [FromBody] BannerTiendaDTO dto)
    {
        var resultado = await bannerRepositorio.ActualizarAsync(id, dto);
        return resultado.Exito ? NoContent() : BadRequest(resultado.Error);
    }

    [HttpDelete("banners/{id:int}")]
    public async Task<IActionResult> EliminarBanner(int id)
    {
        var resultado = await bannerRepositorio.EliminarAsync(id);
        return resultado.Exito ? NoContent() : NotFound(resultado.Error);
    }

    [HttpGet("promociones")]
    public async Task<ActionResult<List<PromocionDTO>>> GetPromociones()
        => Ok(await promocionRepositorio.ListarAsync());

    [HttpPost("promociones")]
    public async Task<ActionResult<int>> CrearPromocion([FromBody] PromocionDTO dto)
    {
        var resultado = await promocionRepositorio.CrearAsync(dto);
        if (!resultado.Exito) return BadRequest(resultado.Error);
        return Ok(resultado.Id);
    }

    [HttpPut("promociones/{id:int}")]
    public async Task<IActionResult> ActualizarPromocion(int id, [FromBody] PromocionDTO dto)
    {
        var resultado = await promocionRepositorio.ActualizarAsync(id, dto);
        return resultado.Exito ? NoContent() : BadRequest(resultado.Error);
    }

    [HttpDelete("promociones/{id:int}")]
    public async Task<IActionResult> EliminarPromocion(int id)
    {
        var resultado = await promocionRepositorio.EliminarAsync(id);
        return resultado.Exito ? NoContent() : NotFound(resultado.Error);
    }
}
