namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root event-sourced: ciclo de vida da senha.</summary>
public sealed class Senha : Aggregate
{
    public Guid SetorId { get; private set; }
    public Categoria Categoria { get; private set; }
    public int Numero { get; private set; }
    public Guid? VinculadaA { get; private set; }
    public SenhaStatus Status { get; private set; }
    public Guid? GuicheChamada { get; private set; }
    public DateTime EmitidaEm { get; private set; }

    public static Senha Emitir(Guid setorId, Categoria categoria, int numero, Guid? vinculadaA = null)
    {
        var senha = new Senha();
        senha.Emit(new SenhaEmitida(Guid.NewGuid(), setorId, categoria, numero, vinculadaA, DateTime.UtcNow));
        return senha;
    }

    public void Chamar(Guid guicheId)
    {
        if (Status != SenhaStatus.NaFila)
            throw new InvalidOperationException($"Senha {Numero} não está na fila.");

        Emit(new SenhaChamada(Id, guicheId, DateTime.UtcNow));
    }

    public void IniciarAtendimento(Guid guicheId)
    {
        if (Status != SenhaStatus.Chamada)
            throw new InvalidOperationException($"Senha {Numero} não está chamada.");

        if (GuicheChamada != guicheId)
            throw new InvalidOperationException("Comparecimento deve ser no guichê que chamou.");

        Emit(new AtendimentoIniciado(Id, guicheId, DateTime.UtcNow));
    }

    public void Encerrar()
    {
        if (Status != SenhaStatus.EmAtendimento)
            throw new InvalidOperationException($"Senha {Numero} não está em atendimento.");

        Emit(new AtendimentoEncerrado(Id, DateTime.UtcNow));
    }

    public void Transferir(Guid setorDestino)
    {
        if (Status != SenhaStatus.EmAtendimento)
            throw new InvalidOperationException($"Senha {Numero} não está em atendimento.");

        Emit(new AtendimentoEncerrado(Id, DateTime.UtcNow));
        Emit(new SenhaTransferida(Id, setorDestino, DateTime.UtcNow));
    }

    public void Desistir()
    {
        if (Status is not (SenhaStatus.NaFila or SenhaStatus.Chamada))
            throw new InvalidOperationException($"Senha {Numero} não pode desistir agora.");

        Emit(new SenhaCancelada(Id, DateTime.UtcNow));
    }

    protected override void Apply(IDomainEvent e)
    {
        switch (e)
        {
            case SenhaEmitida c:
                Id = c.SenhaId;
                SetorId = c.SetorId;
                Categoria = c.Categoria;
                Numero = c.Numero;
                VinculadaA = c.VinculadaA;
                EmitidaEm = c.EmitidaEm;
                Status = SenhaStatus.NaFila;
                break;

            case SenhaChamada c:
                Status = SenhaStatus.Chamada;
                GuicheChamada = c.GuicheId;
                break;

            case AtendimentoIniciado:
                Status = SenhaStatus.EmAtendimento;
                break;

            case AtendimentoEncerrado:
                Status = SenhaStatus.Finalizada;
                GuicheChamada = null;
                break;

            case SenhaCancelada:
                Status = SenhaStatus.Cancelada;
                GuicheChamada = null;
                break;
        }
    }
}
