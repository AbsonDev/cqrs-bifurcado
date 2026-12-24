namespace CqrsBifurcado.Evento.EsperaVirtual.Domain;

public abstract class AggregateEspera
{
    public Guid Id { get; protected set; }

    private readonly List<IEventoDomainEvent> _changes = new();

    public IReadOnlyList<IEventoDomainEvent> Changes => _changes;

    protected void Emit(IEventoDomainEvent e)
    {
        _changes.Add(e);
        Apply(e);
    }

    protected abstract void Apply(IEventoDomainEvent e);

    public void Rehydrate(IEnumerable<IEventoDomainEvent> events)
    {
        foreach (var e in events) Apply(e);
    }

    public void ClearChanges() => _changes.Clear();
}
