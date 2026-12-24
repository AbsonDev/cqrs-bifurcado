namespace CqrsBifurcado.Domain;

public interface IAtendenteRepository
{
    Task<Atendente?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Atendente atendente, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Atendente>> ListarDoSetor(Guid setorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Atendente>> TodosAsync(CancellationToken cancellationToken = default);
}
