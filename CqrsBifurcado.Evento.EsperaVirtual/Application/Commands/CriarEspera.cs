using CqrsBifurcado.Evento.EsperaVirtual.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.EsperaVirtual.Application.Commands;

public sealed record CriarEsperaCommand(Guid LoteId, int Capacidade) : IRequest<CriarEsperaResult>;

public sealed record CriarEsperaResult(Guid LoteId);

public sealed class CriarEsperaHandler(IEsperaRepository repository)
    : IRequestHandler<CriarEsperaCommand, CriarEsperaResult>
{
    public async Task<CriarEsperaResult> Handle(CriarEsperaCommand command, CancellationToken ct = default)
    {
        if (await repository.GetAsync(command.LoteId, ct) is not null)
            throw new InvalidOperationException("Espera já existe para o lote.");

        var espera = Espera.Criar(command.LoteId, command.Capacidade);
        await repository.SaveAsync(espera, ct);

        return new CriarEsperaResult(espera.Id);
    }
}
