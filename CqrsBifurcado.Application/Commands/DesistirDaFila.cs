using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record DesistirDaFilaCommand(Guid SenhaId) : IRequest<DesistirDaFilaResult>;

public sealed record DesistirDaFilaResult(Guid SenhaId);

public sealed class DesistirDaFilaHandler(ISenhaRepository repository, IClock relogio)
    : IRequestHandler<DesistirDaFilaCommand, DesistirDaFilaResult>
{
    public async Task<DesistirDaFilaResult> Handle(DesistirDaFilaCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.Desistir(relogio);
        await repository.SaveAsync(senha, ct);

        return new DesistirDaFilaResult(senha.Id);
    }
}
