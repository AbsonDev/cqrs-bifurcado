using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record MarcarAgendamentoCommand(Guid UnidadeId, Guid ClienteId, DateTime DataHora, Guid ServicoId) : IRequest<MarcarAgendamentoResult>;

public sealed record MarcarAgendamentoResult(Guid AgendamentoId);

public sealed class MarcarAgendamentoHandler(
    IAgendamentoRepository agenda,
    IClienteRepository clientes,
    ISetorRepository setores,
    IServicoRepository servicos,
    ITenantPolicyResolver policies,
    IClock relogio) : IRequestHandler<MarcarAgendamentoCommand, MarcarAgendamentoResult>
{
    public async Task<MarcarAgendamentoResult> Handle(MarcarAgendamentoCommand command, CancellationToken ct = default)
    {
        if (await clientes.GetAsync(command.ClienteId, ct) is null)
            throw new InvalidOperationException("Cliente não encontrado.");

        if (await setores.GetAsync(command.UnidadeId, ct) is null)
            throw new InvalidOperationException("Unidade não encontrada.");

        var servico = await servicos.GetAsync(command.ServicoId, ct)
            ?? throw new InvalidOperationException("Serviço não encontrado.");
        if (servico.UnidadeId != command.UnidadeId)
            throw new InvalidOperationException("Serviço não pertence à unidade.");

        var teto = policies.ParaTenant().TetoAgendamentosPorHorario;
        var ativos = await agenda.ContarAtivosNoHorario(command.UnidadeId, command.DataHora, ct);
        if (ativos >= teto)
            throw new RegraDeNegocioException("Lotação de agendamentos no horário.");

        var agendamento = Agendamento.Marcar(command.UnidadeId, command.ClienteId, command.DataHora, command.ServicoId, relogio);
        await agenda.SaveAsync(agendamento, ct);

        return new MarcarAgendamentoResult(agendamento.Id);
    }
}
