namespace CqrsBifurcado.Banco.Domain;

public sealed class SenhaBanco : AggregateBanco
{
    public Guid SetorId { get; private set; }
    public CategoriaBanco Categoria { get; private set; }
    public int Numero { get; private set; }
    public SenhaBancoStatus Status { get; private set; }
    public Guid? GuicheChamada { get; private set; }
    public DateTime EmitidaEm { get; private set; }
    public DateTime UltimaChamadaEm { get; private set; }
    public bool SlaAlertado { get; private set; }

    public static SenhaBanco Emitir(Guid setorId, CategoriaBanco categoria, int numero)
    {
        var senha = new SenhaBanco();
        senha.Emit(new SenhaBancoEmitida(Guid.NewGuid(), setorId, categoria, numero, DateTime.UtcNow));
        return senha;
    }

    public void Chamar(Guid guicheId)
    {
        if (Status != SenhaBancoStatus.NaFila)
            throw new RegraBancoException($"Senha {Numero} não está na fila.");

        Emit(new SenhaBancoChamada(Id, guicheId, DateTime.UtcNow));
    }

    public void IniciarAtendimento(Guid guicheId)
    {
        if (Status != SenhaBancoStatus.Chamada)
            throw new RegraBancoException($"Senha {Numero} não está chamada.");

        if (GuicheChamada != guicheId)
            throw new RegraBancoException("Comparecimento deve ser no guichê que chamou.");

        Emit(new AtendimentoBancoIniciado(Id, guicheId, DateTime.UtcNow));
    }

    public void Encerrar()
    {
        if (Status != SenhaBancoStatus.EmAtendimento)
            throw new RegraBancoException($"Senha {Numero} não está em atendimento.");

        Emit(new AtendimentoBancoEncerrado(Id, DateTime.UtcNow));
    }

    public void Desistir()
    {
        if (Status is not (SenhaBancoStatus.NaFila or SenhaBancoStatus.Chamada))
            throw new RegraBancoException($"Senha {Numero} não pode desistir agora.");

        Emit(new SenhaBancoCancelada(Id, DateTime.UtcNow));
    }

    public void VerificarSla(DateTime agora, TimeSpan teto)
    {
        if (Status != SenhaBancoStatus.NaFila) return;
        if (SlaAlertado) return;
        if (agora - EmitidaEm <= teto) return;

        Emit(new AlertaSlaRegulado(Id, Categoria, agora));
    }

    protected override void Apply(IBancoDomainEvent e)
    {
        switch (e)
        {
            case SenhaBancoEmitida c:
                Id = c.SenhaId;
                SetorId = c.SetorId;
                Categoria = c.Categoria;
                Numero = c.Numero;
                EmitidaEm = c.EmitidaEm;
                Status = SenhaBancoStatus.NaFila;
                break;

            case SenhaBancoChamada c:
                Status = SenhaBancoStatus.Chamada;
                GuicheChamada = c.GuicheId;
                UltimaChamadaEm = c.ChamadaEm;
                break;

            case AtendimentoBancoIniciado:
                Status = SenhaBancoStatus.EmAtendimento;
                break;

            case AtendimentoBancoEncerrado:
                Status = SenhaBancoStatus.Finalizada;
                GuicheChamada = null;
                break;

            case SenhaBancoCancelada:
                Status = SenhaBancoStatus.Cancelada;
                GuicheChamada = null;
                break;

            case AlertaSlaRegulado:
                SlaAlertado = true;
                break;
        }
    }
}
