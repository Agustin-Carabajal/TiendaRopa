namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class VarianteTiendaDTO
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int ColorId { get; set; }
    public string Color { get; set; } = string.Empty;
    public int TalleId { get; set; }
    public string Talle { get; set; } = string.Empty;
    public string? ImagenUrl { get; set; }
    public int Stock { get; set; }
    public decimal Precio { get; set; }
    public decimal? PrecioOferta { get; set; }
    public List<string> Etiquetas { get; set; } = new();
}
