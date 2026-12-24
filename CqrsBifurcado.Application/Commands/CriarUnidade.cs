using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

/// <summary>Unidade extra de empresa existente (admin do tenant): novo setor com guichês U1/U2.</summary>
public sealed record CriarUnidadeCommand(string Nome, string Logradouro, string Numero, string Cidade, string Uf, string Cep) : IRequest<CriarUnidadeResult>;

public sealed record CriarUnidadeResult(Guid UnidadeId);

public sealed class CriarUnidadeHandler(ISetorRepository setores)
    : IRequestHandler<CriarUnidadeCommand, CriarUnidadeResult>
{
    public async Task<CriarUnidadeResult> Handle(CriarUnidadeCommand command, CancellationToken ct = default)
    {
        var existentes = await setores.TodosAsync(ct);
        if (existentes.Count == 0)
            throw new InvalidOperationException("Empresa não encontrada.");

        var unidadeId = Guid.NewGuid();
        var endereco = new Endereco(command.Logradouro, command.Numero, command.Cidade, command.Uf, command.Cep);
        var guiches = new[]
        {
            new Guiche(Guid.NewGuid(), "U1"),
            new Guiche(Guid.NewGuid(), "U2")
        };
        var setor = Setor.Criar(unidadeId, command.Nome, guiches, endereco);
        await setores.SaveAsync(setor, ct);

        return new CriarUnidadeResult(unidadeId);
    }
}
