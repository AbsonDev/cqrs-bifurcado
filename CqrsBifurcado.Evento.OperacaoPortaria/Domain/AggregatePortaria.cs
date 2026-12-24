namespace CqrsBifurcado.Evento.OperacaoPortaria.Domain;

public abstract class AggregatePortaria
{
    public Guid Id { get; protected set; }

    private readonly List<IPortaDomainEvent> _changes = new();

    public IReadOnlyList<IPortaDomainEvent> Changes => _changes;

    protected void Emit(IPortaDomainEvent e)
    {
        _changes.Add(e);
        Apply(e);
    }

    protected abstract void Apply(IPortaDomainEvent e);

    public void Rehydrate(IEnumerable<IPortaDomainEvent> events)
    {
        foreach (var e in events) Apply(e);
    }

    public void ClearChanges() => _changes.Clear();
}
