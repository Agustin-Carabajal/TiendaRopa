using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Servicio.ServiciosTienda;

public sealed class CarritoMemoriaServicio
{
    private readonly Dictionary<int, LineaCarritoMemoria> lineas = new();

    public event Action? Cambio;
    public IReadOnlyCollection<LineaCarritoMemoria> Lineas => lineas.Values.ToArray();
    public int CantidadTotal => lineas.Values.Sum(x => x.Cantidad);
    public decimal Subtotal => lineas.Values.Sum(x => x.PrecioUnitario * x.Cantidad);

    public void Agregar(ProductoDetalleTiendaDTO producto, VarianteTiendaDTO variante, int cantidad)
    {
        if (cantidad < 1 || variante.Stock < 1) return;
        var precio = variante.PrecioOferta ?? variante.Precio;
        if (lineas.TryGetValue(variante.Id, out var existente))
        {
            existente.Cantidad = Math.Min(existente.Cantidad + cantidad, variante.Stock);
            existente.StockDisponible = variante.Stock;
            existente.PrecioUnitario = precio;
        }
        else
        {
            lineas[variante.Id] = new LineaCarritoMemoria
            {
                VarianteId = variante.Id,
                Nombre = producto.Nombre,
                Marca = producto.Marca,
                Color = variante.Color,
                Talle = variante.Talle,
                ImagenUrl = variante.ImagenUrl,
                PrecioOriginal = variante.Precio,
                PrecioUnitario = precio,
                StockDisponible = variante.Stock,
                Cantidad = Math.Min(cantidad, variante.Stock)
            };
        }
        Cambio?.Invoke();
    }

    public void CambiarCantidad(int varianteId, int cantidad)
    {
        if (!lineas.TryGetValue(varianteId, out var linea)) return;
        if (cantidad <= 0) lineas.Remove(varianteId);
        else linea.Cantidad = Math.Min(cantidad, linea.StockDisponible);
        Cambio?.Invoke();
    }

    public void Quitar(int varianteId)
    {
        if (lineas.Remove(varianteId)) Cambio?.Invoke();
    }

    public void Limpiar()
    {
        if (lineas.Count == 0) return;
        lineas.Clear();
        Cambio?.Invoke();
    }

    public void Restaurar(IEnumerable<LineaCarritoMemoria> items)
    {
        if (lineas.Count > 0) return;
        foreach (var item in items.Where(x => x.VarianteId > 0 && x.Cantidad > 0 && x.StockDisponible > 0))
        {
            item.Cantidad = Math.Min(item.Cantidad, item.StockDisponible);
            lineas[item.VarianteId] = item;
        }
        Cambio?.Invoke();
    }
}

public sealed class LineaCarritoMemoria
{
    public int VarianteId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Marca { get; init; } = string.Empty;
    public string Color { get; init; } = string.Empty;
    public string Talle { get; init; } = string.Empty;
    public string? ImagenUrl { get; init; }
    public decimal PrecioOriginal { get; init; }
    public decimal PrecioUnitario { get; set; }
    public int StockDisponible { get; set; }
    public int Cantidad { get; set; }
}
