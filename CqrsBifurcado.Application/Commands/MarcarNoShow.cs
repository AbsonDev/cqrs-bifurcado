using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record MarcarNoShowCommand(Guid AgendamentoId) : IRequest<MarcarNoShowResult>;

public sealed record MarcarNoShowResult(Guid AgendamentoId);

public sealed class MarcarNoShowHandler(IAgendamentoRepository agenda, IClock relogio)
    : IRequestHandler<MarcarNoShowCommand, MarcarNoShowResult>
{
    public async Task<MarcarNoShowResult> Handle(MarcarNoShowCommand command, CancellationToken ct = default)
    {
        var agendamento = await agenda.GetAsync(command.AgendamentoId, ct)
            ?? throw new InvalidOperationException("Agendamento não encontrado.");

        agendamento.MarcarNoShow(relogio.Agora());
        await agenda.SaveAsync(agendamento, ct);

        return new MarcarNoShowResult(agendamento.Id);
    }
}
