using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

/// <summary>Inscrito nos fatos: o lado da leitura se atualiza por eventos.</summary>
public interface IEventSubscriber
{
    Task OnEventAsync(IDomainEvent e, CancellationToken ct = default);
}

/// <summary>Event store append-only em memória: fatos são a fonte da verdade.</summary>
public sealed class InMemoryEventStore
{
    private readonly List<IEventSubscriber> _subscribers;
    private readonly Dictionary<Guid, List<IDomainEvent>> _streams = new();

    public InMemoryEventStore(IEnumerable<IEventSubscriber> subscribers)
        => _subscribers = subscribers.ToList();

    public async Task AppendAsync(Guid streamId, IReadOnlyList<IDomainEvent> events, CancellationToken ct = default)
    {
        if (!_streams.TryGetValue(streamId, out var stream))
            _streams[streamId] = stream = new List<IDomainEvent>();

        foreach (var e in events)
        {
            stream.Add(e);
            foreach (var s in _subscribers)
                await s.OnEventAsync(e, ct);
        }
    }

    public IReadOnlyList<IDomainEvent> GetStream(Guid streamId)
        => _streams.TryGetValue(streamId, out var stream) ? stream : Array.Empty<IDomainEvent>();
}
