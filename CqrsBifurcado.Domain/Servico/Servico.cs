namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root do catálogo: serviço da unidade (exame, consulta...).</summary>
public sealed class Servico : Aggregate
{
    public Guid UnidadeId { get; private set; }
    public string Nome { get; private set; } = null!;
    public int DuracaoMinutos { get; private set; }
    public string Especialidade { get; private set; } = string.Empty;
    public string Sala { get; private set; } = string.Empty;
    public string Categoria { get; private set; } = string.Empty;
    public bool Ativo { get; private set; }

    public static Servico Cadastrar(Guid unidadeId, string nome, int duracaoMinutos, string especialidade, string sala, string categoria)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do serviço é obrigatório.");
        if (duracaoMinutos <= 0)
            throw new InvalidOperationException("Duração inválida.");

        var servico = new Servico();
        servico.Emit(new ServicoCadastrado(Guid.NewGuid(), unidadeId, nome.Trim(), duracaoMinutos, especialidade?.Trim() ?? string.Empty, sala?.Trim() ?? string.Empty, categoria?.Trim() ?? string.Empty));
        return servico;
    }

    public void Editar(string nome, int duracaoMinutos, string especialidade, string sala, string categoria)
    {
        if (!Ativo)
            throw new RegraDeNegocioException("Serviço desativado não pode ser editado.");
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do serviço é obrigatório.");
        if (duracaoMinutos <= 0)
            throw new InvalidOperationException("Duração inválida.");

        Emit(new ServicoEditado(Id, nome.Trim(), duracaoMinutos, especialidade?.Trim() ?? string.Empty, sala?.Trim() ?? string.Empty, categoria?.Trim() ?? string.Empty));
    }

    public void Desativar()
    {
        if (!Ativo)
            throw new RegraDeNegocioException("Serviço já desativado.");

        Emit(new ServicoDesativado(Id));
    }

    public void Reativar()
    {
        if (Ativo)
            throw new RegraDeNegocioException("Serviço já está ativo.");

        Emit(new ServicoReativado(Id));
    }

    protected override void Apply(IDomainEvent e)
    {
        switch (e)
        {
            case ServicoCadastrado c:
                Id = c.ServicoId;
                UnidadeId = c.UnidadeId;
                Nome = c.Nome;
                DuracaoMinutos = c.DuracaoMinutos;
                Especialidade = c.Especialidade;
                Sala = c.Sala;
                Categoria = c.Categoria;
                Ativo = true;
                break;

            case ServicoEditado c:
                Nome = c.Nome;
                DuracaoMinutos = c.DuracaoMinutos;
                Especialidade = c.Especialidade;
                Sala = c.Sala;
                Categoria = c.Categoria;
                break;

            case ServicoDesativado:
                Ativo = false;
                break;

            case ServicoReativado:
                Ativo = true;
                break;
        }
    }
}
