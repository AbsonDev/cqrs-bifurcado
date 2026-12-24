using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record RegistrarComparecimentoCommand(Guid SenhaId, Guid GuicheId) : IRequest<RegistrarComparecimentoResult>;

public sealed record RegistrarComparecimentoResult(Guid SenhaId);

public sealed class RegistrarComparecimentoHandler(ISenhaRepository repository, IClock relogio)
    : IRequestHandler<RegistrarComparecimentoCommand, RegistrarComparecimentoResult>
{
    public async Task<RegistrarComparecimentoResult> Handle(RegistrarComparecimentoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.IniciarAtendimento(command.GuicheId, relogio);
        await repository.SaveAsync(senha, ct);

        return new RegistrarComparecimentoResult(senha.Id);
    }
}
