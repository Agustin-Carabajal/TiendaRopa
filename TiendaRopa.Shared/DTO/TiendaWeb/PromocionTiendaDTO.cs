using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class PromocionTiendaDTO
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public TipoPromocion Tipo { get; set; }
    public decimal Valor { get; set; }
    public bool Acumulable { get; set; }
}
