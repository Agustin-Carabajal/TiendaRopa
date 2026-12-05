using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.BD.Datos.Entity;
using TiendaRopa.Repositorio.Repositorios.VentasRep;
using TiendaRopa.Shared.DTO.Venta;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Server.Controllers;

[ApiController]
[Route("api/Pago")]
[Authorize(Roles = "Admin")]
public class PagoController : ControllerBase
{
    private readonly IPagoRepositorio repo;

    public PagoController(IPagoRepositorio repo)
    {
        this.repo = repo;
    }

    [HttpGet]
    public async Task<ActionResult<List<PagoDTO>>> Get()
    {
        var pagos = await repo.ListarActivos();
        return Ok(pagos.Select(pago => new PagoDTO
        {
            Id = pago.Id,
            Tipo = pago.Tipo
        }).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<int>> Post(PagoDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Tipo))
            return BadRequest("El tipo de pago es obligatorio.");

        var pago = new Pago
        {
            Tipo = dto.Tipo.Trim(),
            EstadoRegistro = EstadoRegistro.activo
        };

        var id = await repo.Insert(pago);
        return Ok(id);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, PagoDTO dto)
    {
        var pago = await repo.SelectById(id);
        if (pago is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(dto.Tipo))
            return BadRequest("El tipo de pago es obligatorio.");

        pago.Tipo = dto.Tipo.Trim();
        return await repo.Update(id, pago) ? Ok() : BadRequest();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        return await repo.DeleteLogico(id) ? Ok() : NotFound();
    }
}
