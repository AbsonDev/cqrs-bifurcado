using CqrsBifurcado.Api.Domain;

namespace CqrsBifurcado.Api.Persistence;

/// <summary>
/// Banco da ESCRITA (simulado em memória): entidades normalizadas.
/// </summary>
public sealed class InMemoryOrderStore
{
    private readonly Dictionary<Guid, Order> _orders = new();

    public void Add(Order order) => _orders[order.Id] = order;

    public Order? Get(Guid id) => _orders.TryGetValue(id, out var order) ? order : null;

    public IReadOnlyCollection<Order> All() => _orders.Values.ToList();
}
