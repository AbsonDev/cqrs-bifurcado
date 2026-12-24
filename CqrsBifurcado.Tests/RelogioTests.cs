using CqrsBifurcado.Domain;
using Xunit;

namespace CqrsBifurcado.Tests;

/// <summary>
/// Tests temporais com relógio fake fixo: nenhum dorme (sem Task.Delay/Thread.Sleep),
/// o tempo é controlado pelo FakeClock e pelos params agora/limite.
/// </summary>
public sealed class RelogioTests
{
    private sealed class FakeClock : IClock
    {
        public DateTime Fixo { get; set; } = new DateTime(2026, 12, 24, 10, 0, 0, DateTimeKind.Utc);
        public DateTime Agora() => Fixo;
    }

    private static Senha SenhaChamada(FakeClock fake, Guid setor, Guid guiche)
    {
        var senha = Senha.Emitir(setor, Prioridade.Normal, 1, relogio: fake);
        senha.Chamar(guiche, fake);
        return senha;
    }

    // ---------- timeout de chamada ----------

    [Fact]
    public void Timeout_DentroDoLimite_NaoRetornaNemCancela()
    {
        var fake = new FakeClock();
        var senha = SenhaChamada(fake, Guid.NewGuid(), Guid.NewGuid());
        var antes = senha.Changes.Count;

        senha.VerificarTimeout(fake.Fixo.AddSeconds(29), TimeSpan.FromSeconds(30), 2);

        Assert.Equal(antes, senha.Changes.Count);
        Assert.Equal(SenhaStatus.Chamada, senha.Status);
    }

    [Fact]
    public void Timeout_EstouraLimite_VoltaAFilaRechamadaIncrementa()
    {
        var fake = new FakeClock();
        var senha = SenhaChamada(fake, Guid.NewGuid(), Guid.NewGuid());
        var antes = senha.Changes.Count;

        senha.VerificarTimeout(fake.Fixo.AddSeconds(31), TimeSpan.FromSeconds(30), 2);

        Assert.Equal(antes + 1, senha.Changes.Count);
        Assert.IsType<SenhaRetornouAFila>(senha.Changes[^1]);
        Assert.Equal(1, senha.ReChamadas);
        Assert.Equal(SenhaStatus.NaFila, senha.Status);
        Assert.Null(senha.GuicheChamada);
    }

    [Fact]
    public void Timeout_TresEstouros_CancelaNoTerceiroCiclo()
    {
        var fake = new FakeClock();
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();
        var senha = Senha.Emitir(setor, Prioridade.Normal, 1, relogio: fake);

        senha.Chamar(guiche, fake);                                    // chamada em T0
        fake.Fixo = fake.Fixo.AddSeconds(31);
        senha.VerificarTimeout(fake.Fixo, TimeSpan.FromSeconds(30), 2); // 1o retorno
        Assert.Equal(1, senha.ReChamadas);

        senha.Chamar(guiche, fake);                                    // rechamada T1
        fake.Fixo = fake.Fixo.AddSeconds(31);
        senha.VerificarTimeout(fake.Fixo, TimeSpan.FromSeconds(30), 2); // 2o retorno
        Assert.Equal(2, senha.ReChamadas);

        senha.Chamar(guiche, fake);                                    // rechamada T2
        fake.Fixo = fake.Fixo.AddSeconds(31);
        senha.VerificarTimeout(fake.Fixo, TimeSpan.FromSeconds(30), 2); // estoura: cancela

        Assert.Equal(SenhaStatus.Cancelada, senha.Status);
        var cancelado = Assert.IsType<SenhaCancelada>(senha.Changes[^1]);
        Assert.Equal("TimeoutAutoCancel", cancelado.Motivo);
        Assert.Equal(2, senha.ReChamadas);
    }

    [Fact]
    public void Timeout_CiclosMaximosConfiguravel_UmCicloCancela()
    {
        var fake = new FakeClock();
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();
        var senha = Senha.Emitir(setor, Prioridade.Normal, 1, relogio: fake);

        senha.Chamar(guiche, fake);
        fake.Fixo = fake.Fixo.AddSeconds(31);
        senha.VerificarTimeout(fake.Fixo, TimeSpan.FromSeconds(30), 1); // 1o retorno (permitido)
        Assert.Equal(1, senha.ReChamadas);

        senha.Chamar(guiche, fake);
        fake.Fixo = fake.Fixo.AddSeconds(31);
        senha.VerificarTimeout(fake.Fixo, TimeSpan.FromSeconds(30), 1); // estoura no 2o

        Assert.Equal(SenhaStatus.Cancelada, senha.Status);
        Assert.Equal("TimeoutAutoCancel", Assert.IsType<SenhaCancelada>(senha.Changes[^1]).Motivo);
    }

    [Fact]
    public void Timeout_SenhaNaoChamada_Ignora()
    {
        var fake = new FakeClock();
        var senha = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1, relogio: fake);
        var antes = senha.Changes.Count;

        senha.VerificarTimeout(fake.Fixo.AddSeconds(999), TimeSpan.FromSeconds(30), 2);

        Assert.Equal(antes, senha.Changes.Count);
    }

    // ---------- sla de espera ----------

    [Fact]
    public void Sla_DentroDoTeto_NaoAlerta()
    {
        var fake = new FakeClock();
        var senha = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1, relogio: fake);
        var antes = senha.Changes.Count;

        senha.VerificarSla(fake.Fixo.AddSeconds(100), TimeSpan.FromSeconds(900));

        Assert.Equal(antes, senha.Changes.Count);
        Assert.False(senha.SlaAlertado);
    }

    [Fact]
    public void Sla_Estourado_AlertaUnico()
    {
        var fake = new FakeClock();
        var setor = Guid.NewGuid();
        var senha = Senha.Emitir(setor, Prioridade.Preferencial, 1, relogio: fake);
        var antes = senha.Changes.Count;

        senha.VerificarSla(fake.Fixo.AddSeconds(901), TimeSpan.FromSeconds(900));

        Assert.Equal(antes + 1, senha.Changes.Count);
        var alerta = Assert.IsType<AlertaSlaEstourado>(senha.Changes[^1]);
        Assert.Equal(setor, alerta.SetorId);
        Assert.Equal(Prioridade.Preferencial, alerta.Prioridade);
        Assert.True(senha.SlaAlertado);

        senha.VerificarSla(fake.Fixo.AddDays(1), TimeSpan.FromSeconds(900));
        Assert.Equal(antes + 1, senha.Changes.Count); // alerta único, sem segundo fato
    }

    [Fact]
    public void Sla_SenhaChamada_NaoAlerta()
    {
        var fake = new FakeClock();
        var senha = SenhaChamada(fake, Guid.NewGuid(), Guid.NewGuid());
        var antes = senha.Changes.Count;

        senha.VerificarSla(fake.Fixo.AddSeconds(9999), TimeSpan.FromSeconds(1));

        Assert.Equal(antes, senha.Changes.Count);
    }

    // ---------- seam: fatos carimbados pelo relógio injetado ----------

    [Fact]
    public void Fato_Emitida_CarimbaFakeClock()
    {
        var fake = new FakeClock();
        var senha = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 7, relogio: fake);

        var emitida = Assert.IsType<SenhaEmitida>(senha.Changes[0]);
        Assert.Equal(fake.Fixo, emitida.EmitidaEm);
        Assert.Equal(7, senha.Numero);
    }

    [Fact]
    public void Fato_Chamada_Desistencia_CarimbamFakeClock()
    {
        var fake = new FakeClock();
        var guiche = Guid.NewGuid();
        var senha = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1, relogio: fake);
        senha.Chamar(guiche, fake);

        Assert.Equal(fake.Fixo, Assert.IsType<SenhaChamada>(senha.Changes[^1]).ChamadaEm);

        senha.Desistir(fake);
        var cancelada = Assert.IsType<SenhaCancelada>(senha.Changes[^1]);
        Assert.Equal(fake.Fixo, cancelada.CanceladaEm);
        Assert.Equal("Desistencia", cancelada.Motivo);
    }

    // ---------- agendamento ----------

    [Fact]
    public void Agendamento_MarcarPassadoComFake_ThrowsInvalid()
    {
        var fake = new FakeClock();
        var passado = fake.Fixo.AddHours(-1);

        Assert.Throws<InvalidOperationException>(() => Agendamento.Marcar(Guid.NewGuid(), Guid.NewGuid(), passado, Guid.NewGuid(), relogio: fake));
    }

    [Fact]
    public void Agendamento_MarcarFuturoComFake_Ok()
    {
        var fake = new FakeClock();
        var ag = Agendamento.Marcar(Guid.NewGuid(), Guid.NewGuid(), fake.Fixo.AddHours(2), Guid.NewGuid(), relogio: fake);

        Assert.NotEmpty(ag.Changes);
        Assert.IsType<AgendamentoMarcado>(ag.Changes[0]);
    }

    [Fact]
    public void Agendamento_CancelarAntecedenciaDefault120_ForaThrowsRegra()
    {
        var fake = new FakeClock();
        var ag = Agendamento.Marcar(Guid.NewGuid(), Guid.NewGuid(), fake.Fixo.AddHours(3), Guid.NewGuid(), relogio: fake);
        var agora = fake.Fixo.AddMinutes(100); // antecedência 80min < 120

        var ex = Assert.Throws<RegraDeNegocioException>(() => ag.Cancelar(agora, true, 120));
        Assert.Contains("antecedência", ex.Message);
        Assert.Empty(ag.Changes.Skip(1));
    }

    [Fact]
    public void Agendamento_CancelarAntecedenciaConfiguravel60_Permite()
    {
        var fake = new FakeClock();
        var ag = Agendamento.Marcar(Guid.NewGuid(), Guid.NewGuid(), fake.Fixo.AddHours(3), Guid.NewGuid(), relogio: fake);
        var agora = fake.Fixo.AddMinutes(100); // antecedência 80min >= 60

        ag.Cancelar(agora, true, 60);

        Assert.IsType<AgendamentoCancelado>(ag.Changes[^1]);
    }

    [Fact]
    public void Agendamento_CancelarAntecedenciaExatamenteDefault_Permite()
    {
        var fake = new FakeClock();
        var ag = Agendamento.Marcar(Guid.NewGuid(), Guid.NewGuid(), fake.Fixo.AddHours(3), Guid.NewGuid(), relogio: fake);
        var agora = fake.Fixo.AddHours(1); // antecedência exatamente 120min

        ag.Cancelar(agora, true, 120);

        Assert.IsType<AgendamentoCancelado>(ag.Changes[^1]);
    }
}
