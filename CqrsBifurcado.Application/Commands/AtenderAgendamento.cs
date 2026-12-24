using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record AtenderAgendamentoCommand(Guid AgendamentoId) : IRequest<AtenderAgendamentoResult>;

public sealed record AtenderAgendamentoResult(Guid AgendamentoId);

public sealed class AtenderAgendamentoHandler(IAgendamentoRepository agenda, IServicoRepository servicos, IClock relogio)
    : IRequestHandler<AtenderAgendamentoCommand, AtenderAgendamentoResult>
{
    public async Task<AtenderAgendamentoResult> Handle(AtenderAgendamentoCommand command, CancellationToken ct = default)
    {
        var agendamento = await agenda.GetAsync(command.AgendamentoId, ct)
            ?? throw new InvalidOperationException("Agendamento não encontrado.");

        var servico = await servicos.GetAsync(agendamento.ServicoId, ct);
        var servicoAtivo = servico is not null && servico.Ativo;

        agendamento.Atender(relogio.Agora(), servicoAtivo);
        await agenda.SaveAsync(agendamento, ct);

        return new AtenderAgendamentoResult(agendamento.Id);
    }
}
