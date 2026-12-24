using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;

public sealed record RegistrarReentradaCommand(Guid SalaId, Guid IngressoId, string SeloSetor) : IRequest<RegistrarReentradaResult>;

public sealed record RegistrarReentradaResult(Guid SalaId, Guid IngressoId);

public sealed class RegistrarReentradaHandler(IPortariaRepository repository)
    : IRequestHandler<RegistrarReentradaCommand, RegistrarReentradaResult>
{
    public async Task<RegistrarReentradaResult> Handle(RegistrarReentradaCommand command, CancellationToken ct = default)
    {
        var portaria = await repository.GetAsync(command.SalaId, ct)
            ?? throw new InvalidOperationException("Portaria não encontrada para a sala.");

        var selo = new Selo(command.SeloSetor);
        portaria.RegistrarReentrada(command.IngressoId, selo);
        await repository.SaveAsync(portaria, ct);

        return new RegistrarReentradaResult(portaria.Id, command.IngressoId);
    }
}
