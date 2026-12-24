using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;

public sealed record EncerrarLoteEntradaCommand(Guid SalaId, int Lote) : IRequest<EncerrarLoteEntradaResult>;

public sealed record EncerrarLoteEntradaResult(Guid SalaId, int Lote);

public sealed class EncerrarLoteEntradaHandler(IPortariaRepository repository)
    : IRequestHandler<EncerrarLoteEntradaCommand, EncerrarLoteEntradaResult>
{
    public async Task<EncerrarLoteEntradaResult> Handle(EncerrarLoteEntradaCommand command, CancellationToken ct = default)
    {
        var portaria = await repository.GetAsync(command.SalaId, ct)
            ?? throw new InvalidOperationException("Portaria não encontrada para a sala.");

        portaria.EncerrarLoteEntrada(command.Lote);
        await repository.SaveAsync(portaria, ct);

        return new EncerrarLoteEntradaResult(portaria.Id, command.Lote);
    }
}
