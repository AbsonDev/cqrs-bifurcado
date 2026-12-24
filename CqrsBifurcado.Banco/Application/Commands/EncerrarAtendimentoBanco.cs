using CqrsBifurcado.Banco.Domain;
using MediatR;

namespace CqrsBifurcado.Banco.Application.Commands;

public sealed record EncerrarAtendimentoBancoCommand(Guid SenhaId) : IRequest<EncerrarAtendimentoBancoResult>;

public sealed record EncerrarAtendimentoBancoResult(Guid SenhaId);

public sealed class EncerrarAtendimentoBancoHandler(ISenhaBancoRepository repository)
    : IRequestHandler<EncerrarAtendimentoBancoCommand, EncerrarAtendimentoBancoResult>
{
    public async Task<EncerrarAtendimentoBancoResult> Handle(EncerrarAtendimentoBancoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.Encerrar();
        await repository.SaveAsync(senha, ct);

        return new EncerrarAtendimentoBancoResult(senha.Id);
    }
}
