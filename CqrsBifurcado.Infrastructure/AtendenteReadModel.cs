using CqrsBifurcado.Application;
using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class AtendenteReadModel : IAtendenteReadModel, IEventSubscriber
{
    private sealed record Linha(Guid SetorId, string Nome, Guid? GuicheId);

    private readonly Dictionary<Guid, Linha> _linhas = new();
    private readonly object _sync = new();

    public Task OnEventAsync(IDomainEvent e, CancellationToken ct = default)
    {
        lock (_sync)
        {
            switch (e)
            {
                case AtendenteCadastrado c:
                    _linhas[c.AtendenteId] = new Linha(c.SetorId, c.Nome, null);
                    break;

                case AtendenteAlocado c:
                    if (_linhas.TryGetValue(c.AtendenteId, out var alocada))
                        _linhas[c.AtendenteId] = alocada with { GuicheId = c.GuicheId };
                    break;

                case AtendenteDesalocado c:
                    if (_linhas.TryGetValue(c.AtendenteId, out var desalocada))
                        _linhas[c.AtendenteId] = desalocada with { GuicheId = null };
                    break;
            }
        }
        return Task.CompletedTask;
    }

    public IReadOnlyList<AtendenteDto> Listar(Guid? setorId)
    {
        lock (_sync)
            return _linhas
                .Select(kv => new AtendenteDto(kv.Key, kv.Value.SetorId, kv.Value.Nome, kv.Value.GuicheId))
                .Where(d => setorId is null || d.SetorId == setorId)
                .ToList();
    }
}
