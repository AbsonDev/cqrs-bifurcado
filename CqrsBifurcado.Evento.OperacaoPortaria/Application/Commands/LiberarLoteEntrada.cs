using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;

public sealed record LiberarLoteEntradaCommand(Guid SalaId, int Lote) : IRequest<LiberarLoteEntradaResult>;

public sealed record LiberarLoteEntradaResult(Guid SalaId, int Lote);

public sealed class LiberarLoteEntradaHandler(IPortariaRepository repository)
    : IRequestHandler<LiberarLoteEntradaCommand, LiberarLoteEntradaResult>
{
    public async Task<LiberarLoteEntradaResult> Handle(LiberarLoteEntradaCommand command, CancellationToken ct = default)
    {
        var portaria = await repository.GetAsync(command.SalaId, ct)
            ?? throw new InvalidOperationException("Portaria não encontrada para a sala.");

        portaria.LiberarLoteEntrada(command.Lote);
        await repository.SaveAsync(portaria, ct);

        return new LiberarLoteEntradaResult(portaria.Id, command.Lote);
    }
}
