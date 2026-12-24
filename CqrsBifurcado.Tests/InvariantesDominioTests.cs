using CqrsBifurcado.Domain;
using CqrsBifurcado.Infrastructure;
using Xunit;

namespace CqrsBifurcado.Tests;

/// <summary>
/// Invariantes do candidato #1 migradas para o domínio: cada guard aqui rejeita antes do emit.
/// Se o guard for removido, estes testes falham (deletion-proof).
/// </summary>
public sealed class InvariantesDominioTests
{
    private static FilaDeAtendimento Fila(ISenhaRepository senhas, IAgendamentoRepository agenda, int precedencia = 15)
        => new(senhas, agenda, new List<Prioridade> { Prioridade.Preferencial, Prioridade.Normal }, precedencia);

    private static (InMemoryEventStore Store, EventSourcedSenhaRepository Senhas, EventSourcedAgendamentoRepository Agenda) Repos(string tenant)
    {
        var store = new InMemoryEventStore();
        var ctx = new FakeTenant(tenant);
        return (store, new EventSourcedSenhaRepository(store, ctx), new EventSourcedAgendamentoRepository(store, ctx));
    }

    // ---------- inv9: guichê ocupado ----------

    [Fact]
    public async Task Inv9_GuicheOcupado_ThrowsAntesDaChamada()
    {
        var (_, senhas, agenda) = Repos($"inv9a-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();

        var senha = Senha.Emitir(setor, Prioridade.Normal, 1);
        await senhas.SaveAsync(senha);
        var viva = await senhas.GetAsync(senha.Id);
        viva!.Chamar(guiche);
        await senhas.SaveAsync(viva);

        var ex = await Assert.ThrowsAsync<RegraDeNegocioException>(() => fila.GarantirGuicheLivre(guiche, default));
        Assert.Contains("Guichê ocupado", ex.Message);
    }

    [Fact]
    public async Task Inv9_GuicheLivre_NaoThrows()
    {
        var (_, senhas, agenda) = Repos($"inv9b-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();

        var senha = Senha.Emitir(setor, Prioridade.Normal, 1);
        await senhas.SaveAsync(senha);

        await fila.GarantirGuicheLivre(guiche, default);
    }

    [Fact]
    public async Task Inv9_Desistencia_LiberaOGuiche()
    {
        var (_, senhas, agenda) = Repos($"inv9c-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();

        var senha = Senha.Emitir(setor, Prioridade.Normal, 1);
        await senhas.SaveAsync(senha);
        var viva = await senhas.GetAsync(senha.Id);
        viva!.Chamar(guiche);
        await senhas.SaveAsync(viva);

        var chamada = await senhas.GetAsync(senha.Id);
        chamada!.Desistir();
        await senhas.SaveAsync(chamada);

        await fila.GarantirGuicheLivre(guiche, default);
    }

    [Fact]
    public async Task Inv9_Encerramento_LiberaOGuiche()
    {
        var (_, senhas, agenda) = Repos($"inv9d-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();

        var senha = Senha.Emitir(setor, Prioridade.Normal, 1);
        await senhas.SaveAsync(senha);
        var viva = await senhas.GetAsync(senha.Id);
        viva!.Chamar(guiche);
        await senhas.SaveAsync(viva);

        var chamada = await senhas.GetAsync(senha.Id);
        chamada!.IniciarAtendimento(guiche);
        await senhas.SaveAsync(chamada);

        var atendimento = await senhas.GetAsync(senha.Id);
        atendimento!.Encerrar();
        await senhas.SaveAsync(atendimento);

        await fila.GarantirGuicheLivre(guiche, default);
    }

    // ---------- inv10: limite de transferências ----------

    [Fact]
    public async Task Inv10_TerceiroSalto_ThrowsAntesDoEmit()
    {
        var (_, senhas, agenda) = Repos($"inv10a-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);

        var raiz = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1);
        await senhas.SaveAsync(raiz);
        var segunda = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1, vinculadaA: raiz.Id);
        await senhas.SaveAsync(segunda);
        var terceira = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1, vinculadaA: segunda.Id);
        await senhas.SaveAsync(terceira);

        var ex = await Assert.ThrowsAsync<RegraDeNegocioException>(() => fila.GarantirLimiteTransferencias(terceira.Id, default));
        Assert.Contains("Limite de transferências", ex.Message);
    }

    [Fact]
    public async Task Inv10_SegundoSalto_Permitido()
    {
        var (_, senhas, agenda) = Repos($"inv10b-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);

        var raiz = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1);
        await senhas.SaveAsync(raiz);
        var segunda = Senha.Emitir(Guid.NewGuid(), Prioridade.Normal, 1, vinculadaA: raiz.Id);
        await senhas.SaveAsync(segunda);

        await fila.GarantirLimiteTransferencias(segunda.Id, default);
        await fila.GarantirLimiteTransferencias(raiz.Id, default);
    }

    // ---------- inv12: exclusividade guichê/atendente ----------

    [Fact]
    public void Inv12_GuicheComOutroAtendente_ThrowsAntesDaAlocacao()
    {
        var setor = Guid.NewGuid();
        var guiche = Guid.NewGuid();
        var a1 = Atendente.Cadastrar(setor, "Um");
        var a2 = Atendente.Cadastrar(setor, "Dois");
        a1.Alocar(guiche);

        Assert.Throws<RegraDeNegocioException>(() => Atendente.ValidarGuicheExclusivo(new[] { a1, a2 }, guiche, a2.Id));
        Atendente.ValidarGuicheExclusivo(new[] { a1, a2 }, guiche, a1.Id);
    }

    [Fact]
    public void Inv12_AtendenteSoPodeUmGuiche()
    {
        var setor = Guid.NewGuid();
        var a = Atendente.Cadastrar(setor, "Um");
        a.Alocar(Guid.NewGuid());
        Assert.Throws<RegraDeNegocioException>(() => a.Alocar(Guid.NewGuid()));
    }

    // ---------- servico-ativo: guard no aggregate ----------

    private static Agendamento AgendamentoMarcado(Guid unidade)
    {
        var ag = Agendamento.Marcar(unidade, Guid.NewGuid(), DateTime.UtcNow.AddHours(3), Guid.NewGuid());
        return ag;
    }

    [Fact]
    public void ServicoInativo_Atender_ThrowsAntesDoEmit()
    {
        var ag = AgendamentoMarcado(Guid.NewGuid());
        var ex = Assert.Throws<RegraDeNegocioException>(() => ag.Atender(DateTime.UtcNow, servicoAtivo: false));
        Assert.Contains("Serviço desativado", ex.Message);
        Assert.Single(ag.Changes);
        Assert.IsType<AgendamentoMarcado>(ag.Changes[0]);
    }

    [Fact]
    public void ServicoInativo_Cancelar_ThrowsAntesDoEmit()
    {
        var ag = AgendamentoMarcado(Guid.NewGuid());
        var ex = Assert.Throws<RegraDeNegocioException>(() => ag.Cancelar(DateTime.UtcNow, servicoAtivo: false, 120));
        Assert.Contains("Serviço desativado", ex.Message);
        Assert.Single(ag.Changes);
        Assert.IsType<AgendamentoMarcado>(ag.Changes[0]);
    }

    [Fact]
    public void ServicoAtivo_Atender_Emite()
    {
        var ag = AgendamentoMarcado(Guid.NewGuid());
        ag.Atender(DateTime.UtcNow, servicoAtivo: true);
        Assert.NotEmpty(ag.Changes);
    }

    [Fact]
    public void ServicoAtivo_CancelarForaAntecedencia_ThrowsRegra()
    {
        var unidade = Guid.NewGuid();
        var ag = Agendamento.Marcar(unidade, Guid.NewGuid(), DateTime.UtcNow.AddMinutes(30), Guid.NewGuid());
        var ex = Assert.Throws<RegraDeNegocioException>(() => ag.Cancelar(DateTime.UtcNow, servicoAtivo: true, 120));
        Assert.Contains("antecedência", ex.Message);
    }

    // ---------- precedência agendado devido ----------

    [Fact]
    public async Task Precedencia_AgendadoDevidoNaJanela_ThrowsAntesDaChamada()
    {
        var (store, senhas, agenda) = Repos($"prec1-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda);
        var setor = Guid.NewGuid();
        var agora = DateTime.UtcNow;

        var ag = Agendamento.Marcar(setor, Guid.NewGuid(), agora.AddMinutes(5), Guid.NewGuid());
        await agenda.SaveAsync(ag);

        var ex = await Assert.ThrowsAsync<RegraDeNegocioException>(() => fila.GarantirSemAgendadoDevido(setor, agora, default));
        Assert.Contains("Aguardar agendado", ex.Message);
    }

    [Fact]
    public async Task Precedencia_AgendadoForaDaJanela_PermiteChamar()
    {
        var (store, senhas, agenda) = Repos($"prec2-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda, precedencia: 15);
        var setor = Guid.NewGuid();
        var agora = DateTime.UtcNow;

        var ag = Agendamento.Marcar(setor, Guid.NewGuid(), agora.AddMinutes(40), Guid.NewGuid());
        await agenda.SaveAsync(ag);

        await fila.GarantirSemAgendadoDevido(setor, agora, default);
    }

    [Fact]
    public async Task Precedencia_JanelaConfiguravel_AgendadoDentroThrows()
    {
        var (store, senhas, agenda) = Repos($"prec3-{Guid.NewGuid():N}");
        var fila = Fila(senhas, agenda, precedencia: 60);
        var setor = Guid.NewGuid();
        var agora = DateTime.UtcNow;

        var ag = Agendamento.Marcar(setor, Guid.NewGuid(), agora.AddMinutes(40), Guid.NewGuid());
        await agenda.SaveAsync(ag);

        await Assert.ThrowsAsync<RegraDeNegocioException>(() => fila.GarantirSemAgendadoDevido(setor, agora, default));
    }
}
