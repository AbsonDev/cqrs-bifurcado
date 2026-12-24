namespace CqrsBifurcado.Domain;

/// <summary>
/// Aggregate Root do contexto de Pedidos: limite de consistência imediata.
/// Expõe uma única raiz para mudar de estado; coleções encapsuladas.
/// </summary>
public sealed class Order
{
    private readonly List<OrderItem> _items = new();

    private Order(Guid id, CustomerName customer, OrderStatus status, DateTime createdAt, IEnumerable<OrderItem> items)
    {
        Id = id;
        Customer = customer;
        Status = status;
        CreatedAt = createdAt;
        _items.AddRange(items);
    }

    public Guid Id { get; }
    public CustomerName Customer { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; }
    public IReadOnlyList<OrderItem> Items => _items;

    public decimal Total => _items.Sum(i => i.LineTotal);

    /// <summary>Factory do aggregate: valida as invariantes e nasce em Draft.</summary>
    public static Order Create(CustomerName customer, IEnumerable<OrderItem> items)
    {
        var lista = items.ToList();

        if (lista.Count == 0)
            throw new InvalidOperationException("O pedido precisa de ao menos um item.");

        return new Order(Guid.NewGuid(), customer, OrderStatus.Draft, DateTime.UtcNow, lista);
    }

    /// <summary>Transição com intenção de negócio: protege a invariante no domínio.</summary>
    public void Cancel()
    {
        if (Status is not (OrderStatus.Draft or OrderStatus.Confirmed))
            throw new InvalidOperationException($"Pedido {Status} não pode ser cancelado.");

        Status = OrderStatus.Cancelled;
    }
}
