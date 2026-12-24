namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root: registro dos guichês do setor.</summary>
public sealed class Setor : Aggregate
{
    public string Nome { get; private set; } = null!;
    public IReadOnlyList<Guid> Guiches => _guiches;

    private readonly List<Guid> _guiches = new();

    public static Setor Criar(Guid setorId, string nome, IEnumerable<Guid> guiches)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do setor é obrigatório.");

        var setor = new Setor();
        setor.Emit(new SetorCriado(setorId, nome.Trim(), guiches.ToList()));
        return setor;
    }

    public bool TemGuicho(Guid guicheId) => _guiches.Contains(guicheId);

    protected override void Apply(IDomainEvent e)
    {
        if (e is SetorCriado c)
        {
            Id = c.SetorId;
            Nome = c.Nome;
            _guiches.AddRange(c.Guiches);
        }
    }
}
