namespace CqrsBifurcado.Domain;

/// <summary>Aggregate root event-sourced: ciclo de vida da senha.</summary>
public sealed class Senha : Aggregate, ISenhaOrdenavel
{
    public Guid SetorId { get; private set; }
    public Prioridade Prioridade { get; private set; }
    public int Numero { get; private set; }
    public Guid? VinculadaA { get; private set; }
    public SenhaStatus Status { get; private set; }
    public Guid? GuicheChamada { get; private set; }
    public Guid? GuicheAtendimento { get; private set; }
    public DateTime EmitidaEm { get; private set; }
    public DateTime UltimaChamadaEm { get; private set; }
    public int ReChamadas { get; private set; }
    public bool SlaAlertado { get; private set; }

    public static Senha Emitir(Guid setorId, Prioridade prioridade, int numero, Guid? vinculadaA = null, IClock? relogio = null)
    {
        var senha = new Senha();
        senha.Emit(new SenhaEmitida(Guid.NewGuid(), setorId, prioridade, numero, vinculadaA, Relogio.AgoraDe(relogio)));
        return senha;
    }

    public void Chamar(Guid guicheId, IClock? relogio = null)
    {
        if (Status != SenhaStatus.NaFila)
            throw new RegraDeNegocioException($"Senha {Numero} não está na fila.");

        Emit(new SenhaChamada(Id, guicheId, Relogio.AgoraDe(relogio)));
    }

    public void IniciarAtendimento(Guid guicheId, IClock? relogio = null)
    {
        if (Status != SenhaStatus.Chamada)
            throw new RegraDeNegocioException($"Senha {Numero} não está chamada.");

        if (GuicheChamada != guicheId)
            throw new RegraDeNegocioException("Comparecimento deve ser no guichê que chamou.");

        Emit(new AtendimentoIniciado(Id, guicheId, Relogio.AgoraDe(relogio)));
    }

    public void Encerrar(IClock? relogio = null)
    {
        if (Status != SenhaStatus.EmAtendimento)
            throw new RegraDeNegocioException($"Senha {Numero} não está em atendimento.");

        Emit(new AtendimentoEncerrado(Id, Relogio.AgoraDe(relogio)));
    }

    public void Transferir(Guid setorDestino, IClock? relogio = null)
    {
        if (Status != SenhaStatus.EmAtendimento)
            throw new RegraDeNegocioException($"Senha {Numero} não está em atendimento.");

        var agora = Relogio.AgoraDe(relogio);
        Emit(new AtendimentoEncerrado(Id, agora));
        Emit(new SenhaTransferida(Id, setorDestino, agora));
    }

    public void Desistir(IClock? relogio = null)
    {
        if (Status is not (SenhaStatus.NaFila or SenhaStatus.Chamada))
            throw new RegraDeNegocioException($"Senha {Numero} não pode desistir agora.");

        Emit(new SenhaCancelada(Id, Relogio.AgoraDe(relogio), Motivo: "Desistencia"));
    }

    /// <summary>Timeout de chamada: sem comparecimento, volta pra fila (até o limite de ciclos).</summary>
    public void VerificarTimeout(DateTime agora, TimeSpan limite, int ciclosMaximosRechamadas)
    {
        if (Status != SenhaStatus.Chamada) return;
        if (agora - UltimaChamadaEm <= limite) return;

        var proximoCiclo = ReChamadas + 1;
        if (proximoCiclo > ciclosMaximosRechamadas)
        {
            Emit(new SenhaCancelada(Id, agora, Motivo: "TimeoutAutoCancel"));
            return;
        }

        Emit(new SenhaRetornouAFila(Id, agora));
    }

    /// <summary>SLA de espera: alerta único enquanto a senha espera além do teto da prioridade.</summary>
    public void VerificarSla(DateTime agora, TimeSpan sla)
    {
        if (Status != SenhaStatus.NaFila) return;
        if (SlaAlertado) return;
        if (agora - EmitidaEm <= sla) return;

        Emit(new AlertaSlaEstourado(Id, SetorId, Prioridade, agora));
    }

    protected override void Apply(IDomainEvent e)
    {
        switch (e)
        {
            case SenhaEmitida c:
                Id = c.SenhaId;
                SetorId = c.SetorId;
                Prioridade = c.Prioridade;
                Numero = c.Numero;
                VinculadaA = c.VinculadaA;
                EmitidaEm = c.EmitidaEm;
                Status = SenhaStatus.NaFila;
                break;

            case SenhaChamada c:
                Status = SenhaStatus.Chamada;
                GuicheChamada = c.GuicheId;
                UltimaChamadaEm = c.ChamadaEm;
                break;

            case AtendimentoIniciado c:
                Status = SenhaStatus.EmAtendimento;
                GuicheAtendimento = c.GuicheId;
                break;

            case AtendimentoEncerrado:
                Status = SenhaStatus.Finalizada;
                GuicheChamada = null;
                GuicheAtendimento = null;
                break;

            case SenhaCancelada:
                Status = SenhaStatus.Cancelada;
                GuicheChamada = null;
                break;

            case SenhaRetornouAFila:
                Status = SenhaStatus.NaFila;
                GuicheChamada = null;
                ReChamadas++;
                break;

            case AlertaSlaEstourado:
                SlaAlertado = true;
                break;
        }
    }
}
