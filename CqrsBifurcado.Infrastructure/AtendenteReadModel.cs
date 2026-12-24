using CqrsBifurcado.Application;
using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Infrastructure;

public sealed class AtendenteReadModel : IAtendenteReadModel
{
    private sealed record Linha(Guid SetorId, string Nome, Guid? GuicheId, IReadOnlyList<string> Turnos);

    private readonly Dictionary<Guid, Linha> _linhas = new();
    private readonly object _sync = new();

    public void AplicarEvento(IDomainEvent e)
    {
        lock (_sync)
        {
            switch (e)
            {
                case AtendenteCadastrado c:
                    _linhas[c.AtendenteId] = new Linha(c.SetorId, c.Nome, null, new List<string>());
                    break;

                case AtendenteAlocado c:
                    if (_linhas.TryGetValue(c.AtendenteId, out var alocada))
                        _linhas[c.AtendenteId] = alocada with { GuicheId = c.GuicheId };
                    break;

                case AtendenteDesalocado c:
                    if (_linhas.TryGetValue(c.AtendenteId, out var desalocada))
                        _linhas[c.AtendenteId] = desalocada with { GuicheId = null };
                    break;

                case AtendenteEscalado c:
                    if (_linhas.TryGetValue(c.AtendenteId, out var escalada))
                    {
                        var turnos = new List<string>(escalada.Turnos) { c.Turno.ToString() };
                        _linhas[c.AtendenteId] = escalada with { Turnos = turnos };
                    }
                    break;

                case AtendenteDesescalado c:
                    if (_linhas.TryGetValue(c.AtendenteId, out var desescalada))
                    {
                        var turnos = desescalada.Turnos.Where(t => t != c.Turno.ToString()).ToList();
                        _linhas[c.AtendenteId] = desescalada with { Turnos = turnos };
                    }
                    break;
            }
        }
    }

    public void Replay(IEnumerable<IDomainEvent> events)
    {
        foreach (var e in events) AplicarEvento(e);
    }

    public IReadOnlyList<AtendenteDto> Listar(Guid? setorId)
    {
        lock (_sync)
            return _linhas
                .Select(kv => new AtendenteDto(kv.Key, kv.Value.SetorId, kv.Value.Nome, kv.Value.GuicheId, kv.Value.Turnos))
                .Where(d => setorId is null || d.SetorId == setorId)
                .ToList();
    }
}
