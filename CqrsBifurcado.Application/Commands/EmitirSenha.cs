using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record EmitirSenhaCommand(Guid SetorId, Prioridade Prioridade) : IRequest<EmitirSenhaResult>;

public sealed record EmitirSenhaResult(Guid SenhaId, int Numero);

public sealed class EmitirSenhaHandler(ISenhaRepository repository, ISetorRepository setores, IFilaDeAtendimento fila, IClock relogio)
    : IRequestHandler<EmitirSenhaCommand, EmitirSenhaResult>
{
    public async Task<EmitirSenhaResult> Handle(EmitirSenhaCommand command, CancellationToken ct = default)
    {
        if (await setores.GetAsync(command.SetorId, ct) is null)
            throw new InvalidOperationException("Setor não encontrado.");

        var numero = await fila.ProximoNumero(command.SetorId, ct);

        var senha = Senha.Emitir(command.SetorId, command.Prioridade, numero, relogio: relogio);
        await repository.SaveAsync(senha, ct);

        return new EmitirSenhaResult(senha.Id, senha.Numero);
    }
}
