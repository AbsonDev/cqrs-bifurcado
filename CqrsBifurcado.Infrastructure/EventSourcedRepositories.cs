using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedSenhaRepository(InMemoryEventStore store) : ISenhaRepository
{
    // índice setor -> ids das senhas: evita reidratar TODAS as streams por consulta
    private readonly Dictionary<Guid, List<Guid>> _senhasPorSetor = new();
    private readonly object _indexLock = new();

    // índices de varredura (fix OCR r8 #1): guichê vivo -> ids; status -> ids
    private readonly Dictionary<Guid, List<Guid>> _vivasPorGuiche = new();
    private readonly Dictionary<SenhaStatus, List<Guid>> _idsPorStatus = new();
    private readonly Dictionary<Guid, Guid?> _bucketGuicheAtual = new();
    private readonly Dictionary<Guid, SenhaStatus> _bucketStatusAtual = new();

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
        ReindexarViva(senha);
        senha.ClearChanges();
    }

    private void ReindexarViva(Senha senha)
    {
        lock (_indexLock)
        {
            var guicheVivo = senha.Status is SenhaStatus.Chamada or SenhaStatus.EmAtendimento
                ? senha.GuicheChamada ?? senha.GuicheAtendimento
                : null;

            if (_bucketGuicheAtual.TryGetValue(senha.Id, out var antigo) && antigo.HasValue
                && _vivasPorGuiche.TryGetValue(antigo.Value, out var listaAntiga))
                listaAntiga.Remove(senha.Id);

            if (guicheVivo.HasValue)
            {
                if (!_vivasPorGuiche.TryGetValue(guicheVivo.Value, out var lista))
                    _vivasPorGuiche[guicheVivo.Value] = lista = new List<Guid>();
                if (!lista.Contains(senha.Id)) lista.Add(senha.Id);
            }

            _bucketGuicheAtual[senha.Id] = guicheVivo;

            if (_bucketStatusAtual.TryGetValue(senha.Id, out var statusAntigo)
                && _idsPorStatus.TryGetValue(statusAntigo, out var listaStatusAntiga))
                listaStatusAntiga.Remove(senha.Id);

            if (!_idsPorStatus.TryGetValue(senha.Status, out var listaStatus))
                _idsPorStatus[senha.Status] = listaStatus = new List<Guid>();
            if (!listaStatus.Contains(senha.Id)) listaStatus.Add(senha.Id);

            _bucketStatusAtual[senha.Id] = senha.Status;
        }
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
        List<Guid> candidatos;
        lock (_indexLock)
            candidatos = _idsPorStatus.TryGetValue(status, out var lista)
                ? lista.ToList()
                : new List<Guid>();

        var resultado = new List<Senha>();
        foreach (var id in candidatos)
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
        List<Guid> candidatos;
        lock (_indexLock)
            candidatos = _vivasPorGuiche.TryGetValue(guicheId, out var lista)
                ? lista.ToList()
                : new List<Guid>();

        var resultado = new List<Senha>();
        foreach (var id in candidatos)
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

    public Task<IReadOnlyList<Setor>> TodosAsync(CancellationToken cancellationToken = default)
    {
        var resultado = new List<Setor>();
        foreach (var kv in store.TodasAsStreams())
        {
            if (kv.Value.Count == 0) continue;
            if (!kv.Value.OfType<SetorCriado>().Any()) continue;
            var setor = new Setor();
            setor.Rehydrate(kv.Value);
            if (setor.Id != Guid.Empty) resultado.Add(setor);
        }
        return Task.FromResult<IReadOnlyList<Setor>>(resultado);
    }
}
