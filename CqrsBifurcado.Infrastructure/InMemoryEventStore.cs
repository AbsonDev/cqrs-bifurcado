using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

/// <summary>
/// Event store multitenant: streams chaveadas por tenant|aggregateId (separação por construção).
/// Sem subscribers: projeções reidratam por tenant no escopo da request (isolamento cross-tenant).
/// </summary>
public sealed class InMemoryEventStore
{
    private readonly Dictionary<string, List<IDomainEvent>> _streams = new();
    private readonly object _sync = new();

    private static string Chave(string tenant, Guid streamId) => $"{tenant}|{streamId}";

    public void Append(string tenant, Guid streamId, IReadOnlyList<IDomainEvent> events)
    {
        var chave = Chave(tenant, streamId);
        lock (_sync)
        {
            if (!_streams.TryGetValue(chave, out var stream))
                _streams[chave] = stream = new List<IDomainEvent>();
            foreach (var e in events) stream.Add(e);
        }
    }

    public IReadOnlyList<IDomainEvent> GetStream(string tenant, Guid streamId)
    {
        lock (_sync)
            return _streams.TryGetValue(Chave(tenant, streamId), out var stream)
                ? stream
                : Array.Empty<IDomainEvent>();
    }

    public IReadOnlyList<IDomainEvent> TodasAsStreams(string tenant)
    {
        lock (_sync)
            return _streams
                .Where(kv => kv.Key.StartsWith(tenant + "|", StringComparison.Ordinal))
                .SelectMany(kv => kv.Value)
                .ToList();
    }

    public IEnumerable<Guid> StreamIdsDoTenant(string tenant)
    {
        lock (_sync)
            return _streams.Keys
                .Where(k => k.StartsWith(tenant + "|", StringComparison.Ordinal))
                .Select(k => Guid.Parse(k.Substring(tenant.Length + 1)))
                .ToList();
    }
}
