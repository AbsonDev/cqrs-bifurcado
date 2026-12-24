using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedSenhaRepository(InMemoryEventStore store) : ISenhaRepository
{
    // índice setor -> ids das senhas: evita reidratar TODAS as streams por consulta
    private readonly Dictionary<Guid, List<Guid>> _senhasPorSetor = new();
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

    public Task<Senha?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(id);
        if (stream.Count == 0) return Task.FromResult<Senha?>(null);

        var senha = new Senha();
        senha.Rehydrate(stream);
        return Task.FromResult<Senha?>(senha);
    }

    public async Task SaveAsync(Senha senha, CancellationToken cancellationToken = default)
    {
        await store.AppendAsync(senha.Id, senha.Changes.ToList(), cancellationToken);
        Indexar(senha.SetorId, senha.Id);
        senha.ClearChanges();
    }

    public Task<IReadOnlyList<Senha>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        var resultado = new List<Senha>();
        List<Guid> ids;
        lock (_indexLock)
            ids = _senhasPorSetor.TryGetValue(setorId, out var lista) ? lista.ToList() : new List<Guid>();

        foreach (var id in ids)
        {
            var stream = store.GetStream(id);
            if (stream.Count == 0) continue;

            var senha = new Senha();
            senha.Rehydrate(stream);
            resultado.Add(senha);
        }

        return Task.FromResult<IReadOnlyList<Senha>>(resultado);
    }

    public Task<IReadOnlyList<Senha>> SenhasEmStatus(SenhaStatus status, CancellationToken cancellationToken = default)
    {
        List<Guid> todosOsIds;
        lock (_indexLock)
            todosOsIds = _senhasPorSetor.Values.SelectMany(v => v).Distinct().ToList();

        var resultado = new List<Senha>();
        foreach (var id in todosOsIds)
        {
            var stream = store.GetStream(id);
            if (stream.Count == 0) continue;

            var senha = new Senha();
            senha.Rehydrate(stream);
            if (senha.Status == status) resultado.Add(senha);
        }

        return Task.FromResult<IReadOnlyList<Senha>>(resultado);
    }

    public Task<IReadOnlyList<Senha>> SenhasPorGuiche(Guid guicheId, CancellationToken cancellationToken = default)
    {
        List<Guid> todosOsIds;
        lock (_indexLock)
            todosOsIds = _senhasPorSetor.Values.SelectMany(v => v).Distinct().ToList();

        var resultado = new List<Senha>();
        foreach (var id in todosOsIds)
        {
            var stream = store.GetStream(id);
            if (stream.Count == 0) continue;

            var senha = new Senha();
            senha.Rehydrate(stream);
            var viva = senha.Status is SenhaStatus.Chamada or SenhaStatus.EmAtendimento
                && (senha.GuicheChamada == guicheId || senha.GuicheAtendimento == guicheId);
            if (viva) resultado.Add(senha);
        }

        return Task.FromResult<IReadOnlyList<Senha>>(resultado);
    }
}

public sealed class EventSourcedSetorRepository(InMemoryEventStore store) : ISetorRepository
{
    public Task<Setor?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(id);
        if (stream.Count == 0) return Task.FromResult<Setor?>(null);

        var setor = new Setor();
        setor.Rehydrate(stream);
        return Task.FromResult<Setor?>(setor);
    }

    public async Task SaveAsync(Setor setor, CancellationToken cancellationToken = default)
    {
        await store.AppendAsync(setor.Id, setor.Changes.ToList(), cancellationToken);
        setor.ClearChanges();
    }
}
