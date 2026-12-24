using CqrsBifurcado.Application.Commands;
using MediatR;

namespace CqrsBifurcado.Api.Jobs;

/// <summary>Job de varredura: no-show de agendamentos Marcado além da janela de grace (padrão FilaJob: HostedService, sem Hangfire).</summary>
public sealed class FilaAgendaJob(IServiceScopeFactory factory, ILogger<FilaAgendaJob> logger) : BackgroundService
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
                    await mediator.Send(new VerificarNoShowCommand(), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Varredura de no-show falhou no tenant " + tenant);
                }
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
