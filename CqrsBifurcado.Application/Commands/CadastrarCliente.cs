using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

/// <summary>Onboarding público: autocadastro do cliente no tenant do header.</summary>
public sealed record CadastrarClienteCommand(string Nome, string Email, string? Telefone) : IRequest<CadastrarClienteResult>;

public sealed record CadastrarClienteResult(Guid ClienteId);

public sealed class CadastrarClienteHandler(IClienteRepository clientes, ITenantAccessor tenant)
    : IRequestHandler<CadastrarClienteCommand, CadastrarClienteResult>
{
    public async Task<CadastrarClienteResult> Handle(CadastrarClienteCommand command, CancellationToken ct = default)
    {
        var cliente = Cliente.Cadastrar(tenant.TenantId, command.Nome, command.Email, command.Telefone);
        await clientes.SaveAsync(cliente, ct);

        return new CadastrarClienteResult(cliente.Id);
    }
}
