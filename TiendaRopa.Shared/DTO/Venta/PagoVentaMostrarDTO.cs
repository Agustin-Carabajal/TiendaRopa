namespace TiendaRopa.Shared.DTO.Venta;
public class PagoVentaMostrarDTO
{
    public int PagoId { get; set; }
    public string Metodo { get; set; } = string.Empty;
    public decimal Monto { get; set; }
}
