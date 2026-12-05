namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class ProductoDetalleTiendaDTO
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Marca { get; set; } = string.Empty;
    public bool VarianteSolicitadaNoDisponible { get; set; }
    public List<VarianteTiendaDTO> Variantes { get; set; } = new();
    public List<PromocionTiendaDTO> Promociones { get; set; } = new();
}
