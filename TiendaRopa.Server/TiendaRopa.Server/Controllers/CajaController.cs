using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TiendaRopa.Repositorio.Repositorios.VentasRep;

namespace TiendaRopa.Server.Controllers;

[ApiController]
[Route("api/Caja")]
[Authorize(Roles = "Admin")]
public class CajaController(ICajaRepositorio repositorio) : ControllerBase
{
    [HttpGet("movimientos")]
    public async Task<IActionResult> Movimientos([FromQuery] DateOnly? fecha)
    {
        var fechaLocal = fecha ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Argentina Standard Time"));
        var zona = TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time");
        var inicioLocal = fechaLocal.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var finLocal = inicioLocal.AddDays(1);
        var inicioUtc = TimeZoneInfo.ConvertTimeToUtc(inicioLocal, zona);
        var finUtc = TimeZoneInfo.ConvertTimeToUtc(finLocal, zona);
        return Ok(await repositorio.MovimientosDelDia(inicioUtc, finUtc));
    }
}
