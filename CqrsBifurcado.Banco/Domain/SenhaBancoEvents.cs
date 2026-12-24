namespace CqrsBifurcado.Banco.Domain;

public interface IBancoDomainEvent;

public sealed record SenhaBancoEmitida(Guid SenhaId, Guid SetorId, CategoriaBanco Categoria, int Numero, DateTime EmitidaEm) : IBancoDomainEvent;

public sealed record SenhaBancoChamada(Guid SenhaId, Guid GuicheId, DateTime ChamadaEm) : IBancoDomainEvent;

public sealed record AtendimentoBancoIniciado(Guid SenhaId, Guid GuicheId, DateTime IniciadoEm) : IBancoDomainEvent;

public sealed record AtendimentoBancoEncerrado(Guid SenhaId, DateTime EncerradoEm) : IBancoDomainEvent;

public sealed record SenhaBancoCancelada(Guid SenhaId, DateTime CanceladaEm) : IBancoDomainEvent;

public sealed record AlertaSlaRegulado(Guid SenhaId, CategoriaBanco Categoria, DateTime AlertadoEm) : IBancoDomainEvent;
