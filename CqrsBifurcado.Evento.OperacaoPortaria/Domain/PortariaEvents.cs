namespace CqrsBifurcado.Evento.OperacaoPortaria.Domain;

public interface IPortaDomainEvent;

public sealed record PortariaAberta(Guid SalaId, string Setor, int TetoLotacao) : IPortaDomainEvent;

public sealed record EntradaRegistrada(Guid SalaId, Guid IngressoId, DateTime Em) : IPortaDomainEvent;

public sealed record SaidaRegistrada(Guid SalaId, Guid IngressoId, DateTime Em) : IPortaDomainEvent;

public sealed record ReentradaRegistrada(Guid SalaId, Guid IngressoId, string SetorSelo, DateTime Em) : IPortaDomainEvent;

public sealed record LoteEntradaLiberado(Guid SalaId, int Lote, DateTime Em) : IPortaDomainEvent;

public sealed record LoteEntradaEncerrado(Guid SalaId, int Lote, DateTime Em) : IPortaDomainEvent;
