namespace CqrsBifurcado.Domain;

public sealed record EmpresaCriada(Guid EmpresaId, string TenantId, string Nome, string? Cnpj) : IDomainEvent;
