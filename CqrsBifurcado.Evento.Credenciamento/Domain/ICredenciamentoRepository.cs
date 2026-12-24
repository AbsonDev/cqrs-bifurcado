namespace CqrsBifurcado.Evento.Credenciamento.Domain;

public interface ICredenciamentoRepository
{
    Task<Credenciamento?> GetAsync(Guid eventoId, CancellationToken cancellationToken = default);
    Task SaveAsync(Credenciamento credenciamento, CancellationToken cancellationToken = default);
}
