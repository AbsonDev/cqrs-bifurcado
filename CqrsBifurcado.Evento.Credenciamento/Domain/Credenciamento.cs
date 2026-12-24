namespace CqrsBifurcado.Evento.Credenciamento.Domain;

/// <summary>
/// Aggregate por evento (Q1): lista fechada, credenciados e reemissões numa transação só.
/// </summary>
public sealed class Credenciamento : AggregateCred
{
    private readonly HashSet<Guid> _lista = new();
    private readonly HashSet<Guid> _credenciados = new();

    public static Credenciamento Carregar(Guid eventoId, IEnumerable<Guid> passes)
    {
        var lista = passes.ToList();
        if (lista.Count == 0)
            throw new InvalidOperationException("Lista de passes vazia.");

        var cred = new Credenciamento();
        cred.Emit(new ListaCarregada(eventoId, lista));
        return cred;
    }

    public void Credenciar(Guid passId)
    {
        if (!_lista.Contains(passId))
            throw new RegraCredException("Pass não convidado.");

        if (_credenciados.Contains(passId))
            throw new RegraCredException("Pass já credenciado.");

        Emit(new Credenciado(Id, passId, Guid.NewGuid()));
    }

    public void Reemitir(Guid passAntigo, Guid passNovo)
    {
        if (!_lista.Contains(passAntigo))
            throw new RegraCredException("Pass antigo não encontrado na lista.");

        if (_lista.Contains(passNovo))
            throw new RegraCredException("Pass novo já existe na lista.");

        Emit(new PassReemitido(Id, passAntigo, passNovo));
    }

    protected override void Apply(ICredDomainEvent e)
    {
        switch (e)
        {
            case ListaCarregada c:
                Id = c.EventoId;
                foreach (var p in c.Passes) _lista.Add(p);
                break;

            case Credenciado c:
                _credenciados.Add(c.PassId);
                break;

            case PassReemitido c:
                _lista.Remove(c.PassAntigo);
                _lista.Add(c.PassNovo);
                if (_credenciados.Remove(c.PassAntigo))
                    _credenciados.Add(c.PassNovo);
                break;
        }
    }
}
