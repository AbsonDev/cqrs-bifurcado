using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record CancelarAgendamentoCommand(Guid AgendamentoId) : IRequest<CancelarAgendamentoResult>;

public sealed record CancelarAgendamentoResult(Guid AgendamentoId);

public sealed class CancelarAgendamentoHandler(IAgendamentoRepository agenda)
    : IRequestHandler<CancelarAgendamentoCommand, CancelarAgendamentoResult>
{
    public async Task<CancelarAgendamentoResult> Handle(CancelarAgendamentoCommand command, CancellationToken ct = default)
    {
        var agendamento = await agenda.GetAsync(command.AgendamentoId, ct)
            ?? throw new InvalidOperationException("Agendamento não encontrado.");

        agendamento.Cancelar(DateTime.UtcNow);
        await agenda.SaveAsync(agendamento, ct);

        return new CancelarAgendamentoResult(agendamento.Id);
    }
}
