namespace CqrsBifurcado.Domain;

public sealed record ServicoCadastrado(Guid ServicoId, Guid UnidadeId, string Nome, int DuracaoMinutos, string Especialidade, string Sala, string Categoria) : IDomainEvent;

public sealed record ServicoEditado(Guid ServicoId, string Nome, int DuracaoMinutos, string Especialidade, string Sala, string Categoria) : IDomainEvent;

public sealed record ServicoDesativado(Guid ServicoId) : IDomainEvent;

public sealed record ServicoReativado(Guid ServicoId) : IDomainEvent;
