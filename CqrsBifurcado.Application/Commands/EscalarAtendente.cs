using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record EscalarAtendenteCommand(Guid AtendenteId, Turno Turno) : IRequest<EscalarAtendenteResult>;

public sealed record EscalarAtendenteResult(Guid AtendenteId, Turno Turno);

public sealed class EscalarAtendenteHandler(IAtendenteRepository atendentes)
    : IRequestHandler<EscalarAtendenteCommand, EscalarAtendenteResult>
{
    public async Task<EscalarAtendenteResult> Handle(EscalarAtendenteCommand command, CancellationToken ct = default)
    {
        var atendente = await atendentes.GetAsync(command.AtendenteId, ct)
            ?? throw new InvalidOperationException("Atendente não encontrado.");

        atendente.Escalar(command.Turno);
        await atendentes.SaveAsync(atendente, ct);

        return new EscalarAtendenteResult(atendente.Id, command.Turno);
    }
}
