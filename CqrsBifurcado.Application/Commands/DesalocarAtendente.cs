using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record DesalocarAtendenteCommand(Guid AtendenteId) : IRequest<DesalocarAtendenteResult>;

public sealed record DesalocarAtendenteResult(Guid AtendenteId);

public sealed class DesalocarAtendenteHandler(IAtendenteRepository atendentes)
    : IRequestHandler<DesalocarAtendenteCommand, DesalocarAtendenteResult>
{
    public async Task<DesalocarAtendenteResult> Handle(DesalocarAtendenteCommand command, CancellationToken ct = default)
    {
        var atendente = await atendentes.GetAsync(command.AtendenteId, ct)
            ?? throw new InvalidOperationException("Atendente não encontrado.");

        atendente.Desalocar();
        await atendentes.SaveAsync(atendente, ct);

        return new DesalocarAtendenteResult(atendente.Id);
    }
}
