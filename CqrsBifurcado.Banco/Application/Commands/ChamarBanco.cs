using CqrsBifurcado.Banco.Domain;
using MediatR;

namespace CqrsBifurcado.Banco.Application.Commands;

public sealed record ChamarBancoCommand(Guid SetorId, Guid GuicheId) : IRequest<ChamarBancoResult>;

public sealed record ChamarBancoResult(Guid SenhaId, int Numero, Guid GuicheId);

public sealed class ChamarBancoHandler(
    ISenhaBancoRepository senhas,
    ISetorBancoRepository setores,
    FilaBanco fila) : IRequestHandler<ChamarBancoCommand, ChamarBancoResult>
{
    public async Task<ChamarBancoResult> Handle(ChamarBancoCommand command, CancellationToken ct = default)
    {
        var setor = await setores.GetAsync(command.SetorId, ct)
            ?? throw new InvalidOperationException("Setor não encontrado.");

        if (!setor.TemGuicho(command.GuicheId))
            throw new RegraBancoException("Guichê não pertence ao setor.");

        var senha = await fila.ProximaDaFila(command.SetorId, ct)
            ?? throw new RegraBancoException("Fila vazia.");

        senha.Chamar(command.GuicheId);
        await senhas.SaveAsync(senha, ct);

        return new ChamarBancoResult(senha.Id, senha.Numero, command.GuicheId);
    }
}
