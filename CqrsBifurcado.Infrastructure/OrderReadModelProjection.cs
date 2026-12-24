using CqrsBifurcado.Application.ReadModels;
using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

/// <summary>
/// Lado da LEITURA: projeção denormalizada inscrita nos fatos do event store.
/// Mesma instância serve queries (IOrderReadModel) e recebe eventos (IEventSubscriber).
/// </summary>
public sealed class OrderReadModelProjection : IOrderReadModel, IEventSubscriber
{
    private readonly Dictionary<Guid, OrderRow> _rows = new();
    private readonly Dictionary<Guid, OrderDetailRow> _details = new();

    public Task OnEventAsync(IDomainEvent e, CancellationToken ct = default)
    {
        switch (e)
        {
            case OrderCreatedEvent c:
                var row = new OrderRow(c.OrderId, c.Customer, c.Total, c.Status.ToString(), c.Items.Count, c.CreatedAt);
                _rows[c.OrderId] = row;

                var items = c.Items
                    .Select(i => new OrderItemRow(i.Sku, i.Quantity, i.UnitPrice, i.Quantity * i.UnitPrice))
                    .ToList();
                _details[c.OrderId] = new OrderDetailRow(c.OrderId, c.Customer, c.Status.ToString(), c.Total, c.CreatedAt, items);
                break;

            case OrderCancelledEvent c:
                if (_rows.TryGetValue(c.OrderId, out var existingRow))
                    _rows[c.OrderId] = existingRow with { Status = OrderStatus.Cancelled.ToString() };

                if (_details.TryGetValue(c.OrderId, out var detail))
                    _details[c.OrderId] = detail with { Status = OrderStatus.Cancelled.ToString() };
                break;
        }

        return Task.CompletedTask;
    }

    public OrderRow? Row(Guid id) => _rows.TryGetValue(id, out var row) ? row : null;

    public IReadOnlyList<OrderRow> Rows(OrderStatus? status = null)
        => _rows.Values
            .Where(r => status is null || r.Status == status.ToString())
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

    public OrderDetailRow? Detail(Guid id) => _details.TryGetValue(id, out var detail) ? detail : null;
}
