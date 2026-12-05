using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;
using TiendaRopa.Shared.DTO.Venta;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Repositorio.Repositorios.VentasRep;

public class CajaRepositorio(AppDbContext db) : ICajaRepositorio
{
    public async Task<List<CajaMovimientoDTO>> MovimientosDelDia(DateTime inicioUtc, DateTime finUtc)
    {
        var ventas = await db.PagosVenta.AsNoTracking()
            .Where(p => p.Venta!.CanalDeVenta == CanalVenta.Presencial
                && p.Venta.Estado == EstadosVenta.Completada
                && p.Venta.EstadoRegistro != EstadoRegistro.eliminado
                && p.EstadoRegistro != EstadoRegistro.eliminado
                && p.Venta.FechaHora >= inicioUtc && p.Venta.FechaHora < finUtc)
            .Select(p => new CajaMovimientoDTO
            {
                Fecha = p.Venta!.FechaHora,
                Concepto = $"Venta presencial #{p.VentaId}",
                Cliente = p.Venta.Cliente.Nombre + (p.Venta.Cliente.Apellido != null ? " " + p.Venta.Cliente.Apellido : ""),
                Medio = p.Pago!.Tipo,
                Monto = p.Monto,
                Tipo = "Venta presencial"
            }).ToListAsync();

        var pagosCuenta = await db.MovimientosCuentaCorriente.AsNoTracking()
            .Where(m => m.Tipo == TipoMovimientoCuentaCorriente.Pago
                && m.EstadoRegistro != EstadoRegistro.eliminado
                && m.Fecha >= inicioUtc && m.Fecha < finUtc)
            .Select(m => new CajaMovimientoDTO
            {
                Fecha = m.Fecha,
                Concepto = m.VentaId.HasValue ? $"Pago de cuenta corriente (venta #{m.VentaId})" : "Pago de cuenta corriente",
                Cliente = m.Cliente.Nombre + (m.Cliente.Apellido != null ? " " + m.Cliente.Apellido : ""),
                Medio = "Pago recibido",
                Monto = m.Monto,
                Tipo = "Cuenta corriente"
            }).ToListAsync();

        return ventas.Concat(pagosCuenta).OrderBy(m => m.Fecha).ToList();
    }
}
