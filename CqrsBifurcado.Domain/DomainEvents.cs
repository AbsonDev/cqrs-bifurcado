namespace CqrsBifurcado.Domain;

public interface IDomainEvent;

/// <summary>Fato de negócio concluído: pedido criado.</summary>
public sealed record OrderItemFact(string Sku, int Quantity, decimal UnitPrice);

public sealed record OrderCreatedEvent(Guid OrderId, string Customer, decimal Total, OrderStatus Status,
    IReadOnlyList<OrderItemFact> Items, DateTime CreatedAt) : IDomainEvent;

/// <summary>Fato de negócio concluído: pedido cancelado.</summary>
public sealed record OrderCancelledEvent(Guid OrderId) : IDomainEvent;
