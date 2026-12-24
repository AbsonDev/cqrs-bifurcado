using CqrsBifurcado.Application;

namespace CqrsBifurcado.Application.Queries;

public sealed record PainelDoSetorQuery(Guid SetorId) : IQuery<PainelDto>;

public sealed record SetoresQuery() : IQuery<IReadOnlyList<SetorDto>>;

public sealed class PainelDoSetorHandler(IPainelReadModel painel)
    : IQueryHandler<PainelDoSetorQuery, PainelDto>
{
    public Task<PainelDto> HandleAsync(PainelDoSetorQuery query, CancellationToken ct = default)
        => Task.FromResult(painel.PainelDoSetor(query.SetorId));
}

public sealed class SetoresHandler(IPainelReadModel painel)
    : IQueryHandler<SetoresQuery, IReadOnlyList<SetorDto>>
{
    public Task<IReadOnlyList<SetorDto>> HandleAsync(SetoresQuery query, CancellationToken ct = default)
        => Task.FromResult(painel.Setores());
}
