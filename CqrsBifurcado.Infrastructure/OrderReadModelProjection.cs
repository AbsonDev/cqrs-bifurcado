using CqrsBifurcado.Application;
using CqrsBifurcado.Application.ReadModels;
using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

/// <summary>
/// Lado da LEITURA: projeção denormalizada alimentada por eventos de domínio.
/// Mesma instância serve queries (IOrderReadModel) e recebe fatos dos commands (IOrderProjection).
/// </summary>
public sealed class OrderReadModelProjection : IOrderReadModel, IOrderProjection
{
    private readonly Dictionary<Guid, OrderRow> _rows = new();
    private readonly Dictionary<Guid, OrderDetailRow> _details = new();

    public Task ProjectCreatedAsync(OrderCreatedEvent e, CancellationToken ct = default)
    {
        var row = new OrderRow(e.OrderId, e.Customer, e.Total, e.Status.ToString(), e.Items.Count, e.CreatedAt);
        _rows[e.OrderId] = row;

        var items = e.Items.Select(i => new OrderItemRow(i.Sku, i.Quantity, i.UnitPrice, i.LineTotal)).ToList();
        _details[e.OrderId] = new OrderDetailRow(e.OrderId, e.Customer, e.Status.ToString(), e.Total, e.CreatedAt, items);
        return Task.CompletedTask;
    }

    public Task ProjectCancelledAsync(OrderCancelledEvent e, CancellationToken ct = default)
    {
        if (_rows.TryGetValue(e.OrderId, out var row))
            _rows[e.OrderId] = row with { Status = OrderStatus.Cancelled.ToString() };

        if (_details.TryGetValue(e.OrderId, out var detail))
            _details[e.OrderId] = detail with { Status = OrderStatus.Cancelled.ToString() };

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
