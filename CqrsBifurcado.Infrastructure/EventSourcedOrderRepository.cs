using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

/// <summary>
/// Repositório event-sourced: o aggregate é reidratado pelo replay do histórico
/// e "salvar" é só anexar os fatos novos no event store.
/// </summary>
public sealed class EventSourcedOrderRepository(InMemoryEventStore store) : IOrderRepository
{
    public Task<Order?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(id);
        if (stream.Count == 0) return Task.FromResult<Order?>(null);

        var order = new Order();
        order.Rehydrate(stream);
        return Task.FromResult<Order?>(order);
    }

    public async Task SaveAsync(Order order, CancellationToken cancellationToken = default)
    {
        await store.AppendAsync(order.Id, order.Changes.ToList(), cancellationToken);
        order.ClearChanges();
    }
}
