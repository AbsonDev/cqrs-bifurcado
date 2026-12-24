using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

/// <summary>Onboarding de empresa: cria o tenant, a unidade inicial (setor com guichê M1) e o aggregate Empresa.</summary>
public sealed record CriarEmpresaCommand(string Nome, string? Cnpj, string Logradouro, string Numero, string Cidade, string Uf, string Cep) : IRequest<CriarEmpresaResult>;

public sealed record CriarEmpresaResult(Guid UnidadeId, Guid EmpresaId);

public sealed class CriarEmpresaHandler(ISetorRepository setores, IEmpresaRepository empresas, ITenantAccessor tenant)
    : IRequestHandler<CriarEmpresaCommand, CriarEmpresaResult>
{
    public async Task<CriarEmpresaResult> Handle(CriarEmpresaCommand command, CancellationToken ct = default)
    {
        var cnpj = command.Cnpj is null ? null : new Cnpj(command.Cnpj);
        var tenantId = tenant.TenantId;

        var unidadeId = Guid.NewGuid();
        var guicheId = Guid.NewGuid();
        var endereco = new Endereco(command.Logradouro, command.Numero, command.Cidade, command.Uf, command.Cep);
        var setor = Setor.Criar(unidadeId, command.Nome, new[] { new Guiche(guicheId, "M1") }, endereco);
        await setores.SaveAsync(setor, ct);

        var empresa = Empresa.Criar(Guid.Parse(tenantId), tenantId, command.Nome, cnpj?.Valor);
        await empresas.SaveAsync(empresa, ct);

        return new CriarEmpresaResult(unidadeId, empresa.Id);
    }
}
