using CqrsBifurcado.Banco.Application.Commands;
using MediatR;

namespace CqrsBifurcado.Api.Jobs;

public sealed class BancoSlaJob(IServiceScopeFactory factory, ILogger<BancoSlaJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = factory.CreateScope();
                var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                await mediator.Send(new VerificarFilaBancoCommand(), stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Varredura SLA do banco falhou");
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }
}
