namespace CqrsBifurcado.Domain;

public interface ISenhaRepository
{
    Task<Senha?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Senha senha, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Senha>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Senha>> SenhasEmStatus(SenhaStatus status, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Senha>> SenhasPorGuiche(Guid guicheId, CancellationToken cancellationToken = default);
}

public interface ISetorRepository
{
    Task<Setor?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Setor setor, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Setor>> TodosAsync(CancellationToken cancellationToken = default);
}
