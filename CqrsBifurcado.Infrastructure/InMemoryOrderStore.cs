using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

/// <summary>Implementação do repositório (lado da escrita) em memória.</summary>
public sealed class InMemoryOrderStore : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _orders = new();

    public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(_orders.TryGetValue(id, out var order) ? order : null);

    public Task SaveAsync(Order order, CancellationToken cancellationToken = default)
    {
        _orders[order.Id] = order; // upsert
        return Task.CompletedTask;
    }
}
