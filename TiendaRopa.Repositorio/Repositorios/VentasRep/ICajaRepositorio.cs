using TiendaRopa.Shared.DTO.Venta;

namespace TiendaRopa.Repositorio.Repositorios.VentasRep;

public interface ICajaRepositorio
{
    Task<List<CajaMovimientoDTO>> MovimientosDelDia(DateTime inicioUtc, DateTime finUtc);
}
