using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

/// <summary>
/// Varredura periódica do job: no-show de agendamentos Marcado além da janela de grace.
/// O aggregate decide as regras (invariantes no domínio), o job só coordena.
/// </summary>
public sealed record VerificarNoShowCommand() : IRequest<Unit>;

public sealed class VerificarNoShowHandler(
    IAgendamentoRepository agenda,
    ITenantPolicyResolver policies,
    IClock relogio) : IRequestHandler<VerificarNoShowCommand, Unit>
{
    public async Task<Unit> Handle(VerificarNoShowCommand command, CancellationToken ct = default)
    {
        var graceMinutos = policies.ParaTenant().NoShowGraceMinutos;
        var agora = relogio.Agora();

        var devidos = await agenda.DevidosPassados(agora, TimeSpan.FromMinutes(graceMinutos), ct);
        foreach (var agendamento in devidos)
        {
            agendamento.MarcarNoShow(agora);
            if (agendamento.Changes.Count > 0)
                await agenda.SaveAsync(agendamento, ct);
        }

        return Unit.Value;
    }
}
