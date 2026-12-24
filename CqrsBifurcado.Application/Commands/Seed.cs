using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

/// <summary>Seed multitenant da startup: setores Caixa/Suporte + empresa do tenant.</summary>
public sealed record SeedCommand(string TenantId, string NomeEmpresa) : IRequest<Unit>;

public sealed class SeedHandler(ISetorRepository setores, IEmpresaRepository empresas)
    : IRequestHandler<SeedCommand, Unit>
{
    public async Task<Unit> Handle(SeedCommand command, CancellationToken ct = default)
    {
        var caixa = Guid.Parse("10000000-0000-0000-0000-000000000001");
        var suporte = Guid.Parse("10000000-0000-0000-0000-000000000002");

        await setores.SaveAsync(Setor.Criar(caixa, "Caixa", new[]
        {
            new Guiche(Guid.Parse("20000000-0000-0000-0000-000000000001"), "P1"),
            new Guiche(Guid.Parse("20000000-0000-0000-0000-000000000002"), "P2")
        }, new Endereco("Av Central", "100", "Cidade", "SP", "01001000")), ct);
        await setores.SaveAsync(Setor.Criar(suporte, "Suporte", new[]
        {
            new Guiche(Guid.Parse("20000000-0000-0000-0000-000000000003"), "S1")
        }, new Endereco("Rua B", "s/n", "Cidade", "SP", "02002000")), ct);

        var empresa = Empresa.Criar(Guid.NewGuid(), command.TenantId, command.NomeEmpresa, null);
        await empresas.SaveAsync(empresa, ct);

        return Unit.Value;
    }
}
