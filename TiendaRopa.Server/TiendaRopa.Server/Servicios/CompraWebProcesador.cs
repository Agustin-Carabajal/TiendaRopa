using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;
using TiendaRopa.BD.Datos.Entity;
using TiendaRopa.Repositorio.Repositorios.TiendaWebRep;
using TiendaRopa.Shared.DTO.TiendaWeb;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Server.Servicios;

public sealed class CompraWebProcesador(AppDbContext db, ITiendaCatalogoRepositorio catalogo)
{
    public async Task<ResultadoCompraWebDTO> CrearAsync(string? usuarioId, CompraWebCrearDTO request)
    {
        if (string.IsNullOrWhiteSpace(usuarioId))
            return Error(401, "Para confirmar el pedido, iniciá sesión o creá tu cuenta.", true);
        if (request.Items is not { Count: > 0 }) return Error(400, "El carrito está vacío.");
        if (request.Items.GroupBy(x => x.VarianteId).Any(g => g.Count() > 1))
            return Error(400, "El carrito contiene una variante repetida.");
        if (request.RequiereEnvio && string.IsNullOrWhiteSpace(request.DireccionEnvio))
            return Error(400, "Ingresá la dirección donde querés recibir el pedido.");
        if (request.DireccionEnvio?.Length > 200)
            return Error(400, "La dirección no puede superar los 200 caracteres.");

        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ApplicationUserId == usuarioId);
        if (cliente == null) return Error(403, "No encontramos un perfil de cliente para esta cuenta. Iniciá sesión con tu cuenta de cliente.", true);

        await using var transaccion = await db.Database.BeginTransactionAsync();
        var venta = new Venta
        {
            FechaHora = DateTime.UtcNow,
            CanalDeVenta = CanalVenta.Web,
            Estado = EstadosVenta.PendienteDePago,
            ClienteId = cliente.Id,
            EstadoRegistro = EstadoRegistro.activo
        };

        foreach (var item in request.Items)
        {
            if (item.VarianteId <= 0 || item.Cantidad is < 1 or > 100)
            {
                await transaccion.RollbackAsync();
                return Error(400, "El artículo o la cantidad no son válidos.");
            }

            var producto = await catalogo.ObtenerDetallePorVarianteAsync(item.VarianteId);
            var variante = producto?.Variantes.FirstOrDefault(v => v.Id == item.VarianteId);
            if (producto == null || variante == null)
            {
                await transaccion.RollbackAsync();
                return Error(409, $"El artículo {item.VarianteId} ya no está disponible.");
            }

            var actualizado = await db.Variantes
                .Where(v => v.Id == item.VarianteId && v.Activo
                    && v.EstadoRegistro == EstadoRegistro.activo && v.Stock >= item.Cantidad)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(v => v.Stock, v => v.Stock - item.Cantidad));
            if (actualizado != 1)
            {
                await transaccion.RollbackAsync();
                return Error(409, $"No hay stock suficiente para {producto.Nombre}, color {variante.Color}, talle {variante.Talle}. Actualizá el carrito.");
            }

            var precioUnitario = variante.PrecioOferta ?? variante.Precio;
            var subtotal = Math.Round(precioUnitario * item.Cantidad, 2, MidpointRounding.AwayFromZero);
            venta.DetallesVenta.Add(new DetalleVenta
            {
                VarianteId = variante.Id,
                CantidadProducto = item.Cantidad,
                PrecioUnitario = precioUnitario,
                Subtotal = subtotal,
                EstadoRegistro = EstadoRegistro.activo
            });
            venta.Monto += subtotal;
        }

        if (request.RequiereEnvio)
        {
            venta.Envio = new Envio
            {
                Direccion = request.DireccionEnvio!.Trim(),
                CostoEnvio = 0m, // Se cotiza manualmente por WhatsApp; no hay tarifa configurada.
                Estado = EstadoEnvio.EnPreparacion,
                HoraInicio = null,
                HoraLlegada = null,
                EstadoRegistro = EstadoRegistro.activo
            };
        }

        db.Ventas.Add(venta);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        return new ResultadoCompraWebDTO
        {
            Exito = true,
            CodigoHttp = 200,
            Compra = new CompraWebResultadoDTO { VentaId = venta.Id, Monto = venta.Monto, Estado = venta.Estado }
        };
    }

    private static ResultadoCompraWebDTO Error(int codigo, string mensaje, bool requiereSesion = false)
        => new() { CodigoHttp = codigo, Mensaje = mensaje, RequiereInicioSesion = requiereSesion };
}
