using CqrsBifurcado.Application;
using MediatR;

namespace CqrsBifurcado.Application.Queries;

public sealed record ListarAtendentesQuery(Guid? SetorId) : IRequest<IReadOnlyList<AtendenteDto>>;

public sealed class ListarAtendentesHandler(IAtendenteReadModel modelo)
    : IRequestHandler<ListarAtendentesQuery, IReadOnlyList<AtendenteDto>>
{
    public Task<IReadOnlyList<AtendenteDto>> Handle(ListarAtendentesQuery query, CancellationToken ct = default)
        => Task.FromResult(modelo.Listar(query.SetorId));
}
