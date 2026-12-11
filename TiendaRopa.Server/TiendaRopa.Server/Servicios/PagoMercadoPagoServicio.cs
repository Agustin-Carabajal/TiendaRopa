using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;
using TiendaRopa.BD.Datos.Entity;
using TiendaRopa.Shared.DTO.TiendaWeb;
using TiendaRopa.Shared.ENUM;

namespace TiendaRopa.Server.Servicios;

public sealed class PagoMercadoPagoServicio(
    AppDbContext db, IHttpClientFactory clients, IConfiguration configuration, ILogger<PagoMercadoPagoServicio> logger)
{
    private const string Proveedor = "Mercado Pago";

    public async Task<InicioPagoMercadoPagoDTO> IniciarAsync(string? usuarioId, int ventaId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId)) return new() { Mensaje = "Iniciá sesión para pagar." , RequiereInicioSesion = true };
        var token = configuration["MercadoPago:AccessToken"];
        if (string.IsNullOrWhiteSpace(token)) return new() { Mensaje = "Falta configurar MercadoPago:AccessToken en el servidor." };

        var venta = await db.Ventas.Include(v => v.Cliente).Include(v => v.Envio)
            .Include(v => v.DetallesVenta).ThenInclude(d => d.Variante).ThenInclude(v => v!.ProductoColor).ThenInclude(pc => pc!.Producto)
            .FirstOrDefaultAsync(v => v.Id == ventaId && v.Cliente.ApplicationUserId == usuarioId);
        if (venta is null || venta.CanalDeVenta != CanalVenta.Web) return new() { Mensaje = "No encontramos ese pedido." };
        if (venta.Estado != EstadosVenta.PendienteDePago) return new() { Mensaje = "Este pedido no está pendiente de pago." };
        if (venta.FechaHora <= DateTime.UtcNow - TiempoExpiracion()) return new() { Mensaje = "El plazo para pagar este pedido venció. Volvé al carrito para realizar una nueva compra." };

        var transaccion = await db.TransaccionesPago.Where(t => t.VentaId == ventaId && t.Proveedor == Proveedor)
            .OrderByDescending(t => t.FechaCreacion).FirstOrDefaultAsync();
        if (transaccion?.IdentificadorExterno is not null)
        {
            var existente = await ConsultarOrdenRemota(token, transaccion.IdentificadorExterno);
            var url = existente?["checkout_url"]?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(url)) return new() { Exito = true, CheckoutUrl = url, Mensaje = "Continuá el pago en Mercado Pago." };
        }

        if (transaccion is null || transaccion.IdentificadorExterno is not null)
        {
            transaccion = new TransaccionPago
            {
                Proveedor = Proveedor, Estado = "iniciando", ClaveIdempotencia = Guid.NewGuid().ToString(),
                Monto = venta.Monto + (venta.Envio?.CostoEnvio ?? 0m), VentaId = venta.Id, FechaCreacion = DateTime.UtcNow
            };
            db.TransaccionesPago.Add(transaccion);
            await db.SaveChangesAsync();
        }

        // La venta pudo expirar mientras se preparaba el intento de pago.
        if (!await db.Ventas.AsNoTracking().AnyAsync(v => v.Id == ventaId && v.Estado == EstadosVenta.PendienteDePago))
            return new() { Mensaje = "El plazo para pagar este pedido venció. Volvé al carrito para realizar una nueva compra." };

        var client = clients.CreateClient("MercadoPago");
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/orders");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Idempotency-Key", transaccion.ClaveIdempotencia);
        var amount = transaccion.Monto.ToString("0.00", CultureInfo.InvariantCulture);
        request.Content = JsonContent.Create(new
        {
            type = "online", processing_mode = "manual", capture_mode = "automatic",
            total_amount = amount, external_reference = venta.Id.ToString(CultureInfo.InvariantCulture),
            description = $"Compra web #{venta.Id}",
            items = venta.DetallesVenta.Select(d => new {
                title = d.Variante?.ProductoColor?.Producto?.NombreProducto ?? $"Producto #{d.VarianteId}",
                quantity = d.CantidadProducto, unit_price = d.PrecioUnitario.ToString("0.00", CultureInfo.InvariantCulture)
            }),
            config = new { online = new { success_url = PublicBaseUrl() + "/carrito?ventaId=" + venta.Id + "&pago=retorno", failure_url = PublicBaseUrl() + "/carrito?ventaId=" + venta.Id + "&pago=retorno", pending_url = PublicBaseUrl() + "/carrito?ventaId=" + venta.Id + "&pago=retorno", auto_return = "approved" } }
        });
        try
        {
            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Mercado Pago rechazó crear una orden: {StatusCode}", response.StatusCode);
                return new() { Mensaje = "Mercado Pago no pudo iniciar el pago. Volvé a intentarlo." };
            }
            var order = JsonNode.Parse(body);
            transaccion.IdentificadorExterno = order?["id"]?.ToString();
            transaccion.Estado = order?["status"]?.ToString() ?? "created";
            transaccion.FechaActualizacion = DateTime.UtcNow;
            await db.SaveChangesAsync();
            var checkout = order?["checkout_url"]?.ToString();
            if (string.IsNullOrWhiteSpace(checkout)) return new() { Mensaje = "Mercado Pago no devolvió la dirección de pago." };
            return new() { Exito = true, CheckoutUrl = checkout, Mensaje = "Continuá el pago en Mercado Pago." };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo conectar con Mercado Pago al crear la orden.");
            return new() { Mensaje = "No pudimos conectar con Mercado Pago. Volvé a intentar." };
        }
    }

    public async Task<EstadoPagoWebDTO?> ConsultarAsync(string? usuarioId, int ventaId)
    {
        if (string.IsNullOrWhiteSpace(usuarioId)) return null;
        var venta = await db.Ventas.Include(v => v.Cliente)
            .FirstOrDefaultAsync(v => v.Id == ventaId && v.Cliente.ApplicationUserId == usuarioId);
        if (venta is null) return null;
        var pago = await db.TransaccionesPago.Where(t => t.VentaId == ventaId && t.Proveedor == Proveedor)
            .OrderByDescending(t => t.FechaCreacion).Select(t => t.Estado).FirstOrDefaultAsync();
        return new() { VentaId = ventaId, EstadoVenta = venta.Estado, EstadoPago = pago ?? "sin iniciar", Monto = venta.Monto };
    }

    public bool FirmaValida(string orderId, string? firma, string? requestId)
    {
        var secret = configuration["MercadoPago:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(firma) || string.IsNullOrWhiteSpace(requestId)) return false;
        var parts = firma.Split(',').Select(p => p.Split('=', 2)).Where(p => p.Length == 2)
            .ToDictionary(p => p[0].Trim(), p => p[1].Trim(), StringComparer.OrdinalIgnoreCase);
        if (!parts.TryGetValue("ts", out var ts) || !parts.TryGetValue("v1", out var provided)) return false;
        var manifest = $"id:{orderId};request-id:{requestId};ts:{ts};";
        var expected = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(manifest)));
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided.ToLowerInvariant()));
    }

    public async Task<bool> ProcesarNotificacionAsync(string orderId)
    {
        var token = configuration["MercadoPago:AccessToken"];
        if (string.IsNullOrWhiteSpace(token)) return false;
        var order = await ConsultarOrdenRemota(token, orderId);
        if (order is null) return false;
        var tx = await db.TransaccionesPago.Include(t => t.Venta).ThenInclude(v => v.PagosVenta)
            .FirstOrDefaultAsync(t => t.Proveedor == Proveedor && t.IdentificadorExterno == orderId);
        if (tx is null) return true;
        if (order["external_reference"]?.ToString() != tx.VentaId.ToString(CultureInfo.InvariantCulture)) return false;
        if (!decimal.TryParse(order["total_amount"]?.ToString(), CultureInfo.InvariantCulture, out var total) || total != tx.Monto) return false;

        var status = order["status"]?.ToString() ?? "unknown";
        if (!string.Equals(order["currency"]?.ToString(), "ARS", StringComparison.OrdinalIgnoreCase)) return false;
        tx.Estado = status;
        tx.FechaActualizacion = DateTime.UtcNow;
        if (status == "processed")
        {
            if (!decimal.TryParse(order["total_paid_amount"]?.ToString(), CultureInfo.InvariantCulture, out var paid) || paid != tx.Monto) return false;
            await using var pagoDbTransaction = await db.Database.BeginTransactionAsync();
            var transition = await db.Ventas.Where(v => v.Id == tx.VentaId && v.Estado == EstadosVenta.PendienteDePago)
                .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.Estado, EstadosVenta.Completada));
            if (transition == 1)
            {
                var paymentMethod = order["transactions"]?["payments"]?.AsArray().FirstOrDefault()?["payment_method"]?["type"]?.ToString();
                tx.MetodoPago = paymentMethod;
                var tipo = paymentMethod switch { "credit_card" => "Crédito", "debit_card" => "Débito", _ => "Mercado Pago" };
                var pago = await db.Pagos.FirstOrDefaultAsync(p => p.Tipo == tipo);
                if (pago is null) { pago = new Pago { Tipo = tipo, EstadoRegistro = EstadoRegistro.activo }; db.Pagos.Add(pago); await db.SaveChangesAsync(); }
                tx.Venta.Estado = EstadosVenta.Completada;
                if (!tx.Venta.PagosVenta.Any()) tx.Venta.PagosVenta.Add(new PagoVenta { PagoId = pago.Id, Monto = tx.Monto, EstadoRegistro = EstadoRegistro.activo });
            }
            else
            {
                var estadoActual = await db.Ventas.AsNoTracking().Where(v => v.Id == tx.VentaId).Select(v => v.Estado).FirstOrDefaultAsync();
                if (estadoActual == EstadosVenta.Incompleta)
                    logger.LogCritical("Mercado Pago confirmó la orden {OrderId} cuando la venta {VentaId} ya estaba expirada. Revisar pago y reembolso.", orderId, tx.VentaId);
                tx.Venta.Estado = estadoActual ?? tx.Venta.Estado;
            }
            await db.SaveChangesAsync();
            await pagoDbTransaction.CommitAsync();
            return true;
        }
        await db.SaveChangesAsync();
        return true;
    }

    private async Task<JsonNode?> ConsultarOrdenRemota(string token, string id)
    {
        var client = clients.CreateClient("MercadoPago");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"v1/orders/{Uri.EscapeDataString(id)}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request);
        return response.IsSuccessStatusCode ? JsonNode.Parse(await response.Content.ReadAsStringAsync()) : null;
    }

    public async Task ExpirarPendientesAsync(CancellationToken cancellationToken)
    {
        var vencimiento = DateTime.UtcNow - TiempoExpiracion();
        var ventasVencidas = await db.Ventas.AsNoTracking()
            .Where(v => v.CanalDeVenta == CanalVenta.Web && v.Estado == EstadosVenta.PendienteDePago && v.FechaHora <= vencimiento)
            .Select(v => v.Id).ToListAsync(cancellationToken);

        foreach (var ventaId in ventasVencidas)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var tx = await db.TransaccionesPago.AsNoTracking()
                    .Where(t => t.VentaId == ventaId && t.Proveedor == Proveedor)
                    .OrderByDescending(t => t.FechaCreacion).FirstOrDefaultAsync(cancellationToken);
                var estadoRemoto = "";

                if (tx is not null)
                {
                    // No se libera stock mientras una creación de orden tenga resultado incierto.
                    if (string.IsNullOrWhiteSpace(tx.IdentificadorExterno)) continue;
                    var token = configuration["MercadoPago:AccessToken"];
                    if (string.IsNullOrWhiteSpace(token)) continue;
                    var order = await ConsultarOrdenRemota(token, tx.IdentificadorExterno);
                    if (order is null
                        || order["external_reference"]?.ToString() != ventaId.ToString(CultureInfo.InvariantCulture)
                        || !decimal.TryParse(order["total_amount"]?.ToString(), CultureInfo.InvariantCulture, out var total)
                        || total != tx.Monto
                        || !string.Equals(order["currency"]?.ToString(), "ARS", StringComparison.OrdinalIgnoreCase)) continue;

                    estadoRemoto = order["status"]?.ToString() ?? "unknown";
                    if (estadoRemoto == "processed")
                    {
                        await ProcesarNotificacionAsync(tx.IdentificadorExterno);
                        continue;
                    }
                    if (estadoRemoto is "created" or "action_required")
                    {
                        var cancelada = await CancelarOrdenRemota(token, tx.IdentificadorExterno);
                        estadoRemoto = cancelada?["status"]?.ToString() ?? "";
                    }
                    if (estadoRemoto is not ("canceled" or "cancelled" or "failed" or "expired" or "rejected")) continue;
                }

                await using var dbTransaction = await db.Database.BeginTransactionAsync(cancellationToken);
                // Evita expirar si el checkout se inició después de la primera lectura de candidatos.
                var intentoNuevo = await db.TransaccionesPago.AsNoTracking()
                    .AnyAsync(t => t.VentaId == ventaId && t.Proveedor == Proveedor, cancellationToken);
                if (tx is null && intentoNuevo)
                {
                    await dbTransaction.RollbackAsync(cancellationToken);
                    continue;
                }
                var cambioEstado = await db.Ventas
                    .Where(v => v.Id == ventaId && v.CanalDeVenta == CanalVenta.Web
                        && v.Estado == EstadosVenta.PendienteDePago && v.FechaHora <= vencimiento)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.Estado, EstadosVenta.Incompleta), cancellationToken);
                if (cambioEstado == 0)
                {
                    await dbTransaction.RollbackAsync(cancellationToken);
                    continue;
                }

                var detalles = await db.DetallesVenta.AsNoTracking()
                    .Where(d => d.VentaId == ventaId).Select(d => new { d.VarianteId, d.CantidadProducto })
                    .ToListAsync(cancellationToken);
                foreach (var detalle in detalles)
                {
                    var varianteActualizada = await db.Variantes.Where(v => v.Id == detalle.VarianteId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(v => v.Stock, v => v.Stock + detalle.CantidadProducto), cancellationToken);
                    if (varianteActualizada != 1) throw new InvalidOperationException($"No se pudo reponer el stock de la variante {detalle.VarianteId} de la venta {ventaId}.");
                }

                if (tx is not null)
                {
                    var txLocal = await db.TransaccionesPago.FirstOrDefaultAsync(t => t.Id == tx.Id, cancellationToken);
                    if (txLocal is not null)
                    {
                        txLocal.Estado = estadoRemoto;
                        txLocal.FechaActualizacion = DateTime.UtcNow;
                    }
                }
                await db.SaveChangesAsync(cancellationToken);
                await dbTransaction.CommitAsync(cancellationToken);
                logger.LogInformation("Venta web {VentaId} expirada; stock repuesto.", ventaId);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "No se pudo expirar la venta web {VentaId}.", ventaId);
            }
        }
    }

    private async Task<JsonNode?> CancelarOrdenRemota(string token, string id)
    {
        var client = clients.CreateClient("MercadoPago");
        using var request = new HttpRequestMessage(HttpMethod.Post, $"v1/orders/{Uri.EscapeDataString(id)}/cancel");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Idempotency-Key", Guid.NewGuid().ToString());
        using var response = await client.SendAsync(request);
        return response.IsSuccessStatusCode ? JsonNode.Parse(await response.Content.ReadAsStringAsync()) : null;
    }

    private TimeSpan TiempoExpiracion()
    {
        var minutos = configuration.GetValue<int?>("VentasWeb:MinutosParaExpirarPago");
        return TimeSpan.FromMinutes(minutos is > 0 and <= 1440 ? minutos.Value : 60);
    }

    private string PublicBaseUrl() => configuration["PublicBaseUrl"]?.TrimEnd('/') ?? "https://tiendaropa-4oax.onrender.com";
}
