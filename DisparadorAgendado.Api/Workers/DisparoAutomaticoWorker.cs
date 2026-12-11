using DisparadorAgendado.Api.Services;

namespace DisparadorAgendado.Api.Workers;

public sealed class DisparoAutomaticoWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuracao,
    ILogger<DisparoAutomaticoWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervaloSegundos = ConfiguracaoDisparo.ResolverIntervaloVerificacaoSegundos(configuracao);
        using var temporizador = new PeriodicTimer(TimeSpan.FromSeconds(intervaloSegundos));

        try
        {
            while (await temporizador.WaitForNextTickAsync(stoppingToken))
            {
                await ExecutarCicloAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task ExecutarCicloAsync(CancellationToken ct)
    {
        try
        {
            using var escopo = scopeFactory.CreateScope();
            var disparoService = escopo.ServiceProvider.GetRequiredService<IDisparoService>();
            await disparoService.DispararTodosAtivosAsync(somenteVencidos: true, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Erro ao executar ciclo automático de disparos.");
        }
    }
}
