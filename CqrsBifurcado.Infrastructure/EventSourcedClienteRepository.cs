using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedClienteRepository(InMemoryEventStore store, ITenantContext tenantContext) : IClienteRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    public Task<Cliente?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Cliente?>(null);

        var cliente = new Cliente();
        cliente.Rehydrate(stream);
        return Task.FromResult<Cliente?>(cliente);
    }

    public Task SaveAsync(Cliente cliente, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, cliente.Id, cliente.Changes.ToList());
        cliente.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Cliente>> ListarDoTenant(CancellationToken cancellationToken = default)
    {
        var resultado = new List<Cliente>();
        foreach (var id in store.StreamIdsDoTenant(_tenant))
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0 || stream[0] is not ClienteCadastrado) continue;

            var cliente = new Cliente();
            cliente.Rehydrate(stream);
            resultado.Add(cliente);
        }
        return Task.FromResult<IReadOnlyList<Cliente>>(resultado);
    }
}
