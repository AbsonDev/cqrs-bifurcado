using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record DesistirDaFilaCommand(Guid SenhaId) : ICommand<DesistirDaFilaResult>;

public sealed record DesistirDaFilaResult(Guid SenhaId);

public sealed class DesistirDaFilaHandler(ISenhaRepository repository)
    : ICommandHandler<DesistirDaFilaCommand, DesistirDaFilaResult>
{
    public async Task<DesistirDaFilaResult> HandleAsync(DesistirDaFilaCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.Desistir();
        await repository.SaveAsync(senha, ct);

        return new DesistirDaFilaResult(senha.Id);
    }
}
