using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedAtendenteRepository(InMemoryEventStore store, ITenantContext tenantContext) : IAtendenteRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    public Task<Atendente?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Atendente?>(null);

        var atendente = new Atendente();
        atendente.Rehydrate(stream);
        return Task.FromResult<Atendente?>(atendente);
    }

    public Task SaveAsync(Atendente atendente, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, atendente.Id, atendente.Changes.ToList());
        atendente.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Atendente>> ListarDoSetor(Guid setorId, CancellationToken cancellationToken = default)
    {
        var resultado = new List<Atendente>();
        foreach (var id in store.StreamIdsDoTenant(_tenant))
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0 || stream[0] is not AtendenteCadastrado) continue;
            var atendente = new Atendente();
            atendente.Rehydrate(stream);
            if (atendente.SetorId == setorId) resultado.Add(atendente);
        }
        return Task.FromResult<IReadOnlyList<Atendente>>(resultado);
    }

    public Task<IReadOnlyList<Atendente>> TodosAsync(CancellationToken cancellationToken = default)
    {
        var resultado = new List<Atendente>();
        foreach (var id in store.StreamIdsDoTenant(_tenant))
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0 || stream[0] is not AtendenteCadastrado) continue;
            var atendente = new Atendente();
            atendente.Rehydrate(stream);
            resultado.Add(atendente);
        }
        return Task.FromResult<IReadOnlyList<Atendente>>(resultado);
    }
}
