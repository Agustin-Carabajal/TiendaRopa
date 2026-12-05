using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TiendaRopa.Servicio.ServiciosTienda;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Server.Servicios;

public sealed class CompraWebServicioServidor(
    AuthenticationStateProvider autenticacion,
    CompraWebProcesador procesador,
    PagoMercadoPagoServicio pagos) : ICompraWebServicio
{
    public async Task<ResultadoCompraWebDTO> CrearAsync(CompraWebCrearDTO request)
    {
        var state = await autenticacion.GetAuthenticationStateAsync();
        var usuarioId = state.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? state.User.FindFirstValue("sub");
        return await procesador.CrearAsync(usuarioId, request);
    }

    public async Task<InicioPagoMercadoPagoDTO> IniciarPagoAsync(int ventaId)
    {
        var state = await autenticacion.GetAuthenticationStateAsync();
        var usuarioId = state.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? state.User.FindFirstValue("sub");
        return await pagos.IniciarAsync(usuarioId, ventaId);
    }

    public async Task<EstadoPagoWebDTO?> ConsultarPagoAsync(int ventaId)
    {
        var state = await autenticacion.GetAuthenticationStateAsync();
        var usuarioId = state.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? state.User.FindFirstValue("sub");
        return await pagos.ConsultarAsync(usuarioId, ventaId);
    }
}
