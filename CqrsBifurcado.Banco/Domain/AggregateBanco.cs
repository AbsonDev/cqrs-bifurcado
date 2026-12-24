namespace CqrsBifurcado.Banco.Domain;

public abstract class AggregateBanco
{
    public Guid Id { get; protected set; }

    private readonly List<IBancoDomainEvent> _changes = new();

    public IReadOnlyList<IBancoDomainEvent> Changes => _changes;

    protected void Emit(IBancoDomainEvent e)
    {
        _changes.Add(e);
        Apply(e);
    }

    protected abstract void Apply(IBancoDomainEvent e);

    public void Rehydrate(IEnumerable<IBancoDomainEvent> events)
    {
        foreach (var e in events) Apply(e);
    }

    public void ClearChanges() => _changes.Clear();
}
