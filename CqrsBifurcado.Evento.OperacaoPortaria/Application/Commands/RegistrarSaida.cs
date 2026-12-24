using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;

public sealed record RegistrarSaidaCommand(Guid SalaId, Guid IngressoId) : IRequest<RegistrarSaidaResult>;

public sealed record RegistrarSaidaResult(Guid SalaId, Guid IngressoId);

public sealed class RegistrarSaidaHandler(IPortariaRepository repository)
    : IRequestHandler<RegistrarSaidaCommand, RegistrarSaidaResult>
{
    public async Task<RegistrarSaidaResult> Handle(RegistrarSaidaCommand command, CancellationToken ct = default)
    {
        var portaria = await repository.GetAsync(command.SalaId, ct)
            ?? throw new InvalidOperationException("Portaria não encontrada para a sala.");

        portaria.RegistrarSaida(command.IngressoId);
        await repository.SaveAsync(portaria, ct);

        return new RegistrarSaidaResult(portaria.Id, command.IngressoId);
    }
}
