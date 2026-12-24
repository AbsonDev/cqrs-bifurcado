using CqrsBifurcado.Application.ReadModels;

namespace CqrsBifurcado.Application.Queries;

public sealed record GetOrderByIdQuery(Guid Id) : IQuery<OrderDetailDto?>;

public sealed record OrderItemDto(string Sku, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderDetailDto(
    Guid Id, string Customer, string Status, decimal Total,
    DateTime CreatedAt, IReadOnlyList<OrderItemDto> Items);

public sealed class GetOrderByIdHandler(IOrderReadModel readModel) : IQueryHandler<GetOrderByIdQuery, OrderDetailDto?>
{
    public Task<OrderDetailDto?> HandleAsync(GetOrderByIdQuery query, CancellationToken ct = default)
    {
        var detail = readModel.Detail(query.Id);
        if (detail is null) return Task.FromResult<OrderDetailDto?>(null);

        var dto = new OrderDetailDto(
            detail.Id, detail.Customer, detail.Status, detail.Total, detail.CreatedAt,
            detail.Items.Select(i => new OrderItemDto(i.Sku, i.Quantity, i.UnitPrice, i.LineTotal)).ToList());

        return Task.FromResult<OrderDetailDto?>(dto);
    }
}
