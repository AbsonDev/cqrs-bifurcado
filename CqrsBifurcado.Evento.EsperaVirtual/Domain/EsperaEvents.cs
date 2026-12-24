namespace CqrsBifurcado.Evento.EsperaVirtual.Domain;

public interface IEventoDomainEvent;

public sealed record EsperaCriada(Guid LoteId, int Capacidade) : IEventoDomainEvent;

public sealed record EntrouNaEspera(Guid LoteId, Comprador Comprador, PosicaoNaEspera Posicao, DateTime Em) : IEventoDomainEvent;

public sealed record LoteLiberado(Guid LoteId, DateTime Em) : IEventoDomainEvent;

public sealed record LoteEsgotado(Guid LoteId, DateTime Em) : IEventoDomainEvent;

public sealed record CheckoutRealizado(Guid LoteId, Comprador Comprador, DateTime Em) : IEventoDomainEvent;
