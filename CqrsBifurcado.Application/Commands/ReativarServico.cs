using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record ReativarServicoCommand(Guid ServicoId) : IRequest<ReativarServicoResult>;

public sealed record ReativarServicoResult(Guid ServicoId);

public sealed class ReativarServicoHandler(IServicoRepository servicos)
    : IRequestHandler<ReativarServicoCommand, ReativarServicoResult>
{
    public async Task<ReativarServicoResult> Handle(ReativarServicoCommand command, CancellationToken ct = default)
    {
        var servico = await servicos.GetAsync(command.ServicoId, ct)
            ?? throw new InvalidOperationException("Serviço não encontrado.");

        servico.Reativar();
        await servicos.SaveAsync(servico, ct);

        return new ReativarServicoResult(servico.Id);
    }
}
