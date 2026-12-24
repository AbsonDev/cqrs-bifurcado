namespace CqrsBifurcado.Domain;

/// <summary>
/// Aggregate Root event-sourced do contexto de Pedidos.
/// Todo estado é um replay dos eventos; transições emitem fatos.
/// </summary>
public sealed class Order : Aggregate
{
    private readonly List<OrderItem> _items = new();

    public CustomerName Customer { get; private set; } = null!;
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public IReadOnlyList<OrderItem> Items => _items;

    public decimal Total => _items.Sum(i => i.LineTotal);

    /// <summary>Factory: valida invariantes e emite o fato "pedido criado".</summary>
    public static Order Create(CustomerName customer, IEnumerable<OrderItem> items)
    {
        var lista = items.ToList();

        if (lista.Count == 0)
            throw new InvalidOperationException("O pedido precisa de ao menos um item.");

        var order = new Order();
        order.Emit(new OrderCreatedEvent(
            Guid.NewGuid(),
            customer.Value,
            lista.Sum(i => i.LineTotal),
            OrderStatus.Draft,
            lista.Select(i => new OrderItemFact(i.Sku, i.Quantity, i.UnitPrice)).ToList(),
            DateTime.UtcNow));
        return order;
    }

    /// <summary>Transição com intenção de negócio: protege a invariante e emite o fato.</summary>
    public void Cancel()
    {
        if (Status is not (OrderStatus.Draft or OrderStatus.Confirmed))
            throw new InvalidOperationException($"Pedido {Status} não pode ser cancelado.");

        Emit(new OrderCancelledEvent(Id));
    }

    protected override void Apply(IDomainEvent e)
    {
        switch (e)
        {
            case OrderCreatedEvent c:
                Id = c.OrderId;
                Customer = new CustomerName(c.Customer);
                Status = c.Status;
                CreatedAt = c.CreatedAt;
                foreach (var f in c.Items)
                    _items.Add(new OrderItem(f.Sku, f.Quantity, f.UnitPrice));
                break;

            case OrderCancelledEvent:
                Status = OrderStatus.Cancelled;
                break;
        }
    }
}
