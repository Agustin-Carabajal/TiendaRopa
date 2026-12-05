namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class BannerTiendaPublicoDTO
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Texto { get; set; }
    public string UrlImagen { get; set; } = string.Empty;
    public string? UrlDestino { get; set; }
    public int Orden { get; set; }
    public int? ProductoId { get; set; }
    public string? ProductoNombre { get; set; }
    public int? PromocionId { get; set; }
    public string? PromocionNombre { get; set; }
}
