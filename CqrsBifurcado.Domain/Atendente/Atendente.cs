namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root: atendente do setor.</summary>
public sealed class Atendente : Aggregate
{
    public Guid SetorId { get; private set; }
    public string Nome { get; private set; } = null!;
    public Guid? GuicheId { get; private set; }
    public IReadOnlyList<Turno> Turnos => _turnos;

    private readonly List<Turno> _turnos = new();

    /// <summary>
    /// inv12: guichê com no máximo um atendente por vez — regra sobre o conjunto de atendentes
    /// (AtendenteAlocado/AtendenteDesalocado mantêm o lado atendente no aggregate).
    /// </summary>
    public static void ValidarGuicheExclusivo(IReadOnlyList<Atendente> todos, Guid guicheId, Guid excetoId)
    {
        if (todos.Any(a => a.GuicheId == guicheId && a.Id != excetoId))
            throw new RegraDeNegocioException("Guichê já possui atendente.");
    }

    public static Atendente Cadastrar(Guid setorId, string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do atendente é obrigatório.");

        var atendente = new Atendente();
        atendente.Emit(new AtendenteCadastrado(Guid.NewGuid(), setorId, nome.Trim()));
        return atendente;
    }

    public void Alocar(Guid guicheId)
    {
        if (GuicheId.HasValue)
            throw new RegraDeNegocioException("Atendente já está alocado a um guichê.");

        Emit(new AtendenteAlocado(Id, guicheId));
    }

    public void Desalocar()
    {
        if (!GuicheId.HasValue)
            throw new RegraDeNegocioException("Atendente não está alocado.");

        Emit(new AtendenteDesalocado(Id));
    }

    public void Escalar(Turno turno)
    {
        if (_turnos.Contains(turno))
            throw new RegraDeNegocioException($"Atendente já está escalado no turno {turno}.");

        Emit(new AtendenteEscalado(Id, turno));
    }

    public void Desescalar(Turno turno)
    {
        if (!_turnos.Contains(turno))
            throw new RegraDeNegocioException($"Atendente não está escalado no turno {turno}.");

        Emit(new AtendenteDesescalado(Id, turno));
    }

    protected override void Apply(IDomainEvent e)
    {
        switch (e)
        {
            case AtendenteCadastrado c:
                Id = c.AtendenteId;
                SetorId = c.SetorId;
                Nome = c.Nome;
                break;

            case AtendenteAlocado c:
                GuicheId = c.GuicheId;
                break;

            case AtendenteDesalocado:
                GuicheId = null;
                break;

            case AtendenteEscalado c:
                if (!_turnos.Contains(c.Turno)) _turnos.Add(c.Turno);
                break;

            case AtendenteDesescalado c:
                _turnos.Remove(c.Turno);
                break;
        }
    }
}
