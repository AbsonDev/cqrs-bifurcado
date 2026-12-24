namespace CqrsBifurcado.Domain;

public sealed record AgendamentoMarcado(Guid AgendamentoId, Guid UnidadeId, string ClienteEmail, DateTime DataHora, string Servico) : IDomainEvent;

public sealed record AgendamentoCancelado(Guid AgendamentoId, DateTime CanceladoEm) : IDomainEvent;

public sealed record AgendamentoNoShow(Guid AgendamentoId, DateTime Em) : IDomainEvent;

public sealed record AgendamentoAtendido(Guid AgendamentoId, DateTime Em) : IDomainEvent;
