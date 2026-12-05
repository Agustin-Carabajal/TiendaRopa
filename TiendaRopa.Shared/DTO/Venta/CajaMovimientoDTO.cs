namespace TiendaRopa.Shared.DTO.Venta;

public class CajaMovimientoDTO
{
    public DateTime Fecha { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
    public string Medio { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public string Tipo { get; set; } = string.Empty;
}
