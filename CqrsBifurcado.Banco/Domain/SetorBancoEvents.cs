namespace CqrsBifurcado.Banco.Domain;

public sealed record SetorBancoCriado(Guid SetorId, string Nome, IReadOnlyList<Guid> Guiches) : IBancoDomainEvent;
