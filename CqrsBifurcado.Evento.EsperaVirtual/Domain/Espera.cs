namespace CqrsBifurcado.Evento.EsperaVirtual.Domain;

/// <summary>
/// Aggregate root por lote (Q1): posições ordenadas, FIFO, liberação e esgotamento numa transação só.
/// </summary>
public sealed class Espera : AggregateEspera
{
    private readonly List<(Comprador Comprador, PosicaoNaEspera Posicao)> _posicoes = new();

    public int Capacidade { get; private set; }
    public bool Liberado { get; private set; }
    public bool Esgotado { get; private set; }

    public static Espera Criar(Guid loteId, int capacidade)
    {
        if (capacidade <= 0)
            throw new InvalidOperationException("Capacidade do lote inválida.");

        var espera = new Espera();
        espera.Emit(new EsperaCriada(loteId, capacidade));
        return espera;
    }

    public void Entrar(Comprador comprador)
    {
        if (Esgotado)
            throw new RegraEsperaException("Lote esgotado.");

        if (_posicoes.Any(p => p.Comprador.Email == comprador.Email))
            throw new RegraEsperaException("Comprador já está na espera.");

        var posicao = new PosicaoNaEspera(_posicoes.Count + 1);
        Emit(new EntrouNaEspera(Id, comprador, posicao, DateTime.UtcNow));

        if (!Esgotado && _posicoes.Count >= Capacidade)
            Emit(new LoteEsgotado(Id, DateTime.UtcNow));
    }

    public void Liberar()
    {
        if (Liberado)
            throw new RegraEsperaException("Lote já liberado.");

        Emit(new LoteLiberado(Id, DateTime.UtcNow));
    }

    public PosicaoNaEspera PosicaoDo(string email)
        => _posicoes.First(p => p.Comprador.Email == email).Posicao;

    public Comprador ProximoDaEspera()
        => _posicoes.Count == 0 ? throw new RegraEsperaException("Espera vazia.") : _posicoes[0].Comprador;

    public void Checkout(Comprador comprador)
    {
        if (!Liberado)
            throw new RegraEsperaException("Lote não liberado.");

        if (_posicoes.Count == 0)
            throw new RegraEsperaException("Espera vazia.");

        if (_posicoes[0].Comprador.Email != comprador.Email)
            throw new RegraEsperaException("Checkout fora de ordem.");

        Emit(new CheckoutRealizado(Id, comprador, DateTime.UtcNow));
    }

    protected override void Apply(IEventoDomainEvent e)
    {
        switch (e)
        {
            case EsperaCriada c:
                Id = c.LoteId;
                Capacidade = c.Capacidade;
                break;

            case EntrouNaEspera c:
                _posicoes.Add((c.Comprador, c.Posicao));
                break;

            case LoteLiberado:
                Liberado = true;
                break;

            case LoteEsgotado:
                Esgotado = true;
                break;

            case CheckoutRealizado c:
                _posicoes.RemoveAll(p => p.Comprador.Email == c.Comprador.Email);
                break;
        }
    }
}
