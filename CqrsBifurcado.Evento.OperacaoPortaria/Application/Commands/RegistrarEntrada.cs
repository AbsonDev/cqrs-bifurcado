using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;

public sealed record RegistrarEntradaCommand(Guid SalaId, Guid IngressoId) : IRequest<RegistrarEntradaResult>;

public sealed record RegistrarEntradaResult(Guid SalaId, Guid IngressoId);

public sealed class RegistrarEntradaHandler(IPortariaRepository repository)
    : IRequestHandler<RegistrarEntradaCommand, RegistrarEntradaResult>
{
    public async Task<RegistrarEntradaResult> Handle(RegistrarEntradaCommand command, CancellationToken ct = default)
    {
        var portaria = await repository.GetAsync(command.SalaId, ct)
            ?? throw new InvalidOperationException("Portaria não encontrada para a sala.");

        portaria.RegistrarEntrada(command.IngressoId);
        await repository.SaveAsync(portaria, ct);

        return new RegistrarEntradaResult(portaria.Id, command.IngressoId);
    }
}
