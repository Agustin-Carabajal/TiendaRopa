using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.Server.Servicios;

namespace TiendaRopa.Server.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/pagos/mercadopago/webhook")]
public sealed class MercadoPagoWebhookController(PagoMercadoPagoServicio pagos, ILogger<MercadoPagoWebhookController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Recibir([FromQuery(Name = "data.id")] string? orderId, [FromQuery] string? type)
    {
        if (!string.Equals(type, "order", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(orderId)) return Ok();
        if (!pagos.FirmaValida(orderId, Request.Headers["x-signature"], Request.Headers["x-request-id"])) return Unauthorized();
        try { return await pagos.ProcesarNotificacionAsync(orderId) ? Ok() : StatusCode(503); }
        catch (Exception ex) { logger.LogError(ex, "Error procesando notificación de Mercado Pago para la orden {OrderId}", orderId); return StatusCode(503); }
    }
}
