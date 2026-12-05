namespace TiendaRopa.Shared.DTO.TiendaWeb;

public class ResultadoCatalogoTiendaDTO
{
    public List<VarianteCatalogoTiendaDTO> Variantes { get; set; } = new();
    public int Pagina { get; set; }
    public int TamanoPagina { get; set; }
    public int Total { get; set; }
}
