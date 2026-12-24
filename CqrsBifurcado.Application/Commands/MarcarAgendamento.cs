using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record MarcarAgendamentoCommand(Guid UnidadeId, string ClienteEmail, DateTime DataHora, Guid ServicoId) : IRequest<MarcarAgendamentoResult>;

public sealed record MarcarAgendamentoResult(Guid AgendamentoId);

public sealed class MarcarAgendamentoHandler(
    IAgendamentoRepository agenda,
    ISetorRepository setores,
    IServicoRepository servicos) : IRequestHandler<MarcarAgendamentoCommand, MarcarAgendamentoResult>
{
    public const int TetoPorHorario = 5;

    public async Task<MarcarAgendamentoResult> Handle(MarcarAgendamentoCommand command, CancellationToken ct = default)
    {
        if (await setores.GetAsync(command.UnidadeId, ct) is null)
            throw new InvalidOperationException("Unidade não encontrada.");

        var servico = await servicos.GetAsync(command.ServicoId, ct)
            ?? throw new InvalidOperationException("Serviço não encontrado.");
        if (servico.UnidadeId != command.UnidadeId)
            throw new InvalidOperationException("Serviço não pertence à unidade.");

        var ativos = await agenda.ContarAtivosNoHorario(command.UnidadeId, command.DataHora, ct);
        if (ativos >= TetoPorHorario)
            throw new RegraDeNegocioException("Lotação de agendamentos no horário.");

        var agendamento = Agendamento.Marcar(command.UnidadeId, command.ClienteEmail, command.DataHora, command.ServicoId);
        await agenda.SaveAsync(agendamento, ct);

        return new MarcarAgendamentoResult(agendamento.Id);
    }
}
