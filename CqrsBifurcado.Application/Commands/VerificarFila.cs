using CqrsBifurcado.Domain;
using MediatR;
using Microsoft.Extensions.Options;

namespace CqrsBifurcado.Application.Commands;

/// <summary>
/// Varredura periódica do job: timeout de chamada e SLA de espera.
/// O aggregate decide as regras (invariantes no domínio), o job só coordena.
/// </summary>
public sealed record VerificarFilaCommand() : IRequest<Unit>;

public sealed class VerificarFilaHandler(
    ISenhaRepository repository,
    ITenantPolicyResolver policies,
    IClock relogio) : IRequestHandler<VerificarFilaCommand, Unit>
{
    public async Task<Unit> Handle(VerificarFilaCommand command, CancellationToken ct = default)
    {
        var opts = policies.ParaTenant();
        var agora = relogio.Agora();

        var chamadas = await repository.SenhasEmStatus(SenhaStatus.Chamada, ct);
        foreach (var senha in chamadas)
        {
            senha.VerificarTimeout(agora, TimeSpan.FromSeconds(opts.TimeoutChamadaSegundos), opts.CiclosMaximosRechamadas);
            if (senha.Changes.Count > 0)
                await repository.SaveAsync(senha, ct);
        }

        var naFila = await repository.SenhasEmStatus(SenhaStatus.NaFila, ct);
        foreach (var senha in naFila)
        {
            var sla = opts.SlaPorCategoria.TryGetValue(senha.Prioridade.ToString(), out var teto)
                ? teto
                : 900;

            senha.VerificarSla(agora, TimeSpan.FromSeconds(sla));
            if (senha.Changes.Count > 0)
                await repository.SaveAsync(senha, ct);
        }

        return Unit.Value;
    }
}
