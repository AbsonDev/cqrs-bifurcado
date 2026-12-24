using CqrsBifurcado.Banco.Domain;

namespace CqrsBifurcado.Banco.Infrastructure;

public sealed class InMemoryBancoStore
{
    private readonly Dictionary<Guid, List<IBancoDomainEvent>> _streams = new();

    public void Append(Guid streamId, IReadOnlyList<IBancoDomainEvent> events)
    {
        if (!_streams.TryGetValue(streamId, out var stream))
            _streams[streamId] = stream = new List<IBancoDomainEvent>();
        foreach (var e in events) stream.Add(e);
    }

    public IReadOnlyList<IBancoDomainEvent> GetStream(Guid streamId)
        => _streams.TryGetValue(streamId, out var stream) ? stream : Array.Empty<IBancoDomainEvent>();

    public IEnumerable<KeyValuePair<Guid, IReadOnlyList<IBancoDomainEvent>>> Todas()
        => _streams.Select(kv => new KeyValuePair<Guid, IReadOnlyList<IBancoDomainEvent>>(kv.Key, kv.Value)).ToList();
}

public sealed class EventSourcedSenhaBancoRepository(InMemoryBancoStore store) : ISenhaBancoRepository
{
    public Task<SenhaBanco?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(id);
        if (stream.Count == 0) return Task.FromResult<SenhaBanco?>(null);

        var senha = new SenhaBanco();
        senha.Rehydrate(stream);
        return Task.FromResult<SenhaBanco?>(senha);
    }

    public Task SaveAsync(SenhaBanco senha, CancellationToken cancellationToken = default)
    {
        store.Append(senha.Id, senha.Changes.ToList());
        senha.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SenhaBanco>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        var resultado = new List<SenhaBanco>();
        foreach (var kv in store.Todas())
        {
            var senha = new SenhaBanco();
            senha.Rehydrate(kv.Value);
            if (senha.SetorId == setorId) resultado.Add(senha);
        }
        return Task.FromResult<IReadOnlyList<SenhaBanco>>(resultado);
    }

    public Task<IReadOnlyList<SenhaBanco>> SenhasEmStatus(SenhaBancoStatus status, CancellationToken cancellationToken = default)
    {
        var resultado = new List<SenhaBanco>();
        foreach (var kv in store.Todas())
        {
            var senha = new SenhaBanco();
            senha.Rehydrate(kv.Value);
            if (senha.Status == status) resultado.Add(senha);
        }
        return Task.FromResult<IReadOnlyList<SenhaBanco>>(resultado);
    }
}
