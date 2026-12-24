using CqrsBifurcado.Evento.Credenciamento.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.Credenciamento.Application.Commands;

public sealed record CredenciarCommand(Guid EventoId, Guid PassId) : IRequest<CredenciarResult>;

public sealed record CredenciarResult(Guid EventoId, Guid PassId, Guid CredencialId);

public sealed class CredenciarHandler(ICredenciamentoRepository repository)
    : IRequestHandler<CredenciarCommand, CredenciarResult>
{
    public async Task<CredenciarResult> Handle(CredenciarCommand command, CancellationToken ct = default)
    {
        var cred = await repository.GetAsync(command.EventoId, ct)
            ?? throw new InvalidOperationException("Credenciamento não encontrado para o evento.");

        cred.Credenciar(command.PassId);
        var fato = cred.Changes.OfType<Credenciado>().LastOrDefault()
            ?? throw new InvalidOperationException("Fato de credenciamento ausente.");
        await repository.SaveAsync(cred, ct);

        return new CredenciarResult(cred.Id, command.PassId, fato.CredencialId);
    }
}
