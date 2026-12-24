using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record CadastrarServicoCommand(Guid UnidadeId, string Nome, int DuracaoMinutos) : IRequest<CadastrarServicoResult>;

public sealed record CadastrarServicoResult(Guid ServicoId);

public sealed class CadastrarServicoHandler(IServicoRepository servicos, ISetorRepository setores)
    : IRequestHandler<CadastrarServicoCommand, CadastrarServicoResult>
{
    public async Task<CadastrarServicoResult> Handle(CadastrarServicoCommand command, CancellationToken ct = default)
    {
        if (await setores.GetAsync(command.UnidadeId, ct) is null)
            throw new InvalidOperationException("Unidade não encontrada.");

        var servico = Servico.Cadastrar(command.UnidadeId, command.Nome, command.DuracaoMinutos);
        await servicos.SaveAsync(servico, ct);

        return new CadastrarServicoResult(servico.Id);
    }
}
