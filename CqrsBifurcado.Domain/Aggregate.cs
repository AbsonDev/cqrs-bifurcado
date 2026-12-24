namespace CqrsBifurcado.Domain;

/// <summary>Base para aggregates event-sourced: emite fatos, reidrata por replay.</summary>
public abstract class Aggregate
{
    public Guid Id { get; protected set; }

    private readonly List<IDomainEvent> _changes = new();

    public IReadOnlyList<IDomainEvent> Changes => _changes;

    protected void Emit(IDomainEvent e)
    {
        _changes.Add(e);
        Apply(e);
    }

    protected abstract void Apply(IDomainEvent e);

    /// <summary>Reidrata o aggregate a partir do histórico (Event Sourcing).</summary>
    public void Rehydrate(IEnumerable<IDomainEvent> events)
    {
        foreach (var e in events) Apply(e);
    }

    public void ClearChanges() => _changes.Clear();
}
