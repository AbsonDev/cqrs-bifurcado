using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Domain;

public interface IAgendamentoRepository
{
    Task<Agendamento?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Agendamento agendamento, CancellationToken cancellationToken = default);
    Task<int> ContarAtivosNoHorario(Guid unidadeId, DateTime hora, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Agendamento>> AgendamentosDevidos(Guid unidadeId, DateTime agora, TimeSpan janela, CancellationToken cancellationToken = default);
}
