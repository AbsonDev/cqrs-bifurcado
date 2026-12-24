namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root: registro dos guichês do setor.</summary>
public sealed class Setor : Aggregate
{
    public string Nome { get; private set; } = null!;
    public Endereco Endereco { get; private set; } = null!;
    public IReadOnlyList<Guiche> Guiches => _guiches;

    private readonly List<Guiche> _guiches = new();

    public static Setor Criar(Guid setorId, string nome, IEnumerable<Guiche> guiches, Endereco endereco)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do setor é obrigatório.");

        var lista = guiches.ToList();
        var codigos = lista.Select(g => g.Codigo).ToList();
        if (codigos.Count != codigos.Distinct().Count())
            throw new InvalidOperationException("Códigos de guichê duplicados no setor.");

        var setor = new Setor();
        setor.Emit(new SetorCriado(setorId, nome.Trim(), lista, endereco));
        return setor;
    }

    public bool TemGuicho(Guid guicheId) => _guiches.Any(g => g.Id == guicheId);

    public string? CodigoDoGuicho(Guid guicheId)
        => _guiches.FirstOrDefault(g => g.Id == guicheId)?.Codigo;

    protected override void Apply(IDomainEvent e)
    {
        if (e is SetorCriado c)
        {
            Id = c.SetorId;
            Nome = c.Nome;
            Endereco = c.Endereco;
            _guiches.AddRange(c.Guiches);
        }
    }
}
