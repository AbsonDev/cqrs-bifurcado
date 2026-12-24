using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record CancelarAgendamentoCommand(Guid AgendamentoId) : IRequest<CancelarAgendamentoResult>;

public sealed record CancelarAgendamentoResult(Guid AgendamentoId);

public sealed class CancelarAgendamentoHandler(IAgendamentoRepository agenda, IServicoRepository servicos, IClock relogio, ITenantPolicyResolver policies)
    : IRequestHandler<CancelarAgendamentoCommand, CancelarAgendamentoResult>
{
    public async Task<CancelarAgendamentoResult> Handle(CancelarAgendamentoCommand command, CancellationToken ct = default)
    {
        var agendamento = await agenda.GetAsync(command.AgendamentoId, ct)
            ?? throw new InvalidOperationException("Agendamento não encontrado.");

        var servico = await servicos.GetAsync(agendamento.ServicoId, ct);
        var servicoAtivo = servico is not null && servico.Ativo;

        var opts = policies.ParaTenant();
        agendamento.Cancelar(relogio.Agora(), servicoAtivo, opts.CancelamentoAntecedenciaMinutos);
        await agenda.SaveAsync(agendamento, ct);

        return new CancelarAgendamentoResult(agendamento.Id);
    }
}
