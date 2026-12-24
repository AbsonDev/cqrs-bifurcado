using CqrsBifurcado.Evento.OperacaoPortaria.Domain;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Infrastructure;

public sealed class InMemoryPortariaStore
{
    private readonly Dictionary<Guid, List<IPortaDomainEvent>> _streams = new();

    public void Append(Guid streamId, IReadOnlyList<IPortaDomainEvent> events)
    {
        if (!_streams.TryGetValue(streamId, out var stream))
            _streams[streamId] = stream = new List<IPortaDomainEvent>();
        foreach (var e in events) stream.Add(e);
    }

    public IReadOnlyList<IPortaDomainEvent> GetStream(Guid streamId)
        => _streams.TryGetValue(streamId, out var stream) ? stream : Array.Empty<IPortaDomainEvent>();
}

public sealed class EventSourcedPortariaRepository(InMemoryPortariaStore store) : IPortariaRepository
{
    public Task<Portaria?> GetAsync(Guid salaId, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(salaId);
        if (stream.Count == 0) return Task.FromResult<Portaria?>(null);

        var portaria = new Portaria();
        portaria.Rehydrate(stream);
        return Task.FromResult<Portaria?>(portaria);
    }

    public Task SaveAsync(Portaria portaria, CancellationToken cancellationToken = default)
    {
        store.Append(portaria.Id, portaria.Changes.ToList());
        portaria.ClearChanges();
        return Task.CompletedTask;
    }
}
