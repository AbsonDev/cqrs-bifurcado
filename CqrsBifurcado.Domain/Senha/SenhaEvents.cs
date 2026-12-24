namespace CqrsBifurcado.Domain;

public interface IDomainEvent;

public sealed record SenhaEmitida(Guid SenhaId, Guid SetorId, Prioridade Prioridade, int Numero,
    Guid? VinculadaA, DateTime EmitidaEm) : IDomainEvent;

public sealed record SenhaChamada(Guid SenhaId, Guid GuicheId, DateTime ChamadaEm) : IDomainEvent;

public sealed record AtendimentoIniciado(Guid SenhaId, Guid GuicheId, DateTime IniciadoEm) : IDomainEvent;

public sealed record AtendimentoEncerrado(Guid SenhaId, DateTime EncerradoEm) : IDomainEvent;

public sealed record SenhaCancelada(Guid SenhaId, DateTime CanceladaEm, string Motivo = "") : IDomainEvent;

public sealed record SenhaTransferida(Guid SenhaId, Guid SetorDestino, DateTime TransferidaEm) : IDomainEvent;

public sealed record SenhaRetornouAFila(Guid SenhaId, DateTime RetornouEm) : IDomainEvent;

public sealed record AlertaSlaEstourado(Guid SenhaId, Guid SetorId, Prioridade Prioridade, DateTime AlertadoEm) : IDomainEvent;
