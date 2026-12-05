using System.ComponentModel.DataAnnotations;

namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class BannerTiendaDTO
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(150)]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Texto { get; set; }

    [Required(ErrorMessage = "Seleccioná una imagen para el banner.")]
    public string UrlImagen { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? UrlDestino { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "El orden no puede ser negativo.")]
    public int Orden { get; set; }

    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool Habilitado { get; set; }
    public int? ProductoId { get; set; }
    public int? PromocionId { get; set; }

    public string? ProductoNombre { get; set; }
    public string? PromocionNombre { get; set; }
}
