namespace CqrsBifurcado.Domain;

/// <summary>Value Object imutável do lado do domínio: valida na criação.</summary>
public sealed class OrderItem
{
    public string Sku { get; }
    public int Quantity { get; }
    public decimal UnitPrice { get; }

    public OrderItem(string sku, int quantity, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new InvalidOperationException("SKU é obrigatório.");

        if (quantity <= 0)
            throw new InvalidOperationException($"Quantidade inválida para {sku}.");

        if (unitPrice < 0)
            throw new InvalidOperationException($"Preço inválido para {sku}.");

        Sku = sku.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public decimal LineTotal => Quantity * UnitPrice;
}
