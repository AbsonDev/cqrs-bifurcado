namespace CqrsBifurcado.Domain;

public sealed record SetorCriado(Guid SetorId, string Nome, IReadOnlyList<Guid> Guiches) : IDomainEvent;
