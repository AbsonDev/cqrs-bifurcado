using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record DesescalarAtendenteCommand(Guid AtendenteId, Turno Turno) : IRequest<DesescalarAtendenteResult>;

public sealed record DesescalarAtendenteResult(Guid AtendenteId, Turno Turno);

public sealed class DesescalarAtendenteHandler(IAtendenteRepository atendentes)
    : IRequestHandler<DesescalarAtendenteCommand, DesescalarAtendenteResult>
{
    public async Task<DesescalarAtendenteResult> Handle(DesescalarAtendenteCommand command, CancellationToken ct = default)
    {
        var atendente = await atendentes.GetAsync(command.AtendenteId, ct)
            ?? throw new InvalidOperationException("Atendente não encontrado.");

        atendente.Desescalar(command.Turno);
        await atendentes.SaveAsync(atendente, ct);

        return new DesescalarAtendenteResult(atendente.Id, command.Turno);
    }
}
