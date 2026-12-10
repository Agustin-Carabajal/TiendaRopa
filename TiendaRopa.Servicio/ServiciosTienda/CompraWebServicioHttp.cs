using System.Net;
using System.Net.Http.Json;
using TiendaRopa.Shared.DTO.TiendaWeb;

namespace TiendaRopa.Servicio.ServiciosTienda;

public sealed class CompraWebServicioHttp(HttpClient http) : ICompraWebServicio
{
    public async Task<InicioPagoMercadoPagoDTO> IniciarPagoAsync(int ventaId)
    {
        using var response = await http.PostAsync($"api/tienda/ventas/{ventaId}/pago-mercadopago", null);
        return await response.Content.ReadFromJsonAsync<InicioPagoMercadoPagoDTO>()
            ?? new InicioPagoMercadoPagoDTO { Mensaje = "No pudimos iniciar el pago." };
    }

    public async Task<EstadoPagoWebDTO?> ConsultarPagoAsync(int ventaId)
    {
        using var response = await http.GetAsync($"api/tienda/ventas/{ventaId}/pago-estado");
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<EstadoPagoWebDTO>() : null;
    }

    public async Task<ResultadoCompraWebDTO> CrearAsync(CompraWebCrearDTO request)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/tienda/ventas", request);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return new ResultadoCompraWebDTO
                {
                    CodigoHttp = (int)response.StatusCode,
                    RequiereInicioSesion = true,
                    Mensaje = "Para confirmar el pedido, iniciá sesión o creá tu cuenta."
                };
            var resultado = await response.Content.ReadFromJsonAsync<ResultadoCompraWebDTO>();
            if (resultado != null)
            {
                resultado.CodigoHttp = (int)response.StatusCode;
                if (!resultado.Exito && string.IsNullOrWhiteSpace(resultado.Mensaje))
                    resultado.Mensaje = "No pudimos validar los datos del pedido. Revisalos e intentá nuevamente.";
                return resultado;
            }
            return new ResultadoCompraWebDTO
            {
                CodigoHttp = (int)response.StatusCode,
                RequiereInicioSesion = response.StatusCode == HttpStatusCode.Unauthorized,
                Mensaje = response.StatusCode == HttpStatusCode.Unauthorized
                    ? "Para confirmar el pedido, primero iniciá sesión o creá tu cuenta."
                    : "No pudimos registrar el pedido. Volvé a intentar."
            };
        }
        catch
        {
            return new ResultadoCompraWebDTO { CodigoHttp = 503, Mensaje = "No pudimos conectar con la tienda. Revisá tu conexión y volvé a intentar." };
        }
    }
}
