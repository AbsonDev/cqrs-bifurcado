namespace CqrsBifurcado.Evento.OperacaoPortaria.Domain;

/// <summary>
/// Aggregate por sala (Q1): teto, ocupação e release numa transação só (Q3).
/// </summary>
public sealed class Portaria : AggregatePortaria
{
    private readonly HashSet<Guid> _dentro = new();
    private readonly List<int> _lotesLiberados = new();
    private readonly List<int> _lotesEncerrados = new();

    public string Setor { get; private set; } = null!;
    public int TetoLotacao { get; private set; }
    public int Ocupacao { get; private set; }

    public static Portaria Abrir(Guid salaId, string setor, int teto)
    {
        if (teto <= 0)
            throw new InvalidOperationException("Teto de lotação inválido.");

        var portaria = new Portaria();
        portaria.Emit(new PortariaAberta(salaId, setor.Trim().ToUpperInvariant(), teto));
        return portaria;
    }

    public void RegistrarEntrada(Guid ingressoId)
    {
        if (Ocupacao >= TetoLotacao)
            throw new RegraPortariaException("Lotação esgotada.");

        if (_dentro.Contains(ingressoId))
            throw new RegraPortariaException("Ingresso já está dentro.");

        Emit(new EntradaRegistrada(Id, ingressoId, DateTime.UtcNow));
    }

    public void RegistrarSaida(Guid ingressoId)
    {
        if (!_dentro.Contains(ingressoId))
            throw new RegraPortariaException("Ingresso não está dentro.");

        Emit(new SaidaRegistrada(Id, ingressoId, DateTime.UtcNow));
    }

    public void RegistrarReentrada(Guid ingressoId, Selo selo)
    {
        if (selo.Setor != Setor)
            throw new RegraPortariaException("Pulseira de outro setor.");

        if (_dentro.Contains(ingressoId))
            throw new RegraPortariaException("Ingresso já está dentro.");

        if (Ocupacao >= TetoLotacao)
            throw new RegraPortariaException("Lotação esgotada.");

        Emit(new ReentradaRegistrada(Id, ingressoId, selo.Setor, DateTime.UtcNow));
    }

    public void LiberarLoteEntrada(int lote)
    {
        if (_lotesLiberados.Contains(lote))
            throw new RegraPortariaException($"Lote {lote} já liberado.");

        if (Ocupacao >= TetoLotacao)
            throw new RegraPortariaException("Sala lotada, não libera novo lote.");

        var anterior = lote - 1;
        if (anterior >= 1 && !_lotesEncerrados.Contains(anterior))
            throw new RegraPortariaException($"Lote anterior ({anterior}) ainda não encerrado.");

        Emit(new LoteEntradaLiberado(Id, lote, DateTime.UtcNow));
    }

    public void EncerrarLoteEntrada(int lote)
    {
        if (!_lotesLiberados.Contains(lote))
            throw new RegraPortariaException($"Lote {lote} não liberado.");

        if (_lotesEncerrados.Contains(lote))
            throw new RegraPortariaException($"Lote {lote} já encerrado.");

        Emit(new LoteEntradaEncerrado(Id, lote, DateTime.UtcNow));
    }

    protected override void Apply(IPortaDomainEvent e)
    {
        switch (e)
        {
            case PortariaAberta c:
                Id = c.SalaId;
                Setor = c.Setor;
                TetoLotacao = c.TetoLotacao;
                break;

            case EntradaRegistrada c:
                _dentro.Add(c.IngressoId);
                Ocupacao++;
                break;

            case SaidaRegistrada c:
                _dentro.Remove(c.IngressoId);
                Ocupacao--;
                break;

            case ReentradaRegistrada c:
                _dentro.Add(c.IngressoId);
                Ocupacao++;
                break;

            case LoteEntradaLiberado c:
                _lotesLiberados.Add(c.Lote);
                break;

            case LoteEntradaEncerrado c:
                _lotesEncerrados.Add(c.Lote);
                break;
        }
    }
}
