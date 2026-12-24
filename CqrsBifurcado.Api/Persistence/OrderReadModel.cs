using CqrsBifurcado.Api.Domain;

namespace CqrsBifurcado.Api.Persistence;

/// <summary>Linha denormalizada, pronta para a tela — sem joins, sem regras.</summary>
public sealed record OrderRow(Guid Id, string Customer, decimal Total, string Status, int ItemCount, DateTime CreatedAt);

/// <summary>
/// Banco da LEITURA (simulado em memória): projeção denormalizada.
/// Em produção essa sincronia viria de eventos (event sourcing / messaging);
/// aqui os commands projetam direto para manter o exemplo enxuto.
/// </summary>
public sealed class OrderReadModel
{
    private readonly Dictionary<Guid, OrderRow> _rows = new();

    public void Apply(Order order)
    {
        var row = new OrderRow(
            order.Id, order.Customer, order.Total, order.Status.ToString(),
            order.Items.Count, order.CreatedAt);

        _rows[order.Id] = row; // upsert: reflete a última verdade do domínio
    }

    public OrderRow? Get(Guid id) => _rows.TryGetValue(id, out var row) ? row : null;

    public IReadOnlyList<OrderRow> List(OrderStatus? status = null)
        => _rows.Values
            .Where(r => status is null || r.Status == status.ToString())
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
}
