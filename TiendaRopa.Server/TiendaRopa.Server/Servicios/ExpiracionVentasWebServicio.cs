namespace TiendaRopa.Server.Servicios;

public sealed class ExpiracionVentasWebServicio(
    IServiceScopeFactory scopeFactory,
    ILogger<ExpiracionVentasWebServicio> logger) : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var pagos = scope.ServiceProvider.GetRequiredService<PagoMercadoPagoServicio>();
                await pagos.ExpirarPendientesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falló el ciclo de expiración de pedidos web pendientes.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
