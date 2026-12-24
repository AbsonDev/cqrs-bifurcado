namespace CqrsBifurcado.Banco.Domain;

public interface ISetorBancoRepository
{
    Task<SetorBanco?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(SetorBanco setor, CancellationToken cancellationToken = default);
}
