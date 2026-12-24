namespace CqrsBifurcado.Domain;

public interface IEmpresaRepository
{
    Task<Empresa?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Empresa empresa, CancellationToken cancellationToken = default);
}
