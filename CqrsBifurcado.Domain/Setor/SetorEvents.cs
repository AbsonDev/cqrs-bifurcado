namespace CqrsBifurcado.Domain;

public sealed record SetorCriado(Guid SetorId, string Nome, IReadOnlyList<Guiche> Guiches, Endereco Endereco) : IDomainEvent;
