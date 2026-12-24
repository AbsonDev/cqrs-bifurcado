using CqrsBifurcado.Application;
using MediatR;

namespace CqrsBifurcado.Application.Queries;

public sealed record PainelDoSetorQuery(Guid SetorId) : IRequest<PainelDto>;

public sealed record SetoresQuery() : IRequest<IReadOnlyList<SetorDto>>;

public sealed class PainelDoSetorHandler(IPainelReadModel painel)
    : IRequestHandler<PainelDoSetorQuery, PainelDto>
{
    public Task<PainelDto> Handle(PainelDoSetorQuery query, CancellationToken ct = default)
        => Task.FromResult(painel.PainelDoSetor(query.SetorId));
}

public sealed class SetoresHandler(IPainelReadModel painel)
    : IRequestHandler<SetoresQuery, IReadOnlyList<SetorDto>>
{
    public Task<IReadOnlyList<SetorDto>> Handle(SetoresQuery query, CancellationToken ct = default)
        => Task.FromResult(painel.Setores());
}
