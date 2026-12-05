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
        if (status == "processed" && tx.Venta.Estado != EstadosVenta.Completada)
        {
            if (!decimal.TryParse(order["total_paid_amount"]?.ToString(), CultureInfo.InvariantCulture, out var paid) || paid != tx.Monto) return false;
            var paymentMethod = order["transactions"]?["payments"]?.AsArray().FirstOrDefault()?["payment_method"]?["type"]?.ToString();
            tx.MetodoPago = paymentMethod;
            var tipo = paymentMethod switch { "credit_card" => "Crédito", "debit_card" => "Débito", _ => "Mercado Pago" };
            var pago = await db.Pagos.FirstOrDefaultAsync(p => p.Tipo == tipo);
            if (pago is null) { pago = new Pago { Tipo = tipo, EstadoRegistro = EstadoRegistro.activo }; db.Pagos.Add(pago); await db.SaveChangesAsync(); }
            if (!tx.Venta.PagosVenta.Any()) tx.Venta.PagosVenta.Add(new PagoVenta { PagoId = pago.Id, Monto = tx.Monto, EstadoRegistro = EstadoRegistro.activo });
            tx.Venta.Estado = EstadosVenta.Completada;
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

    private string PublicBaseUrl() => configuration["PublicBaseUrl"]?.TrimEnd('/') ?? "https://tiendaropa-4oax.onrender.com";
}
