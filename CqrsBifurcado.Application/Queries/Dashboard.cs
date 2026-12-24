using CqrsBifurcado.Domain;
using CqrsBifurcado.Application.ReadModels;

namespace CqrsBifurcado.Application.Queries;

public sealed record DashboardQuery() : IQuery<DashboardDto>;

public sealed record DashboardDto(int TotalOrders, decimal TotalRevenue, IReadOnlyDictionary<string, int> ByStatus);

public sealed class DashboardHandler(IOrderReadModel readModel) : IQueryHandler<DashboardQuery, DashboardDto>
{
    public Task<DashboardDto> HandleAsync(DashboardQuery query, CancellationToken ct = default)
    {
        var rows = readModel.Rows();
        var active = rows.Where(r => r.Status != OrderStatus.Cancelled.ToString()).ToList();

        var dto = new DashboardDto(
            TotalOrders: rows.Count,
            TotalRevenue: active.Sum(r => r.Total),
            ByStatus: rows.GroupBy(r => r.Status)
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.Count()));

        return Task.FromResult(dto);
    }
}
