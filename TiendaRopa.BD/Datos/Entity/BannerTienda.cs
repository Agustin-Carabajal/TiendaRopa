namespace TiendaRopa.BD.Datos.Entity;

public class BannerTienda : EntityBase
{
    public string Titulo { get; set; } = string.Empty;
    public string? Texto { get; set; }
    public string UrlImagen { get; set; } = string.Empty;
    public string? UrlDestino { get; set; }
    public int Orden { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool Habilitado { get; set; }

    public int? ProductoId { get; set; }
    public Producto? Producto { get; set; }

    public int? PromocionId { get; set; }
    public Promocion? Promocion { get; set; }
}
