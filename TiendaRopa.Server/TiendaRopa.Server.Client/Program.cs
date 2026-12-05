using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TiendaRopa.Servicio.ServiciosHttp;
using TiendaRopa.Servicio.ServiciosTienda;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthenticationStateDeserialization();

builder.Services.AddScoped(sp =>
    new HttpClient { BaseAddress = new Uri(builder.Configuration["UrlApi"]
                    ?? builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<IHttpServicio, HttpServicio>();
builder.Services.AddScoped<IConfiguracionTiendaServicio, ConfiguracionTiendaHttpServicio>();
builder.Services.AddScoped<CarritoMemoriaServicio>();
builder.Services.AddScoped<ICompraWebServicio, CompraWebServicioHttp>();

await builder.Build().RunAsync();
