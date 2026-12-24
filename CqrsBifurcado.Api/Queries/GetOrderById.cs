using CqrsBifurcado.Api.Domain;
using CqrsBifurcado.Api.Persistence;

namespace CqrsBifurcado.Api.Queries;

public sealed record GetOrderByIdQuery(Guid Id) : IQuery<OrderDetailDto?>;

public sealed record OrderItemDto(string Sku, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderDetailDto(
    Guid Id, string Customer, string Status, decimal Total,
    DateTime CreatedAt, IReadOnlyList<OrderItemDto> Items);

public sealed class GetOrderByIdHandler(InMemoryOrderStore writeStore)
    : IQueryHandler<GetOrderByIdQuery, OrderDetailDto?>
{
    public Task<OrderDetailDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default)
    {
        var order = writeStore.Get(query.Id);
        if (order is null) return Task.FromResult<OrderDetailDto?>(null);

        // o detalhe monta a resposta só com dados, sem tocar em regras de negócio
        var dto = new OrderDetailDto(
            order.Id, order.Customer, order.Status.ToString(),
            order.Total, order.CreatedAt,
            order.Items.Select(i => new OrderItemDto(i.Sku, i.Quantity, i.UnitPrice, i.LineTotal)).ToList());

        return Task.FromResult<OrderDetailDto?>(dto);
    }
}
