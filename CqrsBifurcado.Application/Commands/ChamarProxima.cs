using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record ChamarProximaCommand(Guid SetorId, Guid GuicheId) : ICommand<ChamarProximaResult>;

public sealed record ChamarProximaResult(Guid SenhaId, int Numero, Guid GuicheId);

public sealed class ChamarProximaHandler(
    ISenhaRepository senhas,
    ISetorRepository setores,
    FilaDeAtendimento fila) : ICommandHandler<ChamarProximaCommand, ChamarProximaResult>
{
    public async Task<ChamarProximaResult> HandleAsync(ChamarProximaCommand command, CancellationToken ct = default)
    {
        var setor = await setores.GetAsync(command.SetorId, ct)
            ?? throw new InvalidOperationException("Setor não encontrado.");

        if (!setor.TemGuicho(command.GuicheId))
            throw new InvalidOperationException("Guichê não pertence ao setor.");

        var senha = await fila.ProximaDaFila(command.SetorId, ct)
            ?? throw new InvalidOperationException("Fila vazia.");

        senha.Chamar(command.GuicheId);
        await senhas.SaveAsync(senha, ct);

        return new ChamarProximaResult(senha.Id, senha.Numero, command.GuicheId);
    }
}
