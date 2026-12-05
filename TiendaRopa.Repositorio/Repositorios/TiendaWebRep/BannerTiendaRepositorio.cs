using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;
using TiendaRopa.BD.Datos.Entity;
using TiendaRopa.Shared.DTO.TiendaWeb;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Repositorio.Repositorios.TiendaWebRep;

public class BannerTiendaRepositorio : IBannerTiendaRepositorio
{
    private readonly AppDbContext context;

    public BannerTiendaRepositorio(AppDbContext context) => this.context = context;

    public Task<List<BannerTiendaDTO>> ListarAsync() => context.BannersTienda
        .AsNoTracking()
        .Where(b => b.EstadoRegistro != EstadoRegistro.eliminado)
        .OrderBy(b => b.Orden)
        .ThenBy(b => b.Id)
        .Select(b => new BannerTiendaDTO
        {
            Id = b.Id,
            Titulo = b.Titulo,
            Texto = b.Texto,
            UrlImagen = b.UrlImagen,
            UrlDestino = b.UrlDestino,
            Orden = b.Orden,
            FechaInicio = b.FechaInicio,
            FechaFin = b.FechaFin,
            Habilitado = b.Habilitado,
            ProductoId = b.ProductoId,
            ProductoNombre = b.Producto != null ? b.Producto.NombreProducto : null,
            PromocionId = b.PromocionId,
            PromocionNombre = b.Promocion != null ? b.Promocion.Nombre : null
        })
        .ToListAsync();

    public async Task<ResultadoConfiguracionTienda> CrearAsync(BannerTiendaDTO dto)
    {
        var error = await ValidarAsync(dto);
        if (error != null) return ResultadoConfiguracionTienda.Falla(error);

        var banner = CrearEntidad(dto);
        banner.EstadoRegistro = EstadoRegistro.activo;
        context.BannersTienda.Add(banner);
        await context.SaveChangesAsync();
        return ResultadoConfiguracionTienda.Ok(banner.Id);
    }

    public async Task<ResultadoConfiguracionTienda> ActualizarAsync(int id, BannerTiendaDTO dto)
    {
        var banner = await context.BannersTienda.FirstOrDefaultAsync(b =>
            b.Id == id && b.EstadoRegistro != EstadoRegistro.eliminado);
        if (banner == null) return ResultadoConfiguracionTienda.Falla("No se encontró el banner.");

        var error = await ValidarAsync(dto);
        if (error != null) return ResultadoConfiguracionTienda.Falla(error);

        banner.Titulo = dto.Titulo.Trim();
        banner.Texto = Normalizar(dto.Texto);
        banner.UrlImagen = dto.UrlImagen.Trim();
        banner.UrlDestino = Normalizar(dto.UrlDestino);
        banner.Orden = dto.Orden;
        banner.FechaInicio = AUtc(dto.FechaInicio);
        banner.FechaFin = AUtc(dto.FechaFin);
        banner.Habilitado = dto.Habilitado;
        banner.ProductoId = dto.ProductoId;
        banner.PromocionId = dto.PromocionId;

        await context.SaveChangesAsync();
        return ResultadoConfiguracionTienda.Ok(id);
    }

    public async Task<ResultadoConfiguracionTienda> EliminarAsync(int id)
    {
        var banner = await context.BannersTienda.FirstOrDefaultAsync(b =>
            b.Id == id && b.EstadoRegistro != EstadoRegistro.eliminado);
        if (banner == null) return ResultadoConfiguracionTienda.Falla("No se encontró el banner.");

        banner.EstadoRegistro = EstadoRegistro.eliminado;
        banner.Habilitado = false;
        banner.Observacion = $"Banner eliminado el {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC.";
        await context.SaveChangesAsync();
        return ResultadoConfiguracionTienda.Ok(id);
    }

    private async Task<string?> ValidarAsync(BannerTiendaDTO dto)
    {
        if (dto.ProductoId.HasValue && dto.PromocionId.HasValue)
            return "El banner puede vincularse a un producto o a una promoción, pero no a ambos.";

        if (dto.FechaInicio.HasValue && dto.FechaFin.HasValue
            && dto.FechaInicio.Value >= dto.FechaFin.Value)
            return "La fecha de fin debe ser posterior a la fecha de inicio.";

        if (dto.ProductoId.HasValue && !await context.Productos.AnyAsync(p =>
            p.Id == dto.ProductoId && p.EstadoRegistro == EstadoRegistro.activo))
            return "El producto seleccionado no está activo.";

        if (dto.PromocionId.HasValue && !await context.Promociones.AnyAsync(p =>
            p.Id == dto.PromocionId && p.EstadoRegistro == EstadoRegistro.activo))
            return "La promoción seleccionada no está disponible.";

        return null;
    }

    private static BannerTienda CrearEntidad(BannerTiendaDTO dto) => new()
    {
        Titulo = dto.Titulo.Trim(),
        Texto = Normalizar(dto.Texto),
        UrlImagen = dto.UrlImagen.Trim(),
        UrlDestino = Normalizar(dto.UrlDestino),
        Orden = dto.Orden,
        FechaInicio = AUtc(dto.FechaInicio),
        FechaFin = AUtc(dto.FechaFin),
        Habilitado = dto.Habilitado,
        ProductoId = dto.ProductoId,
        PromocionId = dto.PromocionId
    };

    private static string? Normalizar(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    private static DateTime? AUtc(DateTime? fecha) => fecha.HasValue
        ? DateTime.SpecifyKind(fecha.Value, DateTimeKind.Utc)
        : null;
}
