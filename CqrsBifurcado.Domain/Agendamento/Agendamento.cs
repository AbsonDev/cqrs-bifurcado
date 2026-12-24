namespace CqrsBifurcado.Domain;

/// <summary>
/// Aggregate root do agendamento (Q1): horário marcado com ciclo de vida próprio.
/// </summary>
public sealed class Agendamento : Aggregate
{
    public Guid UnidadeId { get; private set; }
    public Guid ClienteId { get; private set; }
    public DateTime DataHora { get; private set; }
    public Guid ServicoId { get; private set; }
    public AgendamentoStatus Status { get; private set; }

    public static Agendamento Marcar(Guid unidadeId, Guid clienteId, DateTime dataHora, Guid servicoId)
    {
        if (dataHora <= DateTime.UtcNow)
            throw new InvalidOperationException("Data/hora deve ser futura.");

        var ag = new Agendamento();
        ag.Emit(new AgendamentoMarcado(Guid.NewGuid(), unidadeId, clienteId, dataHora, servicoId));
        return ag;
    }

    public void Cancelar(DateTime agora, bool servicoAtivo)
    {
        if (!servicoAtivo)
            throw new RegraDeNegocioException("Serviço desativado ou inexistente.");

        if (Status is AgendamentoStatus.Cancelado or AgendamentoStatus.Atendido or AgendamentoStatus.NoShow)
            throw new RegraDeNegocioException("Agendamento não pode ser cancelado.");

        var antecedencia = DataHora - agora;
        if (antecedencia < TimeSpan.FromHours(2))
            throw new RegraDeNegocioException("Cancelamento fora da antecedência mínima de 2h.");

        Emit(new AgendamentoCancelado(Id, agora));
    }

    public void Atender(DateTime agora, bool servicoAtivo)
    {
        if (!servicoAtivo)
            throw new RegraDeNegocioException("Serviço desativado ou inexistente.");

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
                ClienteId = c.ClienteId;
                DataHora = c.DataHora;
                ServicoId = c.ServicoId;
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
