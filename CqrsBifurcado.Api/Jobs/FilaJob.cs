using CqrsBifurcado.Application.Commands;
using MediatR;

namespace CqrsBifurcado.Api.Jobs;

/// <summary>Job de varredura: timeout de chamada + SLA (Q1(b) grillado: HostedService, sem Hangfire).</summary>
public sealed class FilaJob(IServiceScopeFactory factory, ILogger<FilaJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var tenants = new[] { "default", "acme" };
            foreach (var tenant in tenants)
            {
                try
                {
                    using var scope = factory.CreateScope();
                    var tc = scope.ServiceProvider.GetRequiredService<TenantContext>();
                    tc.TenantId = tenant;
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new VerificarFilaCommand(), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Varredura da fila falhou no tenant " + tenant);
                }
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
