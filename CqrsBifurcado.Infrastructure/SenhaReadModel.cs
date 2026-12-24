using CqrsBifurcado.Application;
using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed record SenhaRow(Guid SetorId, Prioridade Prioridade, int Numero, SenhaStatus Status, DateTime EmitidaEm)
{
    public bool SlaAlertado { get; init; }
    public Guid? GuicheChamada { get; init; }
}

public sealed record SetorRow(string Nome, int Guiches, IReadOnlyList<string> Codigos, IReadOnlyDictionary<Guid, string> GuicheCodigos);

/// <summary>
/// Lado da LEITURA: painel denormalizado, inscrito nos fatos do event store.
/// </summary>
public sealed class SenhaReadModel : IPainelReadModel
{
    private readonly Dictionary<Guid, SenhaRow> _senhas = new();
    private readonly Dictionary<Guid, SetorRow> _setores = new();
    private readonly object _sync = new();

    public void AplicarEvento(IDomainEvent e)
    {
        lock (_sync)
        {
            switch (e)
            {
                case SenhaEmitida c:
                        _senhas[c.SenhaId] = new SenhaRow(c.SetorId, c.Prioridade, c.Numero, SenhaStatus.NaFila, c.EmitidaEm);
                        break;

                    case SenhaChamada c:
                        if (_senhas.TryGetValue(c.SenhaId, out var chamada))
                            _senhas[c.SenhaId] = chamada with { Status = SenhaStatus.Chamada, GuicheChamada = c.GuicheId };
                        break;

                    case AtendimentoIniciado c:
                        if (_senhas.TryGetValue(c.SenhaId, out var iniciada))
                            _senhas[c.SenhaId] = iniciada with { Status = SenhaStatus.EmAtendimento };
                        break;

                    case AtendimentoEncerrado c:
                        if (_senhas.TryGetValue(c.SenhaId, out var encerrada))
                            _senhas[c.SenhaId] = encerrada with { Status = SenhaStatus.Finalizada, GuicheChamada = null };
                        break;

                    case SenhaCancelada c:
                        if (_senhas.TryGetValue(c.SenhaId, out var cancelada))
                            _senhas[c.SenhaId] = cancelada with { Status = SenhaStatus.Cancelada, GuicheChamada = null };
                        break;

                    case SetorCriado c:
                        _setores[c.SetorId] = new SetorRow(c.Nome, c.Guiches.Count, c.Guiches.Select(g => g.Codigo).ToList(), c.Guiches.ToDictionary(g => g.Id, g => g.Codigo));
                        break;

                    case SenhaRetornouAFila c:
                        if (_senhas.TryGetValue(c.SenhaId, out var retornada))
                            _senhas[c.SenhaId] = retornada with { Status = SenhaStatus.NaFila, GuicheChamada = null };
                        break;

                    case AlertaSlaEstourado c:
                        if (_senhas.TryGetValue(c.SenhaId, out var alertada))
                            _senhas[c.SenhaId] = alertada with { SlaAlertado = true };
                        break;
                }
            }
    }

    public void Replay(IEnumerable<IDomainEvent> events)
    {
        foreach (var e in events) AplicarEvento(e);
    }

    public PainelDto PainelDoSetor(Guid setorId)
    {
        List<SenhaRow> filaSnapshot;
        lock (_sync)
            filaSnapshot = _senhas.Values.Where(s => s.SetorId == setorId).ToList();

        var daFila = filaSnapshot
            .Where(s => s.Status == SenhaStatus.NaFila)
            .OrderBy(s => s.Prioridade == Prioridade.Preferencial ? 0 : 1)
            .ThenBy(s => s.EmitidaEm)
            .ThenBy(s => s.Numero)
            .Select(s => new SenhaPainelDto(s.Numero, s.Prioridade.ToString(), s.Status.ToString(), s.SlaAlertado))
            .ToList();

        var chamando = filaSnapshot.FirstOrDefault(s => s.Status == SenhaStatus.Chamada);
        ChamadaPainelDto? chamadaAtual = null;
        if (chamando is not null && chamando.GuicheChamada is Guid guicheId)
        {
            var codigo = "?";
            if (_setores.TryGetValue(setorId, out var setorRow)
                && setorRow.GuicheCodigos.TryGetValue(guicheId, out var c))
                codigo = c;
            chamadaAtual = new ChamadaPainelDto(chamando.Numero, chamando.Prioridade.ToString(), codigo);
        }

        return new PainelDto(setorId, daFila.Count, daFila, chamadaAtual);
    }

    public IReadOnlyList<SetorDto> Setores()
    {
        lock (_sync)
            return _setores.Select(kv => new SetorDto(kv.Key, kv.Value.Nome, kv.Value.Guiches, kv.Value.Codigos)).ToList();
    }
}
