using CqrsBifurcado.Banco.Domain;
using MediatR;

namespace CqrsBifurcado.Banco.Application.Commands;

public sealed record EmitirBancoSenhaCommand(Guid SetorId, CategoriaBanco Categoria) : IRequest<EmitirBancoSenhaResult>;

public sealed record EmitirBancoSenhaResult(Guid SenhaId, int Numero);

public sealed class EmitirBancoSenhaHandler(ISenhaBancoRepository repository, ISetorBancoRepository setores)
    : IRequestHandler<EmitirBancoSenhaCommand, EmitirBancoSenhaResult>
{
    public async Task<EmitirBancoSenhaResult> Handle(EmitirBancoSenhaCommand command, CancellationToken ct = default)
    {
        if (await setores.GetAsync(command.SetorId, ct) is null)
            throw new InvalidOperationException("Setor não encontrado.");

        var todas = await repository.SenhasDoSetor(command.SetorId, ct);
        var numero = todas.Count == 0 ? 1 : todas.Max(s => s.Numero) + 1;

        var senha = SenhaBanco.Emitir(command.SetorId, command.Categoria, numero);
        await repository.SaveAsync(senha, ct);

        return new EmitirBancoSenhaResult(senha.Id, senha.Numero);
    }
}
