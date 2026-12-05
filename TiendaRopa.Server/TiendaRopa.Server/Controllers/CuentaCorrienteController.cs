using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.Repositorio.Repositorios.VentasRep;
using TiendaRopa.Shared.DTO.Venta;

namespace TiendaRopa.Server.Controllers;

[ApiController]
[Route("api/CuentaCorriente")]
public class CuentaCorrienteController : ControllerBase
{
    private readonly ICuentaCorrienteRepositorio repo;

    public CuentaCorrienteController(ICuentaCorrienteRepositorio repo)
    {
        this.repo = repo;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("{clienteId:int}")]
    public async Task<ActionResult<List<CuentaCorrienteMovimientoDTO>>> Get(int clienteId)
    {
        var historial = await repo.Historial(clienteId);
        return Ok(historial);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("{clienteId:int}/pagos")]
    public async Task<IActionResult> Post(int clienteId, [FromBody] CuentaCorrientePagoDTO dto)
    {
        if (dto.Monto <= 0)
        {
            return BadRequest("El importe debe ser mayor a cero.");
        }

        var registrado = await repo.RegistrarPago(clienteId, dto.Monto);
        if (!registrado)
        {
            return NotFound("No existe el cliente.");
        }

        return Ok();
    }
}
