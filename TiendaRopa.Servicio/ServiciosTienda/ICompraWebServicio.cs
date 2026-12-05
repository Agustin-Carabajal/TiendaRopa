using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Servicio.ServiciosTienda;

public interface ICompraWebServicio
{
    Task<ResultadoCompraWebDTO> CrearAsync(CompraWebCrearDTO request);
    Task<InicioPagoMercadoPagoDTO> IniciarPagoAsync(int ventaId);
    Task<EstadoPagoWebDTO?> ConsultarPagoAsync(int ventaId);
}
