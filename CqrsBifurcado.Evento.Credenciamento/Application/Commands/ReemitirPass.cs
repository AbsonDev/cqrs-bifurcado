using CqrsBifurcado.Evento.Credenciamento.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.Credenciamento.Application.Commands;

public sealed record ReemitirPassCommand(Guid EventoId, Guid PassAntigo, Guid PassNovo) : IRequest<ReemitirPassResult>;

public sealed record ReemitirPassResult(Guid EventoId, Guid PassNovo);

public sealed class ReemitirPassHandler(ICredenciamentoRepository repository)
    : IRequestHandler<ReemitirPassCommand, ReemitirPassResult>
{
    public async Task<ReemitirPassResult> Handle(ReemitirPassCommand command, CancellationToken ct = default)
    {
        var cred = await repository.GetAsync(command.EventoId, ct)
            ?? throw new InvalidOperationException("Credenciamento não encontrado para o evento.");

        cred.Reemitir(command.PassAntigo, command.PassNovo);
        await repository.SaveAsync(cred, ct);

        return new ReemitirPassResult(cred.Id, command.PassNovo);
    }
}
