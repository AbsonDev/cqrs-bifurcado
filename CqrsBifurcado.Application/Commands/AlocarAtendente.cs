using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record AlocarAtendenteCommand(Guid AtendenteId, Guid GuicheId) : IRequest<AlocarAtendenteResult>;

public sealed record AlocarAtendenteResult(Guid AtendenteId, Guid GuicheId);

public sealed class AlocarAtendenteHandler(
    IAtendenteRepository atendentes,
    ISetorRepository setores) : IRequestHandler<AlocarAtendenteCommand, AlocarAtendenteResult>
{
    public async Task<AlocarAtendenteResult> Handle(AlocarAtendenteCommand command, CancellationToken ct = default)
    {
        var atendente = await atendentes.GetAsync(command.AtendenteId, ct)
            ?? throw new InvalidOperationException("Atendente não encontrado.");

        var todosSetores = await setores.TodosAsync(ct);
        var setorDoGuiche = todosSetores.FirstOrDefault(s => s.TemGuicho(command.GuicheId));
        if (setorDoGuiche is null)
            throw new InvalidOperationException("Guichê não encontrado.");

        if (setorDoGuiche.Id != atendente.SetorId)
            throw new RegraDeNegocioException("Atendente não pertence ao setor do guichê.");

        var todos = await atendentes.TodosAsync(ct);
        if (todos.Any(a => a.GuicheId == command.GuicheId && a.Id != command.AtendenteId))
            throw new RegraDeNegocioException("Guichê já possui atendente.");

        atendente.Alocar(command.GuicheId);
        await atendentes.SaveAsync(atendente, ct);

        return new AlocarAtendenteResult(atendente.Id, command.GuicheId);
    }
}
