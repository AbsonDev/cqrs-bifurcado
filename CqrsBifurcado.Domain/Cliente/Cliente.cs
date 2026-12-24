namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root do cliente (onboarding público por tenant).</summary>
public sealed class Cliente : Aggregate
{
    public string TenantId { get; private set; } = null!;
    public string Nome { get; private set; } = null!;
    public ClienteEmail Email { get; private set; } = null!;
    public string? Telefone { get; private set; }

    public static Cliente Cadastrar(string tenantId, string nome, string email, string? telefone)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do cliente é obrigatório.");

        var vo = new ClienteEmail(email);
        var cliente = new Cliente();
        cliente.Emit(new ClienteCadastrado(Guid.NewGuid(), tenantId, nome.Trim(), vo.Valor,
            string.IsNullOrWhiteSpace(telefone) ? null : telefone.Trim()));
        return cliente;
    }

    protected override void Apply(IDomainEvent e)
    {
        if (e is ClienteCadastrado c)
        {
            Id = c.ClienteId;
            TenantId = c.TenantId;
            Nome = c.Nome;
            Email = new ClienteEmail(c.Email);
            Telefone = c.Telefone;
        }
    }
}
