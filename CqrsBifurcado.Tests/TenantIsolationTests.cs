using CqrsBifurcado.Domain;
using CqrsBifurcado.Infrastructure;
using Xunit;

namespace CqrsBifurcado.Tests;

public sealed class FakeTenant(string tenantId) : ITenantContext
{
    public string TenantId { get; } = tenantId;
}

public sealed class TenantIsolationTests
{
    [Fact]
    public void StreamsDeTenantsDiferentesNaoSeVeem()
    {
        var store = new InMemoryEventStore();
        var id = Guid.NewGuid();

        store.Append("alfa", id, new List<IDomainEvent> { new SenhaEmitida(id, Guid.NewGuid(), Prioridade.Normal, 1, null, DateTime.UtcNow) });
        store.Append("beta", id, new List<IDomainEvent> { new SenhaEmitida(id, Guid.NewGuid(), Prioridade.Normal, 1, null, DateTime.UtcNow) });

        Assert.Single(store.GetStream("alfa", id));
        Assert.Single(store.GetStream("beta", id));

        store.Append("alfa", id, new List<IDomainEvent> { new SenhaEmitida(id, Guid.NewGuid(), Prioridade.Normal, 1, null, DateTime.UtcNow) });
        Assert.Equal(2, store.GetStream("alfa", id).Count);
        Assert.Single(store.GetStream("beta", id));
        Assert.Equal(2, store.TodasAsStreams("alfa").Count);
        Assert.Single(store.TodasAsStreams("beta"));
    }

    [Fact]
    public async Task RepositorioNaoVeSenhaDoOutroTenant()
    {
        var store = new InMemoryEventStore();
        var setor = Guid.NewGuid();

        var repoAlfa = new EventSourcedSenhaRepository(store, new FakeTenant("alfa"));
        var repoBeta = new EventSourcedSenhaRepository(store, new FakeTenant("beta"));

        var senha = Senha.Emitir(setor, Prioridade.Normal, 1);
        await repoAlfa.SaveAsync(senha);

        var betaVista = await repoBeta.GetAsync(senha.Id);
        Assert.Null(betaVista);

        var alfaVista = await repoAlfa.GetAsync(senha.Id);
        Assert.NotNull(alfaVista);
        Assert.Equal(senha.Id, alfaVista.Id);
    }
}
