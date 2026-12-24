using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Queries;

public sealed record ServicoDto(Guid Id, Guid UnidadeId, string Nome, int DuracaoMinutos, string Especialidade, string Sala, string Categoria, bool Ativo);

public sealed record ListarServicosQuery() : IRequest<IReadOnlyList<ServicoDto>>;

public sealed class ListarServicosHandler(IServicoRepository servicos)
    : IRequestHandler<ListarServicosQuery, IReadOnlyList<ServicoDto>>
{
    public async Task<IReadOnlyList<ServicoDto>> Handle(ListarServicosQuery query, CancellationToken ct = default)
    {
        var lista = await servicos.ListarDoTenant(null, ct);
        return lista
            .Select(s => new ServicoDto(s.Id, s.UnidadeId, s.Nome, s.DuracaoMinutos, s.Especialidade, s.Sala, s.Categoria, s.Ativo))
            .ToList();
    }
}
