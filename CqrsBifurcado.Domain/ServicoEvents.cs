namespace CqrsBifurcado.Domain;

public sealed record ServicoCadastrado(Guid ServicoId, Guid UnidadeId, string Nome, int DuracaoMinutos) : IDomainEvent;
