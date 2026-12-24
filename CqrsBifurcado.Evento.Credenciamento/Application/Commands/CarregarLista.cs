using CqrsBifurcado.Evento.Credenciamento.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.Credenciamento.Application.Commands;

public sealed record CarregarListaCommand(Guid EventoId, IReadOnlyList<Guid> Passes) : IRequest<CarregarListaResult>;

public sealed record CarregarListaResult(Guid EventoId);

public sealed class CarregarListaHandler(ICredenciamentoRepository repository)
    : IRequestHandler<CarregarListaCommand, CarregarListaResult>
{
    public async Task<CarregarListaResult> Handle(CarregarListaCommand command, CancellationToken ct = default)
    {
        if (await repository.GetAsync(command.EventoId, ct) is not null)
            throw new InvalidOperationException("Lista já carregada para o evento.");

        var cred = Domain.Credenciamento.Carregar(command.EventoId, command.Passes);
        await repository.SaveAsync(cred, ct);

        return new CarregarListaResult(cred.Id);
    }
}
