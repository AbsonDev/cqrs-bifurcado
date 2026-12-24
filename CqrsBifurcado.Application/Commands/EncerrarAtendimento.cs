using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record EncerrarAtendimentoCommand(Guid SenhaId) : ICommand<EncerrarAtendimentoResult>;

public sealed record EncerrarAtendimentoResult(Guid SenhaId);

public sealed class EncerrarAtendimentoHandler(ISenhaRepository repository)
    : ICommandHandler<EncerrarAtendimentoCommand, EncerrarAtendimentoResult>
{
    public async Task<EncerrarAtendimentoResult> HandleAsync(EncerrarAtendimentoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.Encerrar();
        await repository.SaveAsync(senha, ct);

        return new EncerrarAtendimentoResult(senha.Id);
    }
}
