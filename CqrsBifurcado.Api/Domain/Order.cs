namespace CqrsBifurcado.Api.Domain;

public enum OrderStatus { Draft, Confirmed, Shipped, Delivered, Cancelled }

public sealed record OrderItem(string Sku, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}

/// <summary>
/// Entidade do lado da ESCRITA: normalizada, com regras e ciclo de vida.
/// Nunca é devolvida direto para a API de consulta.
/// </summary>
public sealed class Order
{
    public Order(Guid Id, string Customer, IReadOnlyList<OrderItem> Items, OrderStatus Status, DateTime CreatedAt)
    {
        this.Id = Id;
        this.Customer = Customer;
        this.Items = Items;
        this.Status = Status;
        this.CreatedAt = CreatedAt;
    }

    public Guid Id { get; }
    public string Customer { get; private set; }
    public IReadOnlyList<OrderItem> Items { get; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; }

    public decimal Total => Items.Sum(i => i.LineTotal);

    public void Cancel()
    {
        if (Status is not (OrderStatus.Draft or OrderStatus.Confirmed))
            throw new InvalidOperationException($"Pedido {Status} não pode ser cancelado.");

        Status = OrderStatus.Cancelled;
    }
}
