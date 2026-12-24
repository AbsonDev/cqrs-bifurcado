using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedAtendenteRepository(InMemoryEventStore store) : IAtendenteRepository
{
    public Task<Atendente?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(id);
        if (stream.Count == 0) return Task.FromResult<Atendente?>(null);

        var atendente = new Atendente();
        atendente.Rehydrate(stream);
        return Task.FromResult<Atendente?>(atendente);
    }

    public async Task SaveAsync(Atendente atendente, CancellationToken cancellationToken = default)
    {
        await store.AppendAsync(atendente.Id, atendente.Changes.ToList(), cancellationToken);
        atendente.ClearChanges();
    }

    public Task<IReadOnlyList<Atendente>> ListarDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        var resultado = new List<Atendente>();
        foreach (var kv in store.TodasAsStreams())
        {
            if (kv.Value.Count == 0) continue;
            if (!kv.Value.OfType<AtendenteCadastrado>().Any()) continue;
            var atendente = new Atendente();
            atendente.Rehydrate(kv.Value);
            if (atendente.SetorId == setorId) resultado.Add(atendente);
        }
        return Task.FromResult<IReadOnlyList<Atendente>>(resultado);
    }

    public Task<IReadOnlyList<Atendente>> TodosAsync(CancellationToken cancellationToken = default)
    {
        var resultado = new List<Atendente>();
        foreach (var kv in store.TodasAsStreams())
        {
            if (kv.Value.Count == 0) continue;
            if (!kv.Value.OfType<AtendenteCadastrado>().Any()) continue;
            var atendente = new Atendente();
            atendente.Rehydrate(kv.Value);
            resultado.Add(atendente);
        }
        return Task.FromResult<IReadOnlyList<Atendente>>(resultado);
    }
}
