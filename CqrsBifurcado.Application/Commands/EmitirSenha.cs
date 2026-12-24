using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record EmitirSenhaCommand(Guid SetorId, Prioridade Prioridade) : IRequest<EmitirSenhaResult>;

public sealed record EmitirSenhaResult(Guid SenhaId, int Numero);

public sealed class EmitirSenhaHandler(ISenhaRepository repository, ISetorRepository setores)
    : IRequestHandler<EmitirSenhaCommand, EmitirSenhaResult>
{
    public async Task<EmitirSenhaResult> Handle(EmitirSenhaCommand command, CancellationToken ct = default)
    {
        if (await setores.GetAsync(command.SetorId, ct) is null)
            throw new InvalidOperationException("Setor não encontrado.");

        var todas = await repository.SenhasDoSetor(command.SetorId, ct);
        var numero = todas.Count == 0 ? 1 : todas.Max(s => s.Numero) + 1;

        var senha = Senha.Emitir(command.SetorId, command.Prioridade, numero);
        await repository.SaveAsync(senha, ct);

        return new EmitirSenhaResult(senha.Id, senha.Numero);
    }
}
