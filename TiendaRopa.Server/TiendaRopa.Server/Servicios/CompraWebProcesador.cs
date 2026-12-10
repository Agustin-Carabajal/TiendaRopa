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
            return Error(401, "Para confirmar el pedido, iniciÃ¡ sesiÃ³n o creÃ¡ tu cuenta.", true);
        if (request.Items is not { Count: > 0 }) return Error(400, "El carrito estÃ¡ vacÃ­o.");
        if (request.Items.GroupBy(x => x.VarianteId).Any(g => g.Count() > 1))
            return Error(400, "El carrito contiene una variante repetida.");
        if (request.RequiereEnvio && string.IsNullOrWhiteSpace(request.DireccionEnvio))
            return Error(400, "IngresÃ¡ la direcciÃ³n donde querÃ©s recibir el pedido.");
        if (request.DireccionEnvio?.Length > 200)
            return Error(400, "La direcciÃ³n no puede superar los 200 caracteres.");

        await using var transaccion = await db.Database.BeginTransactionAsync();
        var cliente = await db.Clientes.FirstOrDefaultAsync(c => c.ApplicationUserId == usuarioId);
        if (cliente is null)
        {
            // Las cuentas administradoras de Identity pueden no tener un perfil de cliente.
            // Se genera automáticamente al realizar su primera compra en la tienda.
            var cuenta = await db.Users.AsNoTracking()
                .Where(u => u.Id == usuarioId)
                .Select(u => new { u.Email, u.UserName })
                .FirstOrDefaultAsync();
            if (cuenta is null)
            {
                await transaccion.RollbackAsync();
                return Error(403, "No encontramos una cuenta asociada a esta sesión.");
            }

            var nombre = cuenta.Email ?? cuenta.UserName ?? "Cliente";
            var separador = nombre.IndexOf('@');
            if (separador > 0) nombre = nombre[..separador];
            nombre = nombre.Trim();
            if (nombre.Length > 100) nombre = nombre[..100];
            if (string.IsNullOrWhiteSpace(nombre)) nombre = "Cliente";
            cliente = new Cliente
            {
                Nombre = nombre,
                Origen = OrigenCliente.Web,
                ApplicationUserId = usuarioId,
                EstadoRegistro = EstadoRegistro.activo
            };
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();
        }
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
                return Error(400, "El artÃ­culo o la cantidad no son vÃ¡lidos.");
            }

            var producto = await catalogo.ObtenerDetallePorVarianteAsync(item.VarianteId);
            var variante = producto?.Variantes.FirstOrDefault(v => v.Id == item.VarianteId);
            if (producto == null || variante == null)
            {
                await transaccion.RollbackAsync();
                return Error(409, $"El artÃ­culo {item.VarianteId} ya no estÃ¡ disponible.");
            }

            var actualizado = await db.Variantes
                .Where(v => v.Id == item.VarianteId && v.Activo
                    && v.EstadoRegistro == EstadoRegistro.activo && v.Stock >= item.Cantidad)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(v => v.Stock, v => v.Stock - item.Cantidad));
            if (actualizado != 1)
            {
                await transaccion.RollbackAsync();
                return Error(409, $"No hay stock suficiente para {producto.Nombre}, color {variante.Color}, talle {variante.Talle}. ActualizÃ¡ el carrito.");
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
