namespace CqrsBifurcado.Domain;

public interface IServicoRepository
{
    Task<Servico?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Servico servico, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Servico>> ListarDoTenant(Guid? unidadeId, CancellationToken cancellationToken = default);
}
