namespace CqrsBifurcado.Domain;

public sealed record AtendenteCadastrado(Guid AtendenteId, Guid SetorId, string Nome) : IDomainEvent;

public sealed record AtendenteAlocado(Guid AtendenteId, Guid GuicheId) : IDomainEvent;

public sealed record AtendenteDesalocado(Guid AtendenteId) : IDomainEvent;

public sealed record AtendenteEscalado(Guid AtendenteId, Turno Turno) : IDomainEvent;

public sealed record AtendenteDesescalado(Guid AtendenteId, Turno Turno) : IDomainEvent;
