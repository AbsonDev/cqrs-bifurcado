using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedServicoRepository(InMemoryEventStore store, ITenantContext tenantContext) : IServicoRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    public Task<Servico?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Servico?>(null);

        var servico = new Servico();
        servico.Rehydrate(stream);
        return Task.FromResult<Servico?>(servico);
    }

    public Task SaveAsync(Servico servico, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, servico.Id, servico.Changes.ToList());
        servico.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Servico>> ListarDoTenant(Guid? unidadeId, CancellationToken cancellationToken = default)
    {
        var resultado = new List<Servico>();
        foreach (var id in store.StreamIdsDoTenant(_tenant))
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0 || stream[0] is not ServicoCadastrado) continue;
            var servico = new Servico();
            servico.Rehydrate(stream);
            if (unidadeId is null || servico.UnidadeId == unidadeId) resultado.Add(servico);
        }
        return Task.FromResult<IReadOnlyList<Servico>>(resultado);
    }
}
