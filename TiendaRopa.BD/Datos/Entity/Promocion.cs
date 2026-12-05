using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.BD.Datos.Entity;

public class Promocion : EntityBase
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public TipoPromocion Tipo { get; set; }
    public decimal Valor { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public bool Habilitada { get; set; }
    public bool SoloWeb { get; set; }
    public bool Acumulable { get; set; }

    public ICollection<PromocionProducto> Productos { get; set; } = new List<PromocionProducto>();
}
