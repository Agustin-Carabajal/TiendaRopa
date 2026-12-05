namespace TiendaRopa.BD.Datos.Entity;

public class PromocionProducto : EntityBase
{
    public int PromocionId { get; set; }
    public Promocion Promocion { get; set; } = null!;

    public int ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
}
