using CqrsBifurcado.Evento.Credenciamento.Domain;

namespace CqrsBifurcado.Evento.Credenciamento.Infrastructure;

public sealed class InMemoryCredStore
{
    private readonly Dictionary<Guid, List<ICredDomainEvent>> _streams = new();

    public void Append(Guid streamId, IReadOnlyList<ICredDomainEvent> events)
    {
        if (!_streams.TryGetValue(streamId, out var stream))
            _streams[streamId] = stream = new List<ICredDomainEvent>();
        foreach (var e in events) stream.Add(e);
    }

    public IReadOnlyList<ICredDomainEvent> GetStream(Guid streamId)
        => _streams.TryGetValue(streamId, out var stream) ? stream : Array.Empty<ICredDomainEvent>();
}

public sealed class EventSourcedCredRepository(InMemoryCredStore store) : ICredenciamentoRepository
{
    public Task<Domain.Credenciamento?> GetAsync(Guid eventoId, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(eventoId);
        if (stream.Count == 0) return Task.FromResult<Domain.Credenciamento?>(null);

        var cred = new Domain.Credenciamento();
        cred.Rehydrate(stream);
        return Task.FromResult<Domain.Credenciamento?>(cred);
    }

    public Task SaveAsync(Domain.Credenciamento credenciamento, CancellationToken cancellationToken = default)
    {
        store.Append(credenciamento.Id, credenciamento.Changes.ToList());
        credenciamento.ClearChanges();
        return Task.CompletedTask;
    }
}
