using CqrsBifurcado.Evento.EsperaVirtual.Domain;

namespace CqrsBifurcado.Evento.EsperaVirtual.Infrastructure;

public sealed class InMemoryEsperaStore
{
    private readonly Dictionary<Guid, List<IEventoDomainEvent>> _streams = new();

    public void Append(Guid streamId, IReadOnlyList<IEventoDomainEvent> events)
    {
        if (!_streams.TryGetValue(streamId, out var stream))
            _streams[streamId] = stream = new List<IEventoDomainEvent>();
        foreach (var e in events) stream.Add(e);
    }

    public IReadOnlyList<IEventoDomainEvent> GetStream(Guid streamId)
        => _streams.TryGetValue(streamId, out var stream) ? stream : Array.Empty<IEventoDomainEvent>();
}

public sealed class EventSourcedEsperaRepository(InMemoryEsperaStore store) : IEsperaRepository
{
    public Task<Espera?> GetAsync(Guid loteId, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(loteId);
        if (stream.Count == 0) return Task.FromResult<Espera?>(null);

        var espera = new Espera();
        espera.Rehydrate(stream);
        return Task.FromResult<Espera?>(espera);
    }

    public Task SaveAsync(Espera espera, CancellationToken cancellationToken = default)
    {
        store.Append(espera.Id, espera.Changes.ToList());
        espera.ClearChanges();
        return Task.CompletedTask;
    }
}
