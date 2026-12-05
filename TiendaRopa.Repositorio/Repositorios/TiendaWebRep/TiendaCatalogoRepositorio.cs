using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;
using TiendaRopa.BD.Datos.Entity;
using TiendaRopa.Shared.DTO.TiendaWeb;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public class TiendaCatalogoRepositorio : ITiendaCatalogoRepositorio
{
    private readonly AppDbContext context;

    public TiendaCatalogoRepositorio(AppDbContext context) => this.context = context;

    public async Task<ResultadoCatalogoTiendaDTO> BuscarAsync(
        string? texto, IReadOnlyCollection<int>? etiquetaIds, IReadOnlyCollection<int>? marcaIds,
        IReadOnlyCollection<int>? colorIds, int pagina, int tamanoPagina)
    {
        pagina = Math.Max(1, pagina);
        tamanoPagina = Math.Clamp(tamanoPagina, 1, 48);
        var etiquetas = etiquetaIds?.Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();
        var marcas = marcaIds?.Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();
        var colores = colorIds?.Where(id => id > 0).Distinct().ToArray() ?? Array.Empty<int>();

        var variantes = VariantesDisponibles();
        if (colores.Length > 0)
            variantes = variantes.Where(v => colores.Contains(v.ProductoColor!.ColorId));
        if (marcas.Length > 0)
            variantes = variantes.Where(v => marcas.Contains(v.ProductoColor!.Producto!.MarcaId));
        if (etiquetas.Length > 0)
            variantes = variantes.Where(v => context.VariantesEtiquetas.Any(ve =>
                ve.VarianteId == v.Id && ve.EstadoRegistro == EstadoRegistro.activo
                && etiquetas.Contains(ve.EtiquetaId)
                && ve.Etiqueta != null && ve.Etiqueta.EstadoRegistro == EstadoRegistro.activo));

        var termino = texto?.Trim();
        if (termino?.Length > 100) termino = termino[..100];
        if (!string.IsNullOrWhiteSpace(termino))
        {
            var patron = $"%{termino}%";
            variantes = variantes.Where(v =>
                EF.Functions.ILike(v.ProductoColor!.Producto!.NombreProducto, patron)
                || (v.ProductoColor.Producto.DescripcionProducto != null
                    && EF.Functions.ILike(v.ProductoColor.Producto.DescripcionProducto, patron))
                || (v.ProductoColor.Producto.Marca != null
                    && EF.Functions.ILike(v.ProductoColor.Producto.Marca.NombreMarca, patron))
                || EF.Functions.ILike(v.ProductoColor.Color!.NombreColor, patron)
                || EF.Functions.ILike(v.Talle!.NombreTalle, patron)
                || context.VariantesEtiquetas.Any(ve => ve.VarianteId == v.Id
                    && ve.EstadoRegistro == EstadoRegistro.activo
                    && ve.Etiqueta != null && ve.Etiqueta.EstadoRegistro == EstadoRegistro.activo
                    && EF.Functions.ILike(ve.Etiqueta.Nombre, patron)));
        }

        var total = await variantes.CountAsync();
        var items = await variantes
            .OrderBy(v => v.ProductoColor!.Producto!.NombreProducto)
            .ThenBy(v => v.ProductoColor!.Color!.NombreColor)
            .ThenBy(v => v.Talle!.NombreTalle)
            .ThenBy(v => v.Id)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(v => new VarianteCatalogoTiendaDTO
            {
                Id = v.Id,
                ProductoId = v.ProductoColor!.ProductoId,
                Nombre = v.ProductoColor.Producto!.NombreProducto,
                Descripcion = v.ProductoColor.Producto.DescripcionProducto,
                Marca = v.ProductoColor.Producto.Marca != null
                    ? v.ProductoColor.Producto.Marca.NombreMarca : "Sin marca",
                MarcaId = v.ProductoColor.Producto.MarcaId,
                ColorId = v.ProductoColor.ColorId,
                Color = v.ProductoColor.Color!.NombreColor,
                Talle = v.Talle!.NombreTalle,
                ImagenUrl = v.ProductoColor.UrlImagen,
                Precio = v.PrecioVenta
            })
            .ToListAsync();

        await EnriquecerTarjetasAsync(items);
        return new ResultadoCatalogoTiendaDTO
        {
            Variantes = items,
            Pagina = pagina,
            TamanoPagina = tamanoPagina,
            Total = total
        };
    }

    public async Task<List<VarianteCatalogoTiendaDTO>> SugerenciasAsync(string texto)
    {
        var termino = texto.Trim();
        if (termino.Length > 100) termino = termino[..100];
        if (termino.Length < 2) return new();

        var patron = $"%{termino}%";
        var prefijo = $"{termino}%";
        var variantes = VariantesDisponibles();
        var items = await variantes
            .Where(v => EF.Functions.ILike(v.ProductoColor!.Producto!.NombreProducto, patron)
                || (v.ProductoColor.Producto.DescripcionProducto != null
                    && EF.Functions.ILike(v.ProductoColor.Producto.DescripcionProducto, patron))
                || (v.ProductoColor.Producto.Marca != null
                    && EF.Functions.ILike(v.ProductoColor.Producto.Marca.NombreMarca, patron))
                || EF.Functions.ILike(v.ProductoColor.Color!.NombreColor, patron)
                || EF.Functions.ILike(v.Talle!.NombreTalle, patron)
                || context.VariantesEtiquetas.Any(ve => ve.VarianteId == v.Id
                    && ve.EstadoRegistro == EstadoRegistro.activo
                    && ve.Etiqueta != null && ve.Etiqueta.EstadoRegistro == EstadoRegistro.activo
                    && EF.Functions.ILike(ve.Etiqueta.Nombre, patron)))
            .OrderByDescending(v => EF.Functions.ILike(v.ProductoColor!.Producto!.NombreProducto, termino))
            .ThenByDescending(v => EF.Functions.ILike(v.ProductoColor!.Producto!.NombreProducto, prefijo))
            .ThenByDescending(v => v.ProductoColor!.Producto!.Marca != null
                && EF.Functions.ILike(v.ProductoColor.Producto.Marca.NombreMarca, prefijo))
            .ThenByDescending(v => EF.Functions.ILike(v.ProductoColor!.Color!.NombreColor, prefijo))
            .ThenBy(v => v.ProductoColor!.Producto!.NombreProducto)
            .ThenBy(v => v.ProductoColor!.Color!.NombreColor)
            .ThenBy(v => v.Talle!.NombreTalle)
            .Take(8)
            .Select(v => new VarianteCatalogoTiendaDTO
            {
                Id = v.Id,
                ProductoId = v.ProductoColor!.ProductoId,
                Nombre = v.ProductoColor.Producto!.NombreProducto,
                Descripcion = v.ProductoColor.Producto.DescripcionProducto,
                Marca = v.ProductoColor.Producto.Marca != null
                    ? v.ProductoColor.Producto.Marca.NombreMarca : "Sin marca",
                MarcaId = v.ProductoColor.Producto.MarcaId,
                ColorId = v.ProductoColor.ColorId,
                Color = v.ProductoColor.Color!.NombreColor,
                Talle = v.Talle!.NombreTalle,
                ImagenUrl = v.ProductoColor.UrlImagen,
                Precio = v.PrecioVenta
            })
            .ToListAsync();
        await EnriquecerTarjetasAsync(items);
        return items;
    }

    public async Task<FiltrosTiendaDTO> ObtenerFiltrosAsync()
    {
        var disponibles = VariantesDisponibles();
        var productoIds = disponibles.Select(v => v.ProductoColor!.ProductoId).Distinct();
        var etiquetaIds = context.VariantesEtiquetas
            .Where(ve => disponibles.Any(v => v.Id == ve.VarianteId)
                && ve.EstadoRegistro == EstadoRegistro.activo
                && ve.Etiqueta != null && ve.Etiqueta.EstadoRegistro == EstadoRegistro.activo)
            .Select(ve => ve.EtiquetaId).Distinct();
        var colorIds = disponibles.Select(v => v.ProductoColor!.ColorId).Distinct();

        return new FiltrosTiendaDTO
        {
            Etiquetas = await context.Etiquetas.AsNoTracking()
                .Where(e => e.EstadoRegistro == EstadoRegistro.activo && etiquetaIds.Contains(e.Id))
                .OrderBy(e => e.Nombre)
                .Select(e => new FiltroOpcionTiendaDTO { Id = e.Id, Nombre = e.Nombre })
                .ToListAsync(),
            Marcas = await context.Marcas.AsNoTracking()
                .Where(m => m.EstadoRegistro == EstadoRegistro.activo
                    && context.Productos.Any(p => p.MarcaId == m.Id && productoIds.Contains(p.Id)))
                .OrderBy(m => m.NombreMarca)
                .Select(m => new FiltroOpcionTiendaDTO { Id = m.Id, Nombre = m.NombreMarca })
                .ToListAsync(),
            Colores = await context.Colores.AsNoTracking()
                .Where(c => c.EstadoRegistro == EstadoRegistro.activo && colorIds.Contains(c.Id))
                .OrderBy(c => c.NombreColor)
                .Select(c => new FiltroOpcionTiendaDTO { Id = c.Id, Nombre = c.NombreColor })
                .ToListAsync()
        };
    }

    public Task<ProductoDetalleTiendaDTO?> ObtenerDetalleAsync(int productoId)
        => ObtenerDetallePorProductoAsync(productoId);

    public async Task<ProductoDetalleTiendaDTO?> ObtenerDetallePorVarianteAsync(int varianteId)
    {
        var variante = await context.Variantes.AsNoTracking()
            .Where(v => v.Id == varianteId && v.EstadoRegistro == EstadoRegistro.activo
                && v.ProductoColor != null && v.ProductoColor.EstadoRegistro == EstadoRegistro.activo
                && v.ProductoColor.Producto != null && v.ProductoColor.Producto.EstadoRegistro == EstadoRegistro.activo
                && v.ProductoColor.Color != null && v.ProductoColor.Color.EstadoRegistro == EstadoRegistro.activo
                && v.Talle != null && v.Talle.EstadoRegistro == EstadoRegistro.activo)
            .Select(v => new { v.ProductoColor!.ProductoId, NoDisponible = !v.Activo || v.Stock <= 0 })
            .FirstOrDefaultAsync();
        if (variante == null) return null;

        var producto = await ObtenerDetallePorProductoAsync(variante.ProductoId);
        if (producto != null)
            producto.VarianteSolicitadaNoDisponible = variante.NoDisponible;
        return producto;
    }

    private async Task<ProductoDetalleTiendaDTO?> ObtenerDetallePorProductoAsync(int productoId)
    {
        var producto = await context.Productos.AsNoTracking()
            .Where(p => p.Id == productoId && p.EstadoRegistro == EstadoRegistro.activo)
            .Select(p => new ProductoDetalleTiendaDTO
            {
                Id = p.Id,
                Nombre = p.NombreProducto,
                Descripcion = p.DescripcionProducto,
                Marca = p.Marca != null ? p.Marca.NombreMarca : "Sin marca"
            })
            .FirstOrDefaultAsync();
        if (producto == null) return null;

        producto.Variantes = await context.Variantes.AsNoTracking()
            .Where(v => v.ProductoColor != null && v.ProductoColor.ProductoId == productoId
                && v.EstadoRegistro == EstadoRegistro.activo && v.Activo
                && v.ProductoColor.EstadoRegistro == EstadoRegistro.activo
                && v.ProductoColor.Color != null && v.ProductoColor.Color.EstadoRegistro == EstadoRegistro.activo
                && v.Talle != null && v.Talle.EstadoRegistro == EstadoRegistro.activo)
            .OrderBy(v => v.ProductoColor!.Color!.NombreColor)
            .ThenBy(v => v.Talle!.NombreTalle)
            .Select(v => new VarianteTiendaDTO
            {
                Id = v.Id,
                Codigo = v.CodVariante,
                ColorId = v.ProductoColor!.ColorId,
                Color = v.ProductoColor.Color!.NombreColor,
                TalleId = v.TalleId,
                Talle = v.Talle!.NombreTalle,
                ImagenUrl = v.ProductoColor.UrlImagen,
                Stock = v.Stock,
                Precio = v.PrecioVenta
            })
            .ToListAsync();

        await CargarEtiquetasVariantesAsync(producto.Variantes);
        producto.Promociones = await ObtenerPromocionesAsync(new[] { productoId });
        foreach (var variante in producto.Variantes)
            variante.PrecioOferta = CalcularPrecioOferta(variante.Precio, producto.Promociones);
        return producto;
    }

    public async Task<List<BannerTiendaPublicoDTO>> ListarBannersAsync()
    {
        var ahora = DateTime.UtcNow;
        return await context.BannersTienda.AsNoTracking()
            .Where(b => b.EstadoRegistro == EstadoRegistro.activo && b.Habilitado
                && (!b.FechaInicio.HasValue || b.FechaInicio <= ahora)
                && (!b.FechaFin.HasValue || b.FechaFin >= ahora)
                && (!b.ProductoId.HasValue || context.Productos.Any(p => p.Id == b.ProductoId
                    && p.EstadoRegistro == EstadoRegistro.activo
                    && VariantesDisponibles().Any(v => v.ProductoColor!.ProductoId == p.Id)))
                && (!b.PromocionId.HasValue || context.Promociones.Any(p => p.Id == b.PromocionId
                    && p.EstadoRegistro == EstadoRegistro.activo && p.Habilitada && p.SoloWeb
                    && p.FechaInicio <= ahora && p.FechaFin >= ahora)))
            .OrderBy(b => b.Orden)
            .ThenBy(b => b.Id)
            .Select(b => new BannerTiendaPublicoDTO
            {
                Id = b.Id,
                Titulo = b.Titulo,
                Texto = b.Texto,
                UrlImagen = b.UrlImagen,
                UrlDestino = b.UrlDestino,
                Orden = b.Orden,
                ProductoId = b.ProductoId,
                ProductoNombre = b.Producto != null ? b.Producto.NombreProducto : null,
                PromocionId = b.PromocionId,
                PromocionNombre = b.Promocion != null ? b.Promocion.Nombre : null
            })
            .ToListAsync();
    }

    public async Task<List<VarianteCatalogoTiendaDTO>> ListarDestacadosAsync()
    {
        var ids = (await ListarBannersAsync())
            .Where(b => b.ProductoId.HasValue)
            .Select(b => b.ProductoId!.Value)
            .Distinct()
            .ToList();
        if (ids.Count == 0) return new();

        var items = await VariantesDisponibles()
            .Where(v => ids.Contains(v.ProductoColor!.ProductoId))
            .OrderBy(v => v.ProductoColor!.Producto!.NombreProducto)
            .ThenBy(v => v.ProductoColor!.Color!.NombreColor)
            .ThenBy(v => v.Talle!.NombreTalle)
            .Select(v => new VarianteCatalogoTiendaDTO
            {
                Id = v.Id,
                ProductoId = v.ProductoColor!.ProductoId,
                Nombre = v.ProductoColor.Producto!.NombreProducto,
                Descripcion = v.ProductoColor.Producto.DescripcionProducto,
                Marca = v.ProductoColor.Producto.Marca != null
                    ? v.ProductoColor.Producto.Marca.NombreMarca : "Sin marca",
                MarcaId = v.ProductoColor.Producto.MarcaId,
                ColorId = v.ProductoColor.ColorId,
                Color = v.ProductoColor.Color!.NombreColor,
                Talle = v.Talle!.NombreTalle,
                ImagenUrl = v.ProductoColor.UrlImagen,
                Precio = v.PrecioVenta
            })
            .ToListAsync();
        await EnriquecerTarjetasAsync(items);
        return items;
    }

    private IQueryable<Variante> VariantesDisponibles() => context.Variantes.AsNoTracking()
        .Where(v => v.EstadoRegistro == EstadoRegistro.activo && v.Activo && v.Stock > 0
            && v.ProductoColor != null && v.ProductoColor.EstadoRegistro == EstadoRegistro.activo
            && v.ProductoColor.Producto != null
            && v.ProductoColor.Producto.EstadoRegistro == EstadoRegistro.activo
            && v.ProductoColor.Color != null && v.ProductoColor.Color.EstadoRegistro == EstadoRegistro.activo
            && v.Talle != null && v.Talle.EstadoRegistro == EstadoRegistro.activo);

    private async Task EnriquecerTarjetasAsync(List<VarianteCatalogoTiendaDTO> items)
    {
        if (items.Count == 0) return;
        var varianteIds = items.Select(item => item.Id).ToArray();
        var productoIds = items.Select(item => item.ProductoId).Distinct().ToArray();

        var etiquetas = await context.VariantesEtiquetas.AsNoTracking()
            .Where(ve => ve.EstadoRegistro == EstadoRegistro.activo && varianteIds.Contains(ve.VarianteId)
                && ve.Etiqueta != null && ve.Etiqueta.EstadoRegistro == EstadoRegistro.activo)
            .Select(ve => new { ve.VarianteId, Nombre = ve.Etiqueta!.Nombre })
            .ToListAsync();

        var promociones = await context.PromocionesProductos.AsNoTracking()
            .Where(pp => pp.EstadoRegistro == EstadoRegistro.activo && productoIds.Contains(pp.ProductoId)
                && pp.Promocion != null
                && pp.Promocion.EstadoRegistro == EstadoRegistro.activo
                && pp.Promocion.Habilitada && pp.Promocion.SoloWeb
                && pp.Promocion.FechaInicio <= DateTime.UtcNow
                && pp.Promocion.FechaFin >= DateTime.UtcNow)
            .Select(pp => new
            {
                pp.ProductoId,
                Promo = new PromocionTiendaDTO
                {
                    Nombre = pp.Promocion!.Nombre,
                    Descripcion = pp.Promocion.Descripcion,
                    Tipo = pp.Promocion.Tipo,
                    Valor = pp.Promocion.Valor,
                    Acumulable = pp.Promocion.Acumulable
                }
            })
            .ToListAsync();

        var etiquetasPorVariante = etiquetas.GroupBy(e => e.VarianteId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Nombre).Distinct().ToList());
        var promocionesPorProducto = promociones.GroupBy(p => p.ProductoId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Promo).ToList());

        foreach (var item in items)
        {
            item.Etiquetas = etiquetasPorVariante.GetValueOrDefault(item.Id, new());
            item.Promociones = promocionesPorProducto.GetValueOrDefault(item.ProductoId, new());
            item.PrecioOferta = CalcularPrecioOferta(item.Precio, item.Promociones);
        }
    }

    private async Task CargarEtiquetasVariantesAsync(List<VarianteTiendaDTO> variantes)
    {
        var ids = variantes.Select(v => v.Id).ToArray();
        var etiquetas = await context.VariantesEtiquetas.AsNoTracking()
            .Where(ve => ids.Contains(ve.VarianteId) && ve.EstadoRegistro == EstadoRegistro.activo
                && ve.Etiqueta != null && ve.Etiqueta.EstadoRegistro == EstadoRegistro.activo)
            .Select(ve => new { ve.VarianteId, Nombre = ve.Etiqueta!.Nombre })
            .ToListAsync();
        var grupos = etiquetas.GroupBy(e => e.VarianteId)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Nombre).Distinct().ToList());
        foreach (var variante in variantes)
            variante.Etiquetas = grupos.GetValueOrDefault(variante.Id, new());
    }

    private async Task<List<PromocionTiendaDTO>> ObtenerPromocionesAsync(int[] productoIds) =>
        await context.PromocionesProductos.AsNoTracking()
            .Where(pp => pp.EstadoRegistro == EstadoRegistro.activo && productoIds.Contains(pp.ProductoId)
                && pp.Promocion != null
                && pp.Promocion.EstadoRegistro == EstadoRegistro.activo
                && pp.Promocion.Habilitada && pp.Promocion.SoloWeb
                && pp.Promocion.FechaInicio <= DateTime.UtcNow
                && pp.Promocion.FechaFin >= DateTime.UtcNow)
            .Select(pp => new PromocionTiendaDTO
            {
                Nombre = pp.Promocion!.Nombre,
                Descripcion = pp.Promocion.Descripcion,
                Tipo = pp.Promocion.Tipo,
                Valor = pp.Promocion.Valor,
                Acumulable = pp.Promocion.Acumulable
            })
            .Distinct()
            .ToListAsync();

    private static decimal? CalcularPrecioOferta(decimal precio, List<PromocionTiendaDTO> promociones)
    {
        var ofertas = promociones
            .Where(p => !p.Acumulable && p.Tipo != TipoPromocion.DosPorUno)
            .Select(p => AplicarPromocion(precio, p))
            .Where(valor => valor.HasValue && valor.Value < precio)
            .Select(valor => valor!.Value)
            .ToList();

        var acumulables = promociones.Where(p => p.Acumulable && p.Tipo != TipoPromocion.DosPorUno).ToList();
        if (acumulables.Count > 0)
        {
            var precioAcumulado = precio;
            foreach (var promocion in acumulables.OrderBy(p => p.Tipo))
                precioAcumulado = AplicarPromocion(precioAcumulado, promocion) ?? precioAcumulado;
            if (precioAcumulado < precio) ofertas.Add(precioAcumulado);
        }

        return ofertas.Count == 0 ? null : ofertas.Min();
    }

    private static decimal? AplicarPromocion(decimal precio, PromocionTiendaDTO promocion) => promocion.Tipo switch
    {
        TipoPromocion.Porcentaje when promocion.Valor > 0 && promocion.Valor <= 100
            => Math.Round(precio * (1m - promocion.Valor / 100m), 2, MidpointRounding.AwayFromZero),
        TipoPromocion.PrecioFijo when promocion.Valor > 0
            => Math.Min(precio, promocion.Valor),
        _ => null
    };

}
