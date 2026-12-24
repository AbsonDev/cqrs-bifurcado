using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public interface IEventSubscriber
{
    Task OnEventAsync(IDomainEvent e, CancellationToken ct = default);
}

public sealed class InMemoryEventStore
{
    private readonly List<IEventSubscriber> _subscribers;
    private readonly Dictionary<Guid, List<IDomainEvent>> _streams = new();
    private readonly object _sync = new();

    public InMemoryEventStore(IEnumerable<IEventSubscriber> subscribers)
        => _subscribers = subscribers.ToList();

    public async Task AppendAsync(Guid streamId, IReadOnlyList<IDomainEvent> events, CancellationToken ct = default)
    {
        List<IDomainEvent> stream;
        lock (_sync)
        {
            if (!_streams.TryGetValue(streamId, out var existing))
                _streams[streamId] = existing = new List<IDomainEvent>();
            stream = existing;
        }

        foreach (var e in events)
        {
            lock (_sync) stream.Add(e);
            foreach (var s in _subscribers)
                await s.OnEventAsync(e, ct);
        }
    }

    public IReadOnlyList<IDomainEvent> GetStream(Guid streamId)
    {
        lock (_sync)
            return _streams.TryGetValue(streamId, out var stream) ? stream : Array.Empty<IDomainEvent>();
    }

    public IReadOnlyList<KeyValuePair<Guid, IReadOnlyList<IDomainEvent>>> TodasAsStreams()
    {
        lock (_sync)
            return _streams.Select(kv => new KeyValuePair<Guid, IReadOnlyList<IDomainEvent>>(kv.Key, kv.Value)).ToList();
    }
}
