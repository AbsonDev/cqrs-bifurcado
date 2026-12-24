namespace CqrsBifurcado.Domain;

/// <summary>
/// Repositório do aggregate Pedido: intenção de domínio, não DAO genérico.
/// A implementação (memória, EF, SQL...) mora na Infrastructure.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(Order order, CancellationToken cancellationToken = default);
}
