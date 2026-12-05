using System.ComponentModel.DataAnnotations;

namespace TiendaRopa.Shared.DTO.TiendaWeb;

public sealed class CompraWebCrearDTO
{
    [Required, MinLength(1)]
    public List<LineaCompraWebDTO> Items { get; set; } = new();

    public bool RequiereEnvio { get; set; }

    [MaxLength(200)]
    public string? DireccionEnvio { get; set; }
}

public sealed class LineaCompraWebDTO
{
    [Range(1, int.MaxValue)]
    public int VarianteId { get; set; }

    [Range(1, 100)]
    public int Cantidad { get; set; }
}

public sealed class CompraWebResultadoDTO
{
    public int VentaId { get; set; }
    public decimal Monto { get; set; }
    public string Estado { get; set; } = string.Empty;
}

public sealed class ResultadoCompraWebDTO
{
    public bool Exito { get; set; }
    public bool RequiereInicioSesion { get; set; }
    public int CodigoHttp { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public CompraWebResultadoDTO? Compra { get; set; }
}

public sealed class InicioPagoMercadoPagoDTO
{
    public bool Exito { get; set; }
    public bool RequiereInicioSesion { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public string? CheckoutUrl { get; set; }
}

public sealed class EstadoPagoWebDTO
{
    public int VentaId { get; set; }
    public string EstadoVenta { get; set; } = string.Empty;
    public string EstadoPago { get; set; } = string.Empty;
    public decimal Monto { get; set; }
}
