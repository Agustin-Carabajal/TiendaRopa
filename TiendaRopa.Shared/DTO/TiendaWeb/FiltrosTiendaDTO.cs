namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class FiltrosTiendaDTO
{
    public List<FiltroOpcionTiendaDTO> Etiquetas { get; set; } = new();
    public List<FiltroOpcionTiendaDTO> Marcas { get; set; } = new();
    public List<FiltroOpcionTiendaDTO> Colores { get; set; } = new();
}
