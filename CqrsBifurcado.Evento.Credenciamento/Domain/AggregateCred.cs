namespace CqrsBifurcado.Evento.Credenciamento.Domain;

public abstract class AggregateCred
{
    public Guid Id { get; protected set; }

    private readonly List<ICredDomainEvent> _changes = new();

    public IReadOnlyList<ICredDomainEvent> Changes => _changes;

    protected void Emit(ICredDomainEvent e)
    {
        _changes.Add(e);
        Apply(e);
    }

    protected abstract void Apply(ICredDomainEvent e);

    public void Rehydrate(IEnumerable<ICredDomainEvent> events)
    {
        foreach (var e in events) Apply(e);
    }

    public void ClearChanges() => _changes.Clear();
}
