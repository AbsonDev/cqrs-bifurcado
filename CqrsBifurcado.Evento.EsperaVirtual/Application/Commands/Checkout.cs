using CqrsBifurcado.Evento.EsperaVirtual.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.EsperaVirtual.Application.Commands;

public sealed record CheckoutCommand(Guid LoteId, string Email) : IRequest<CheckoutResult>;

public sealed record CheckoutResult(Guid LoteId, string Email);

public sealed class CheckoutHandler(IEsperaRepository repository)
    : IRequestHandler<CheckoutCommand, CheckoutResult>
{
    public async Task<CheckoutResult> Handle(CheckoutCommand command, CancellationToken ct = default)
    {
        var espera = await repository.GetAsync(command.LoteId, ct)
            ?? throw new InvalidOperationException("Espera não encontrada para o lote.");

        var comprador = new Comprador(command.Email);
        espera.Checkout(comprador);
        await repository.SaveAsync(espera, ct);

        return new CheckoutResult(espera.Id, comprador.Email);
    }
}
