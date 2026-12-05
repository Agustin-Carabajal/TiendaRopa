using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;
using TiendaRopa.BD.Datos.Entity;
using TiendaRopa.Shared.DTO.TiendaWeb;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public class PromocionRepositorio : IPromocionRepositorio
{
    private readonly AppDbContext context;

    public PromocionRepositorio(AppDbContext context) => this.context = context;

    public Task<List<PromocionDTO>> ListarAsync() => context.Promociones
        .AsNoTracking()
        .Where(p => p.EstadoRegistro != EstadoRegistro.eliminado)
        .OrderByDescending(p => p.FechaInicio)
        .ThenBy(p => p.Nombre)
        .Select(p => new PromocionDTO
        {
            Id = p.Id,
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            Tipo = p.Tipo,
            Valor = p.Valor,
            FechaInicio = p.FechaInicio,
            FechaFin = p.FechaFin,
            Habilitada = p.Habilitada,
            SoloWeb = p.SoloWeb,
            Acumulable = p.Acumulable,
            ProductoIds = p.Productos
                .Where(pp => pp.EstadoRegistro == EstadoRegistro.activo)
                .Select(pp => pp.ProductoId)
                .ToList(),
            Productos = p.Productos
                .Where(pp => pp.EstadoRegistro == EstadoRegistro.activo)
                .Select(pp => pp.Producto.NombreProducto)
                .ToList()
        })
        .ToListAsync();

    public async Task<ResultadoConfiguracionTienda> CrearAsync(PromocionDTO dto)
    {
        var ids = (dto.ProductoIds ?? new()).Distinct().ToList();
        var error = await ValidarAsync(dto, ids);
        if (error != null) return ResultadoConfiguracionTienda.Falla(error);

        await using var tx = await context.Database.BeginTransactionAsync();
        var promocion = CrearEntidad(dto);
        promocion.EstadoRegistro = EstadoRegistro.activo;
        context.Promociones.Add(promocion);
        await context.SaveChangesAsync();

        foreach (var productoId in ids)
            context.PromocionesProductos.Add(new PromocionProducto
            {
                PromocionId = promocion.Id,
                ProductoId = productoId,
                EstadoRegistro = EstadoRegistro.activo
            });

        await context.SaveChangesAsync();
        await tx.CommitAsync();
        return ResultadoConfiguracionTienda.Ok(promocion.Id);
    }

    public async Task<ResultadoConfiguracionTienda> ActualizarAsync(int id, PromocionDTO dto)
    {
        var promocion = await context.Promociones
            .Include(p => p.Productos)
            .FirstOrDefaultAsync(p => p.Id == id && p.EstadoRegistro != EstadoRegistro.eliminado);
        if (promocion == null) return ResultadoConfiguracionTienda.Falla("No se encontró la promoción.");

        var ids = (dto.ProductoIds ?? new()).Distinct().ToList();
        var error = await ValidarAsync(dto, ids);
        if (error != null) return ResultadoConfiguracionTienda.Falla(error);

        await using var tx = await context.Database.BeginTransactionAsync();
        promocion.Nombre = dto.Nombre.Trim();
        promocion.Descripcion = Normalizar(dto.Descripcion);
        promocion.Tipo = dto.Tipo;
        promocion.Valor = dto.Valor;
        promocion.FechaInicio = AUtc(dto.FechaInicio);
        promocion.FechaFin = AUtc(dto.FechaFin);
        promocion.Habilitada = dto.Habilitada;
        promocion.SoloWeb = dto.SoloWeb;
        promocion.Acumulable = dto.Acumulable;

        foreach (var relacion in promocion.Productos)
        {
            relacion.EstadoRegistro = ids.Contains(relacion.ProductoId)
                ? EstadoRegistro.activo
                : EstadoRegistro.eliminado;
        }

        foreach (var productoId in ids)
        {
            if (!promocion.Productos.Any(pp => pp.ProductoId == productoId))
            {
                promocion.Productos.Add(new PromocionProducto
                {
                    ProductoId = productoId,
                    EstadoRegistro = EstadoRegistro.activo
                });
            }
        }

        await context.SaveChangesAsync();
        await tx.CommitAsync();
        return ResultadoConfiguracionTienda.Ok(id);
    }

    public async Task<ResultadoConfiguracionTienda> EliminarAsync(int id)
    {
        var promocion = await context.Promociones.FirstOrDefaultAsync(p =>
            p.Id == id && p.EstadoRegistro != EstadoRegistro.eliminado);
        if (promocion == null) return ResultadoConfiguracionTienda.Falla("No se encontró la promoción.");

        promocion.EstadoRegistro = EstadoRegistro.eliminado;
        promocion.Habilitada = false;
        promocion.Observacion = $"Promoción eliminada el {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC.";
        await context.SaveChangesAsync();
        return ResultadoConfiguracionTienda.Ok(id);
    }

    private async Task<string?> ValidarAsync(PromocionDTO dto, List<int> productoIds)
    {
        if (!Enum.IsDefined(dto.Tipo))
            return "El tipo de promoción seleccionado no es válido.";

        if (dto.FechaInicio >= dto.FechaFin)
            return "La fecha de fin debe ser posterior a la fecha de inicio.";

        if (productoIds.Count == 0)
            return "Seleccioná al menos un producto para aplicar la promoción.";

        if (dto.Tipo == TipoPromocion.Porcentaje && (dto.Valor <= 0 || dto.Valor > 100))
            return "El porcentaje debe ser mayor a cero y no puede superar el 100%.";

        if (dto.Tipo == TipoPromocion.PrecioFijo && dto.Valor <= 0)
            return "El precio promocional debe ser mayor a cero.";

        var productosActivos = await context.Productos.CountAsync(p =>
            productoIds.Contains(p.Id) && p.EstadoRegistro == EstadoRegistro.activo);
        if (productosActivos != productoIds.Count)
            return "Uno o más productos seleccionados ya no están activos.";

        return null;
    }

    private static Promocion CrearEntidad(PromocionDTO dto) => new()
    {
        Nombre = dto.Nombre.Trim(),
        Descripcion = Normalizar(dto.Descripcion),
        Tipo = dto.Tipo,
        Valor = dto.Valor,
        FechaInicio = AUtc(dto.FechaInicio),
        FechaFin = AUtc(dto.FechaFin),
        Habilitada = dto.Habilitada,
        SoloWeb = dto.SoloWeb,
        Acumulable = dto.Acumulable
    };

    private static string? Normalizar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    private static DateTime AUtc(DateTime fecha) => DateTime.SpecifyKind(fecha, DateTimeKind.Utc);
}
