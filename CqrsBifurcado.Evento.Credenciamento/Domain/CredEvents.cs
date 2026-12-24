namespace CqrsBifurcado.Evento.Credenciamento.Domain;

public interface ICredDomainEvent;

public sealed record ListaCarregada(Guid EventoId, IReadOnlyList<Guid> Passes) : ICredDomainEvent;

public sealed record Credenciado(Guid EventoId, Guid PassId, Guid CredencialId) : ICredDomainEvent;

public sealed record PassReemitido(Guid EventoId, Guid PassAntigo, Guid PassNovo) : ICredDomainEvent;
