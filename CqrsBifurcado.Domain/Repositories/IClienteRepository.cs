namespace CqrsBifurcado.Domain;

public interface IClienteRepository
{
    Task<Cliente?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Cliente cliente, CancellationToken cancellationToken = default);
}
