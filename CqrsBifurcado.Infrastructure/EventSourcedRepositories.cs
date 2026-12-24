using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedSenhaRepository(InMemoryEventStore store) : ISenhaRepository
{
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
        senha.ClearChanges();
    }

    public Task<IReadOnlyList<Senha>> SenhasDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        var resultado = new List<Senha>();

        foreach (var kv in store.TodasAsStreams())
        {
            var senha = new Senha();
            senha.Rehydrate(kv.Value);
            if (senha.SetorId == setorId) resultado.Add(senha);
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
