using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record CadastrarAtendenteCommand(Guid SetorId, string Nome) : IRequest<CadastrarAtendenteResult>;

public sealed record CadastrarAtendenteResult(Guid AtendenteId);

public sealed class CadastrarAtendenteHandler(
    ISetorRepository setores,
    IAtendenteRepository atendentes) : IRequestHandler<CadastrarAtendenteCommand, CadastrarAtendenteResult>
{
    public async Task<CadastrarAtendenteResult> Handle(CadastrarAtendenteCommand command, CancellationToken ct = default)
    {
        if (await setores.GetAsync(command.SetorId, ct) is null)
            throw new InvalidOperationException("Setor não encontrado.");

        var atendente = Atendente.Cadastrar(command.SetorId, command.Nome);
        await atendentes.SaveAsync(atendente, ct);

        return new CadastrarAtendenteResult(atendente.Id);
    }
}
