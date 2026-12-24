using CqrsBifurcado.Domain;
using CqrsBifurcado.Application.ReadModels;

namespace CqrsBifurcado.Application.Queries;

public sealed record ListOrdersQuery(OrderStatus? Status = null) : IQuery<IReadOnlyList<OrderSummaryDto>>;

public sealed record OrderSummaryDto(Guid Id, string Customer, decimal Total, string Status, int ItemCount);

public sealed class ListOrdersHandler(IOrderReadModel readModel)
    : IQueryHandler<ListOrdersQuery, IReadOnlyList<OrderSummaryDto>>
{
    public Task<IReadOnlyList<OrderSummaryDto>> HandleAsync(ListOrdersQuery query, CancellationToken ct = default)
    {
        var rows = readModel.Rows(query.Status);
        IReadOnlyList<OrderSummaryDto> result = rows
            .Select(r => new OrderSummaryDto(r.Id, r.Customer, r.Total, r.Status, r.ItemCount))
            .ToList();
        return Task.FromResult(result);
    }
}
