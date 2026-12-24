using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record DesativarServicoCommand(Guid ServicoId) : IRequest<DesativarServicoResult>;

public sealed record DesativarServicoResult(Guid ServicoId);

public sealed class DesativarServicoHandler(IServicoRepository servicos)
    : IRequestHandler<DesativarServicoCommand, DesativarServicoResult>
{
    public async Task<DesativarServicoResult> Handle(DesativarServicoCommand command, CancellationToken ct = default)
    {
        var servico = await servicos.GetAsync(command.ServicoId, ct)
            ?? throw new InvalidOperationException("Serviço não encontrado.");

        servico.Desativar();
        await servicos.SaveAsync(servico, ct);

        return new DesativarServicoResult(servico.Id);
    }
}
