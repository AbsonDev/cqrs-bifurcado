namespace CqrsBifurcado.Banco.Domain;

public interface ISenhaBancoRepository
{
    Task<SenhaBanco?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(SenhaBanco senha, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SenhaBanco>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SenhaBanco>> SenhasEmStatus(SenhaBancoStatus status, CancellationToken cancellationToken = default);
}
