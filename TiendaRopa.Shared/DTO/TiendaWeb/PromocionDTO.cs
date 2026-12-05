using System.ComponentModel.DataAnnotations;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class PromocionDTO
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Descripcion { get; set; }

    public TipoPromocion Tipo { get; set; }

    [Range(0, 999999999, ErrorMessage = "El valor no puede ser negativo.")]
    public decimal Valor { get; set; }

    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today.AddDays(7);
    public bool Habilitada { get; set; }
    public bool SoloWeb { get; set; } = true;
    public bool Acumulable { get; set; }

    public List<int> ProductoIds { get; set; } = new();
    public List<string> Productos { get; set; } = new();
}
