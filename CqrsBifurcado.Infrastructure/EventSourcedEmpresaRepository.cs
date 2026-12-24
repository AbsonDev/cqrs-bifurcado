using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedEmpresaRepository(InMemoryEventStore store, ITenantContext tenantContext) : IEmpresaRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    public Task<Empresa?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Empresa?>(null);

        var empresa = new Empresa();
        empresa.Rehydrate(stream);
        return Task.FromResult<Empresa?>(empresa);
    }

    public Task SaveAsync(Empresa empresa, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, empresa.Id, empresa.Changes.ToList());
        empresa.ClearChanges();
        return Task.CompletedTask;
    }
}
