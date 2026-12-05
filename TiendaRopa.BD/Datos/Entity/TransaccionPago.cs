namespace TiendaRopa.BD.Datos.Entity;

public class TransaccionPago : EntityBase
{
    public string Proveedor { get; set; } = string.Empty;
    public string? IdentificadorExterno { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? MetodoPago { get; set; }
    public string ClaveIdempotencia { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaActualizacion { get; set; }

    public int VentaId { get; set; }
    public Venta Venta { get; set; } = null!;
}
