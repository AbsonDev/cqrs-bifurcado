using CqrsBifurcado.Banco.Domain;
using MediatR;

namespace CqrsBifurcado.Banco.Application.Commands;

public sealed record DesistirDaFilaBancoCommand(Guid SenhaId) : IRequest<DesistirDaFilaBancoResult>;

public sealed record DesistirDaFilaBancoResult(Guid SenhaId);

public sealed class DesistirDaFilaBancoHandler(ISenhaBancoRepository repository)
    : IRequestHandler<DesistirDaFilaBancoCommand, DesistirDaFilaBancoResult>
{
    public async Task<DesistirDaFilaBancoResult> Handle(DesistirDaFilaBancoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.Desistir();
        await repository.SaveAsync(senha, ct);

        return new DesistirDaFilaBancoResult(senha.Id);
    }
}
