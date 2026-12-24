using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record RegistrarComparecimentoCommand(Guid SenhaId, Guid GuicheId) : ICommand<RegistrarComparecimentoResult>;

public sealed record RegistrarComparecimentoResult(Guid SenhaId);

public sealed class RegistrarComparecimentoHandler(ISenhaRepository repository)
    : ICommandHandler<RegistrarComparecimentoCommand, RegistrarComparecimentoResult>
{
    public async Task<RegistrarComparecimentoResult> HandleAsync(RegistrarComparecimentoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.IniciarAtendimento(command.GuicheId);
        await repository.SaveAsync(senha, ct);

        return new RegistrarComparecimentoResult(senha.Id);
    }
}
