using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedSenhaRepository(InMemoryEventStore store, ITenantContext tenantContext) : ISenhaRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    // índices tenant-específicos (chaves prefixadas tenant|...) para não vazar entre empresas
    private static readonly Dictionary<string, List<Guid>> _senhasPorSetor = new();
    private static readonly object _indexLock = new();
    private static readonly Dictionary<string, List<Guid>> _vivasPorGuiche = new();
    private static readonly Dictionary<string, List<Guid>> _idsPorStatus = new();
    private static readonly Dictionary<string, Guid?> _bucketGuicheAtual = new();
    private static readonly Dictionary<string, SenhaStatus> _bucketStatusAtual = new();

    private static string K(string tenant, Guid id) => $"{tenant}|{id}";

    private void Indexar(Guid setorId, Guid senhaId)
    {
        lock (_indexLock)
        {
            var chave = K(_tenant, setorId);
            if (!_senhasPorSetor.TryGetValue(chave, out var ids))
                _senhasPorSetor[chave] = ids = new List<Guid>();
            if (!ids.Contains(senhaId)) ids.Add(senhaId);
        }
    }

    public Task<Senha?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Senha?>(null);

        var senha = new Senha();
        senha.Rehydrate(stream);
        return Task.FromResult<Senha?>(senha);
    }

    public Task SaveAsync(Senha senha, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, senha.Id, senha.Changes.ToList());
        Indexar(senha.SetorId, senha.Id);
        ReindexarViva(senha);
        senha.ClearChanges();
        return Task.CompletedTask;
    }

    private void ReindexarViva(Senha senha)
    {
        lock (_indexLock)
        {
            var chaveGuicheAtual = K(_tenant, senha.Id);

            var guicheVivo = senha.Status is SenhaStatus.Chamada or SenhaStatus.EmAtendimento
                ? senha.GuicheChamada ?? senha.GuicheAtendimento
                : null;

            if (_bucketGuicheAtual.TryGetValue(chaveGuicheAtual, out var antigo) && antigo.HasValue
                && _vivasPorGuiche.TryGetValue(K(_tenant, antigo.Value), out var listaAntiga))
                listaAntiga.Remove(senha.Id);

            if (guicheVivo.HasValue)
            {
                var chaveGuiche = K(_tenant, guicheVivo.Value);
                if (!_vivasPorGuiche.TryGetValue(chaveGuiche, out var lista))
                    _vivasPorGuiche[chaveGuiche] = lista = new List<Guid>();
                if (!lista.Contains(senha.Id)) lista.Add(senha.Id);
            }

            _bucketGuicheAtual[chaveGuicheAtual] = guicheVivo;

            var chaveStatusAtual = K(_tenant, senha.Id);
            if (_bucketStatusAtual.TryGetValue(chaveStatusAtual, out var statusAntigo)
                && _idsPorStatus.TryGetValue(_tenant + "|" + statusAntigo, out var listaStatusAntiga))
                listaStatusAntiga.Remove(senha.Id);

            var chaveStatus = _tenant + "|" + senha.Status;
            if (!_idsPorStatus.TryGetValue(chaveStatus, out var listaStatus))
                _idsPorStatus[chaveStatus] = listaStatus = new List<Guid>();
            if (!listaStatus.Contains(senha.Id)) listaStatus.Add(senha.Id);

            _bucketStatusAtual[chaveStatusAtual] = senha.Status;
        }
    }

    public Task<IReadOnlyList<Senha>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_indexLock)
        {
            var chave = K(_tenant, setorId);
            candidatos = _senhasPorSetor.TryGetValue(chave, out var lista)
                ? lista.ToList()
                : new List<Guid>();
        }

        var resultado = new List<Senha>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0) continue;

            var senha = new Senha();
            senha.Rehydrate(stream);
            if (senha.SetorId == setorId) resultado.Add(senha);
        }
        return Task.FromResult<IReadOnlyList<Senha>>(resultado);
    }

    public Task<IReadOnlyList<Senha>> SenhasEmStatus(SenhaStatus status, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_indexLock)
        {
            var chave = _tenant + "|" + status;
            candidatos = _idsPorStatus.TryGetValue(chave, out var lista)
                ? lista.ToList()
                : new List<Guid>();
        }

        var resultado = new List<Senha>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(_tenant, id);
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
        {
            var chave = K(_tenant, guicheId);
            candidatos = _vivasPorGuiche.TryGetValue(chave, out var lista)
                ? lista.ToList()
                : new List<Guid>();
        }

        var resultado = new List<Senha>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(_tenant, id);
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

public sealed class EventSourcedSetorRepository(InMemoryEventStore store, ITenantContext tenantContext) : ISetorRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    public Task<Setor?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Setor?>(null);

        var setor = new Setor();
        setor.Rehydrate(stream);
        return Task.FromResult<Setor?>(setor);
    }

    public Task SaveAsync(Setor setor, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, setor.Id, setor.Changes.ToList());
        setor.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Setor>> TodosAsync(CancellationToken cancellationToken = default)
    {
        var resultado = new List<Setor>();
        foreach (var id in store.StreamIdsDoTenant(_tenant))
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0) continue;
            var setor = new Setor();
            setor.Rehydrate(stream);
            if (setor.Id != Guid.Empty) resultado.Add(setor);
        }
        return Task.FromResult<IReadOnlyList<Setor>>(resultado);
    }
}
