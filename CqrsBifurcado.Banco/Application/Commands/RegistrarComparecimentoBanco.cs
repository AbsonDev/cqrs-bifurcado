using CqrsBifurcado.Banco.Domain;
using MediatR;

namespace CqrsBifurcado.Banco.Application.Commands;

public sealed record RegistrarComparecimentoBancoCommand(Guid SenhaId, Guid GuicheId) : IRequest<RegistrarComparecimentoBancoResult>;

public sealed record RegistrarComparecimentoBancoResult(Guid SenhaId);

public sealed class RegistrarComparecimentoBancoHandler(ISenhaBancoRepository repository)
    : IRequestHandler<RegistrarComparecimentoBancoCommand, RegistrarComparecimentoBancoResult>
{
    public async Task<RegistrarComparecimentoBancoResult> Handle(RegistrarComparecimentoBancoCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        senha.IniciarAtendimento(command.GuicheId);
        await repository.SaveAsync(senha, ct);

        return new RegistrarComparecimentoBancoResult(senha.Id);
    }
}
