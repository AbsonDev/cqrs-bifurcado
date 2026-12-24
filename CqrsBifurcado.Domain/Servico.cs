namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root do catálogo: serviço da unidade (exame, consulta...).</summary>
public sealed class Servico : Aggregate
{
    public Guid UnidadeId { get; private set; }
    public string Nome { get; private set; } = null!;
    public int DuracaoMinutos { get; private set; }

    public static Servico Cadastrar(Guid unidadeId, string nome, int duracaoMinutos)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new InvalidOperationException("Nome do serviço é obrigatório.");
        if (duracaoMinutos <= 0)
            throw new InvalidOperationException("Duração inválida.");

        var servico = new Servico();
        servico.Emit(new ServicoCadastrado(Guid.NewGuid(), unidadeId, nome.Trim(), duracaoMinutos));
        return servico;
    }

    protected override void Apply(IDomainEvent e)
    {
        if (e is ServicoCadastrado c)
        {
            Id = c.ServicoId;
            UnidadeId = c.UnidadeId;
            Nome = c.Nome;
            DuracaoMinutos = c.DuracaoMinutos;
        }
    }
}
