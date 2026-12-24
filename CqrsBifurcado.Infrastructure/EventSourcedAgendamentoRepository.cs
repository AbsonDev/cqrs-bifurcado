using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class EventSourcedAgendamentoRepository(InMemoryEventStore store, ITenantContext tenantContext) : IAgendamentoRepository
{
    private readonly string _tenant = tenantContext.TenantId;
    private static readonly Dictionary<string, List<Guid>> _ativosPorUnidade = new();
    private static readonly Dictionary<string, Guid> _bucketUnidadeAtual = new();
    private static readonly object _bucketLock = new();

    private void ReindexarAgendamento(Agendamento ag)
    {
        lock (_bucketLock)
        {
            var ativo = ag.Status is AgendamentoStatus.Marcado;
            var chaveAtual = _tenant + "|" + ag.Id;
            if (_bucketUnidadeAtual.TryGetValue(chaveAtual, out var unidadeAntiga)
                && _ativosPorUnidade.TryGetValue(_tenant + "|" + unidadeAntiga, out var listaAntiga))
                listaAntiga.Remove(ag.Id);

            if (ativo)
            {
                var chaveUnidade = _tenant + "|" + ag.UnidadeId;
                if (!_ativosPorUnidade.TryGetValue(chaveUnidade, out var lista))
                    _ativosPorUnidade[chaveUnidade] = lista = new List<Guid>();
                if (!lista.Contains(ag.Id)) lista.Add(ag.Id);
            }

            _bucketUnidadeAtual[chaveAtual] = ag.UnidadeId;
        }
    }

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
        ReindexarAgendamento(agendamento);
        agendamento.ClearChanges();
        return Task.CompletedTask;
    }

    public Task<int> ContarAtivosNoHorario(Guid unidadeId, DateTime hora, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_bucketLock)
            candidatos = _ativosPorUnidade.TryGetValue(_tenant + "|" + unidadeId, out var lista)
                ? lista.ToList()
                : new List<Guid>();

        var ativos = 0;
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0) continue;
            var ag = new Agendamento();
            ag.Rehydrate(stream);
            if (ag.UnidadeId != unidadeId) continue;
            if (ag.DataHora.Date != hora.Date || ag.DataHora.Hour != hora.Hour) continue;
            if (ag.Status is AgendamentoStatus.Marcado) ativos++;
        }
        return Task.FromResult(ativos);
    }

    public Task<IReadOnlyList<Agendamento>> AgendamentosDevidos(Guid unidadeId, DateTime agora, TimeSpan janela, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_bucketLock)
            candidatos = _ativosPorUnidade.TryGetValue(_tenant + "|" + unidadeId, out var lista)
                ? lista.ToList()
                : new List<Guid>();

        var resultado = new List<Agendamento>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0) continue;
            var ag = new Agendamento();
            ag.Rehydrate(stream);
            if (ag.UnidadeId != unidadeId) continue;
            if (ag.Status is not AgendamentoStatus.Marcado) continue;
            if (ag.DataHora < agora - janela || ag.DataHora > agora + janela) continue;
            resultado.Add(ag);
        }
        resultado.Sort((a, b) => a.DataHora.CompareTo(b.DataHora));
        return Task.FromResult<IReadOnlyList<Agendamento>>(resultado);
    }

    public Task<IReadOnlyList<Agendamento>> DevidosPassados(DateTime agora, TimeSpan grace, CancellationToken cancellationToken = default)
    {
        List<Guid> candidatos;
        lock (_bucketLock)
            candidatos = _ativosPorUnidade
                .Where(kv => kv.Key.StartsWith(_tenant + "|", StringComparison.Ordinal))
                .SelectMany(kv => kv.Value)
                .ToList();

        var resultado = new List<Agendamento>();
        foreach (var id in candidatos)
        {
            var stream = store.GetStream(_tenant, id);
            if (stream.Count == 0) continue;
            var ag = new Agendamento();
            ag.Rehydrate(stream);
            if (ag.Status is not AgendamentoStatus.Marcado) continue;
            if (ag.DataHora >= agora - grace) continue;
            resultado.Add(ag);
        }
        return Task.FromResult<IReadOnlyList<Agendamento>>(resultado);
    }
}
