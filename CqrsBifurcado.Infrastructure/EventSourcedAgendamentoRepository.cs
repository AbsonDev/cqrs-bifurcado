using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedAgendamentoRepository(InMemoryEventStore store, ITenantContext tenantContext) : IAgendamentoRepository
{
    private readonly string _tenant = tenantContext.TenantId;

    public Task<Agendamento?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stream = store.GetStream(_tenant, id);
        if (stream.Count == 0) return Task.FromResult<Agendamento?>(null);

        var ag = new Agendamento();
        ag.Rehydrate(stream);
        return Task.FromResult<Agendamento?>(ag);
    }

    public Task SaveAsync(Agendamento agendamento, CancellationToken cancellationToken = default)
    {
        store.Append(_tenant, agendamento.Id, agendamento.Changes.ToList());
        agendamento.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<int> ContarAtivosNoHorario(Guid unidadeId, DateTime hora, CancellationToken cancellationToken = default)
    {
        var ids = store.StreamIdsDoTenant(_tenant).ToList();
        var ativos = 0;
        foreach (var id in ids)
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0 || stream[0] is not AgendamentoMarcado) continue;
            var ag = new Agendamento();
            ag.Rehydrate(stream);
            if (ag.UnidadeId != unidadeId) continue;
            if (ag.DataHora.Date != hora.Date || ag.DataHora.Hour != hora.Hour) continue;
            if (ag.Status is AgendamentoStatus.Marcado or AgendamentoStatus.Confirmado) ativos++;
        }
        return Task.FromResult(ativos);
    }

    public Task<IReadOnlyList<Agendamento>> AgendamentosDevidos(Guid unidadeId, DateTime agora, TimeSpan janela, CancellationToken cancellationToken = default)
    {
        var ids = store.StreamIdsDoTenant(_tenant).ToList();
        var resultado = new List<Agendamento>();
        foreach (var id in ids)
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0 || stream[0] is not AgendamentoMarcado) continue;
            var ag = new Agendamento();
            ag.Rehydrate(stream);
            if (ag.UnidadeId != unidadeId) continue;
            if (ag.Status is not (AgendamentoStatus.Marcado or AgendamentoStatus.Confirmado)) continue;
            if (ag.DataHora < agora - janela || ag.DataHora > agora + janela) continue;
            resultado.Add(ag);
        }
        resultado.Sort((a, b) => a.DataHora.CompareTo(b.DataHora));
        return Task.FromResult<IReadOnlyList<Agendamento>>(resultado);
    }
}
