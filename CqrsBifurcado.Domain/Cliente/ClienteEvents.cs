namespace CqrsBifurcado.Domain;

public sealed record ClienteCadastrado(Guid ClienteId, string TenantId, string Nome, string Email, string? Telefone) : IDomainEvent;
