using CqrsBifurcado.Banco.Domain;

namespace CqrsBifurcado.Banco.Infrastructure;

public sealed class EventSourcedSetorBancoRepository(InMemoryBancoStore store) : ISetorBancoRepository
{
    public Task<SetorBanco?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(id);
        if (stream.Count == 0) return Task.FromResult<SetorBanco?>(null);

        var setor = new SetorBanco();
        setor.Rehydrate(stream);
        return Task.FromResult<SetorBanco?>(setor);
    }

    public Task SaveAsync(SetorBanco setor, CancellationToken cancellationToken = default)
    {
        store.Append(setor.Id, setor.Changes.ToList());
        setor.ClearChanges();
        return Task.CompletedTask;
    }
}
