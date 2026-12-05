namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class VarianteCatalogoTiendaDTO
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string Marca { get; set; } = string.Empty;
    public int MarcaId { get; set; }
    public int ColorId { get; set; }
    public string Color { get; set; } = string.Empty;
    public string Talle { get; set; } = string.Empty;
    public string? ImagenUrl { get; set; }
    public decimal Precio { get; set; }
    public decimal? PrecioOferta { get; set; }
    public List<string> Etiquetas { get; set; } = new();
    public List<PromocionTiendaDTO> Promociones { get; set; } = new();
}
