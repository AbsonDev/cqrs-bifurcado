namespace CqrsBifurcado.Banco.Domain;

public sealed class SetorBanco : AggregateBanco
{
    public string Nome { get; private set; } = null!;
    public IReadOnlyList<Guid> Guiches => _guiches;

    private readonly List<Guid> _guiches = new();

    public static SetorBanco Criar(Guid setorId, string nome, IEnumerable<Guid> guiches)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do setor é obrigatório.");

        var setor = new SetorBanco();
        setor.Emit(new SetorBancoCriado(setorId, nome.Trim(), guiches.ToList()));
        return setor;
    }

    public bool TemGuicho(Guid guicheId) => _guiches.Contains(guicheId);

    protected override void Apply(IBancoDomainEvent e)
    {
        if (e is SetorBancoCriado c)
        {
            Id = c.SetorId;
            Nome = c.Nome;
            _guiches.AddRange(c.Guiches);
        }
    }
}
