namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root da empresa (tenant).</summary>
public sealed class Empresa : Aggregate
{
    public string TenantId { get; private set; } = null!;
    public string Nome { get; private set; } = null!;
    public string? Cnpj { get; private set; }

    public static Empresa Criar(Guid empresaId, string tenantId, string nome, string? cnpj)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome da empresa é obrigatório.");

        var empresa = new Empresa();
        empresa.Emit(new EmpresaCriada(empresaId, tenantId, nome.Trim(), cnpj));
        return empresa;
    }

    protected override void Apply(IDomainEvent e)
    {
        if (e is EmpresaCriada c)
        {
            Id = c.EmpresaId;
            TenantId = c.TenantId;
            Nome = c.Nome;
            Cnpj = c.Cnpj;
        }
    }
}
