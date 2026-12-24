using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.ReadModels;

/// <summary>Interface do modelo de leitura: necessidade explícita da aplicação (queries).</summary>
public interface IOrderReadModel
{
    OrderRow? Row(Guid id);
    IReadOnlyList<OrderRow> Rows(OrderStatus? status = null);
    OrderDetailRow? Detail(Guid id);
}

public sealed record OrderRow(Guid Id, string Customer, decimal Total, string Status, int ItemCount, DateTime CreatedAt);

public sealed record OrderItemRow(string Sku, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderDetailRow(
    Guid Id, string Customer, string Status, decimal Total,
    DateTime CreatedAt, IReadOnlyList<OrderItemRow> Items);
