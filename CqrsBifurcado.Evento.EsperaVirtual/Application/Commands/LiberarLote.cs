using CqrsBifurcado.Evento.EsperaVirtual.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.EsperaVirtual.Application.Commands;

public sealed record LiberarLoteCommand(Guid LoteId) : IRequest<LiberarLoteResult>;

public sealed record LiberarLoteResult(Guid LoteId);

public sealed class LiberarLoteHandler(IEsperaRepository repository)
    : IRequestHandler<LiberarLoteCommand, LiberarLoteResult>
{
    public async Task<LiberarLoteResult> Handle(LiberarLoteCommand command, CancellationToken ct = default)
    {
        var espera = await repository.GetAsync(command.LoteId, ct)
            ?? throw new InvalidOperationException("Espera não encontrada para o lote.");

        espera.Liberar();
        await repository.SaveAsync(espera, ct);

        return new LiberarLoteResult(espera.Id);
    }
}
