using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.Server.Servicios;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Server.Controllers;

[Authorize]
[ApiController]
[Route("api/tienda/ventas")]
public sealed class CompraWebController(CompraWebProcesador procesador, PagoMercadoPagoServicio pagos) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ResultadoCompraWebDTO>> Crear(CompraWebCrearDTO request)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var resultado = await procesador.CrearAsync(usuarioId, request);
        return StatusCode(resultado.CodigoHttp, resultado);
    }

    [HttpPost("{ventaId:int}/pago-mercadopago")]
    public async Task<ActionResult<InicioPagoMercadoPagoDTO>> IniciarPago(int ventaId)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var resultado = await pagos.IniciarAsync(usuarioId, ventaId);
        return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
    }

    [HttpGet("{ventaId:int}/pago-estado")]
    public async Task<ActionResult<EstadoPagoWebDTO>> ConsultarPago(int ventaId)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var estado = await pagos.ConsultarAsync(usuarioId, ventaId);
        return estado is null ? NotFound() : Ok(estado);
    }
}
