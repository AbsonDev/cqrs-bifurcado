using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record EncerrarAtendimentoCommand(Guid SenhaId) : IRequest<EncerrarAtendimentoResult>;

public sealed record EncerrarAtendimentoResult(Guid SenhaId);

public sealed class EncerrarAtendimentoHandler(ISenhaRepository repository, IClock relogio)
    : IRequestHandler<EncerrarAtendimentoCommand, EncerrarAtendimentoResult>
{
    public async Task<EncerrarAtendimentoResult> Handle(EncerrarAtendimentoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.Encerrar(relogio);
        await repository.SaveAsync(senha, ct);

        return new EncerrarAtendimentoResult(senha.Id);
    }
}
