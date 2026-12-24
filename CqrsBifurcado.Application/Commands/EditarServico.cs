using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record EditarServicoCommand(Guid ServicoId, string Nome, int DuracaoMinutos, string? Especialidade, string? Sala, string? Categoria) : IRequest<EditarServicoResult>;

public sealed record EditarServicoResult(Guid ServicoId);

public sealed class EditarServicoHandler(IServicoRepository servicos)
    : IRequestHandler<EditarServicoCommand, EditarServicoResult>
{
    public async Task<EditarServicoResult> Handle(EditarServicoCommand command, CancellationToken ct = default)
    {
        var servico = await servicos.GetAsync(command.ServicoId, ct)
            ?? throw new InvalidOperationException("Serviço não encontrado.");

        servico.Editar(command.Nome, command.DuracaoMinutos, command.Especialidade ?? string.Empty, command.Sala ?? string.Empty, command.Categoria ?? string.Empty);
        await servicos.SaveAsync(servico, ct);

        return new EditarServicoResult(servico.Id);
    }
}
