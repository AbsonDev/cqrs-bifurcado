using System.Reflection;
using CqrsBifurcado.Domain;
using CqrsBifurcado.Infrastructure;
using Xunit;

namespace CqrsBifurcado.Tests;

/// <summary>Varredura no-show: DevidosPassados + MarcarNoShow guardam antes do emit (deletion-proof).</summary>
public sealed class NoShowVarreduraTests
{
    private static (InMemoryEventStore Store, EventSourcedAgendamentoRepository Agenda) Repos(string tenant)
    {
        var store = new InMemoryEventStore();
        return (store, new EventSourcedAgendamentoRepository(store, new FakeTenant(tenant)));
    }

    private static Agendamento Marcado(Guid unidade, DateTime dataHora)
        => Agendamento.Marcar(unidade, Guid.NewGuid(), dataHora, Guid.NewGuid());

    private sealed class RelogioFixo : IClock
    {
        private readonly DateTime _fixo;
        public RelogioFixo(DateTime fixo) => _fixo = fixo;
        public DateTime Agora() => _fixo;
    }

    // le o bucket privado do reindex: pin direto da adicao/remocao, sem seam em producao
    private static List<Guid> BucketAtivos(string tenant, Guid unidadeId)
    {
        var campo = typeof(EventSourcedAgendamentoRepository).GetField("_ativosPorUnidade", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("bucket nao encontrado");
        var dict = (Dictionary<string, List<Guid>>)campo.GetValue(null)!;
        return dict.TryGetValue(tenant + "|" + unidadeId, out var lista) ? lista : new List<Guid>();
    }

    [Fact]
    public async Task DevidosPassados_SoMarcadoAlemDaGrace()
    {
        var (_, agenda) = Repos($"noshow1-{Guid.NewGuid():N}");
        var unidade = Guid.NewGuid();
        var baseHora = DateTime.UtcNow.AddHours(1);
        var grace = TimeSpan.FromMinutes(15);

        var alem = Marcado(unidade, baseHora.AddMinutes(10));
        await agenda.SaveAsync(alem);

        var dentroDaJanela = Marcado(unidade, baseHora.AddMinutes(50));
        await agenda.SaveAsync(dentroDaJanela);

        var exatoNaBorda = Marcado(unidade, baseHora.AddMinutes(100));
        await agenda.SaveAsync(exatoNaBorda);

        var cancelado = Marcado(unidade, baseHora.AddMinutes(200));
        cancelado.Cancelar(DateTime.UtcNow, servicoAtivo: true, cancelamentoAntecedenciaMinutos: 120);
        await agenda.SaveAsync(cancelado);

        var agora = baseHora.AddMinutes(30); // alem: 20min decorridos > grace 15
        var devidos = await agenda.DevidosPassados(agora, grace);
        Assert.Contains(alem.Id, devidos.Select(a => a.Id));

        agora = baseHora.AddMinutes(60); // dentro: 10min decorridos < grace
        devidos = await agenda.DevidosPassados(agora, grace);
        Assert.DoesNotContain(dentroDaJanela.Id, devidos.Select(a => a.Id));

        agora = baseHora.AddMinutes(115); // borda exata: 15min decorridos == grace, ainda nao alem
        devidos = await agenda.DevidosPassados(agora, grace);
        Assert.DoesNotContain(exatoNaBorda.Id, devidos.Select(a => a.Id));

        Assert.DoesNotContain(cancelado.Id, devidos.Select(a => a.Id));
    }

    [Fact]
    public async Task DevidosPassados_TenantScope()
    {
        var store = new InMemoryEventStore();
        var repoA = new EventSourcedAgendamentoRepository(store, new FakeTenant("alfa"));
        var repoB = new EventSourcedAgendamentoRepository(store, new FakeTenant("beta"));
        var baseHora = DateTime.UtcNow.AddHours(1);

        var agA = Marcado(Guid.NewGuid(), baseHora.AddMinutes(10));
        await repoA.SaveAsync(agA);

        var agora = baseHora.AddMinutes(30);
        var devidosA = await repoA.DevidosPassados(agora, TimeSpan.FromMinutes(15));
        Assert.Contains(agA.Id, devidosA.Select(a => a.Id));
        var devidosB = await repoB.DevidosPassados(agora, TimeSpan.FromMinutes(15));
        Assert.Empty(devidosB);
    }

    [Fact]
    public async Task DevidosPassados_CanceladoPassadoAlemGrace_ExcluidoEBucketLiberado()
    {
        var tenant = $"noshow5-{Guid.NewGuid():N}";
        var (_, agenda) = Repos(tenant);
        var unidade = Guid.NewGuid();
        var fake = new RelogioFixo(DateTime.UtcNow.AddHours(-6));
        var dataPassada = fake.Agora().AddHours(1); // already past beyond grace on the real clock

        var ag = Agendamento.Marcar(unidade, Guid.NewGuid(), dataPassada, Guid.NewGuid(), relogio: fake);
        await agenda.SaveAsync(ag);
        Assert.Equal(1, await agenda.ContarAtivosNoHorario(unidade, dataPassada));
        Assert.Contains(ag.Id, BucketAtivos(tenant, unidade));

        ag.Cancelar(fake.Agora().AddMinutes(30), servicoAtivo: true, cancelamentoAntecedenciaMinutos: 15);
        await agenda.SaveAsync(ag);

        Assert.Equal(0, await agenda.ContarAtivosNoHorario(unidade, dataPassada));
        Assert.DoesNotContain(ag.Id, BucketAtivos(tenant, unidade));

        var devidos = await agenda.DevidosPassados(DateTime.UtcNow, TimeSpan.FromMinutes(15));
        Assert.DoesNotContain(ag.Id, devidos.Select(a => a.Id));
    }

    [Fact]
    public void MarcarNoShow_EmiteEFechaStatus()
    {
        var ag = Marcado(Guid.NewGuid(), DateTime.UtcNow.AddHours(3));
        var agora = DateTime.UtcNow.AddHours(4);
        ag.MarcarNoShow(agora);

        Assert.IsType<AgendamentoNoShow>(ag.Changes[1]);
        Assert.Equal(AgendamentoStatus.NoShow, ag.Status);
        var fato = (AgendamentoNoShow)ag.Changes[1];
        Assert.Equal(agora, fato.Em);
    }

    [Fact]
    public async Task MarcarNoShow_NaoMarcado_ThrowsAntesDoEmit()
    {
        var tenant = $"noshow2-{Guid.NewGuid():N}";
        var (store, agenda) = Repos(tenant);
        var ag = Marcado(Guid.NewGuid(), DateTime.UtcNow.AddHours(3));
        await agenda.SaveAsync(ag);

        ag.MarcarNoShow(DateTime.UtcNow.AddHours(4));
        await agenda.SaveAsync(ag);

        var reidratado = await agenda.GetAsync(ag.Id);
        var stream = store.GetStream(tenant, ag.Id);
        var antes = stream.Count;

        var ex = Assert.Throws<RegraDeNegocioException>(() => reidratado!.MarcarNoShow(DateTime.UtcNow.AddHours(5)));
        Assert.Contains("no-show", ex.Message);
        Assert.Empty(reidratado!.Changes);
        Assert.Equal(antes, stream.Count);
    }

    [Fact]
    public async Task MarcarNoShow_LiberaCapacidade()
    {
        var (_, agenda) = Repos($"noshow3-{Guid.NewGuid():N}");
        var unidade = Guid.NewGuid();
        var hora = DateTime.UtcNow.AddHours(3);
        var ag = Marcado(unidade, hora);
        await agenda.SaveAsync(ag);

        Assert.Equal(1, await agenda.ContarAtivosNoHorario(unidade, hora));

        ag.MarcarNoShow(DateTime.UtcNow.AddHours(4));
        await agenda.SaveAsync(ag);

        Assert.Equal(0, await agenda.ContarAtivosNoHorario(unidade, hora));
    }
}
