namespace CqrsBifurcado.Domain;

/// <summary>
/// Aggregate root do agendamento (Q1): horário marcado com ciclo de vida próprio.
/// </summary>
public sealed class Agendamento : Aggregate
{
    public Guid UnidadeId { get; private set; }
    public string ClienteEmail { get; private set; } = null!;
    public DateTime DataHora { get; private set; }
    public string Servico { get; private set; } = string.Empty;
    public AgendamentoStatus Status { get; private set; }

    public static Agendamento Marcar(Guid unidadeId, string clienteEmail, DateTime dataHora, string servico)
    {
        if (string.IsNullOrWhiteSpace(clienteEmail) || !clienteEmail.Contains('@'))
            throw new InvalidOperationException("Email do cliente inválido.");

        if (dataHora <= DateTime.UtcNow)
            throw new InvalidOperationException("Data/hora deve ser futura.");

        var ag = new Agendamento();
        ag.Emit(new AgendamentoMarcado(Guid.NewGuid(), unidadeId, clienteEmail.Trim(), dataHora, servico?.Trim() ?? string.Empty));
        return ag;
    }

    public void Cancelar(DateTime agora)
    {
        if (Status is AgendamentoStatus.Cancelado or AgendamentoStatus.Atendido or AgendamentoStatus.NoShow)
            throw new RegraDeNegocioException("Agendamento não pode ser cancelado.");

        var antecedencia = DataHora - agora;
        if (antecedencia < TimeSpan.FromHours(2))
            throw new RegraDeNegocioException("Cancelamento fora da antecedência mínima de 2h.");

        Emit(new AgendamentoCancelado(Id, agora));
    }

    public void Atender(DateTime agora)
    {
        if (Status is not (AgendamentoStatus.Marcado or AgendamentoStatus.Confirmado))
            throw new RegraDeNegocioException("Agendamento não pode ser atendido.");

        Emit(new AgendamentoAtendido(Id, agora));
    }

    protected override void Apply(IDomainEvent e)
    {
        switch (e)
        {
            case AgendamentoMarcado c:
                Id = c.AgendamentoId;
                UnidadeId = c.UnidadeId;
                ClienteEmail = c.ClienteEmail;
                DataHora = c.DataHora;
                Servico = c.Servico;
                Status = AgendamentoStatus.Marcado;
                break;

            case AgendamentoCancelado:
                Status = AgendamentoStatus.Cancelado;
                break;

            case AgendamentoNoShow:
                Status = AgendamentoStatus.NoShow;
                break;

            case AgendamentoAtendido:
                Status = AgendamentoStatus.Atendido;
                break;
        }
    }
}
