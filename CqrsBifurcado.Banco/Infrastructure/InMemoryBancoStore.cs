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
    private readonly Dictionary<Guid, List<Guid>> _senhasPorSetor = new();
    private readonly Dictionary<SenhaBancoStatus, List<Guid>> _idsPorStatus = new();
    private readonly Dictionary<Guid, SenhaBancoStatus> _bucketStatusAtual = new();
    private readonly object _indexLock = new();

    private void Indexar(Guid setorId, Guid senhaId)
    {
        lock (_indexLock)
        {
            if (!_senhasPorSetor.TryGetValue(setorId, out var ids))
                _senhasPorSetor[setorId] = ids = new List<Guid>();
            if (!ids.Contains(senhaId)) ids.Add(senhaId);
        }
    }

    private void ReindexarStatus(SenhaBanco senha)
    {
        lock (_indexLock)
        {
            if (_bucketStatusAtual.TryGetValue(senha.Id, out var antigo)
                && _idsPorStatus.TryGetValue(antigo, out var listaAntiga))
                listaAntiga.Remove(senha.Id);

            if (!_idsPorStatus.TryGetValue(senha.Status, out var lista))
                _idsPorStatus[senha.Status] = lista = new List<Guid>();
            if (!lista.Contains(senha.Id)) lista.Add(senha.Id);

            _bucketStatusAtual[senha.Id] = senha.Status;
        }
    }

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
        Indexar(senha.SetorId, senha.Id);
        ReindexarStatus(senha);
        senha.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SenhaBanco>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_indexLock)
            candidatos = _senhasPorSetor.TryGetValue(setorId, out var lista)
                ? lista.ToList()
                : new List<Guid>();

        var resultado = new List<SenhaBanco>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(id);
            if (stream.Count == 0) continue;

            var senha = new SenhaBanco();
            senha.Rehydrate(stream);
            if (senha.SetorId == setorId) resultado.Add(senha);
        }
        return Task.FromResult<IReadOnlyList<SenhaBanco>>(resultado);
    }

    public Task<IReadOnlyList<SenhaBanco>> SenhasEmStatus(SenhaBancoStatus status, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_indexLock)
            candidatos = _idsPorStatus.TryGetValue(status, out var lista)
                ? lista.ToList()
                : new List<Guid>();

        var resultado = new List<SenhaBanco>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(id);
            if (stream.Count == 0) continue;

            var senha = new SenhaBanco();
            senha.Rehydrate(stream);
            if (senha.Status == status) resultado.Add(senha);
        }
        return Task.FromResult<IReadOnlyList<SenhaBanco>>(resultado);
    }
}
