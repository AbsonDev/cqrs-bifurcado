using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;

public sealed record AbrirPortariaCommand(Guid SalaId, string Setor, int TetoLotacao) : IRequest<AbrirPortariaResult>;

public sealed record AbrirPortariaResult(Guid SalaId);

public sealed class AbrirPortariaHandler(IPortariaRepository repository)
    : IRequestHandler<AbrirPortariaCommand, AbrirPortariaResult>
{
    public async Task<AbrirPortariaResult> Handle(AbrirPortariaCommand command, CancellationToken ct = default)
    {
        if (await repository.GetAsync(command.SalaId, ct) is not null)
            throw new InvalidOperationException("Portaria já aberta para a sala.");

        var portaria = Portaria.Abrir(command.SalaId, command.Setor, command.TetoLotacao);
        await repository.SaveAsync(portaria, ct);

        return new AbrirPortariaResult(portaria.Id);
    }
}
