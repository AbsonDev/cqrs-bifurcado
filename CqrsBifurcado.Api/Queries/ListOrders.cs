using CqrsBifurcado.Api.Domain;
using CqrsBifurcado.Api.Persistence;

namespace CqrsBifurcado.Api.Queries;

public sealed record ListOrdersQuery(OrderStatus? Status = null) : IQuery<IReadOnlyList<OrderSummaryDto>>;

// DTO achatado, sem joins: pronto para a tela "lista de pedidos"
public sealed record OrderSummaryDto(Guid Id, string Customer, decimal Total, string Status, int ItemCount);

public sealed class ListOrdersHandler(OrderReadModel readModel)
    : IQueryHandler<ListOrdersQuery, IReadOnlyList<OrderSummaryDto>>
{
    public Task<IReadOnlyList<OrderSummaryDto>> HandleAsync(ListOrdersQuery query, CancellationToken ct = default)
    {
        var rows = readModel.List(query.Status);
        IReadOnlyList<OrderSummaryDto> result = rows
            .Select(r => new OrderSummaryDto(r.Id, r.Customer, r.Total, r.Status, r.ItemCount))
            .ToList();
        return Task.FromResult(result);
    }
}
