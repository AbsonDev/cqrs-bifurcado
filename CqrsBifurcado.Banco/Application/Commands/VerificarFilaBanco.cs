using CqrsBifurcado.Banco.Domain;
using MediatR;
using Microsoft.Extensions.Options;

namespace CqrsBifurcado.Banco.Application.Commands;

public sealed record VerificarFilaBancoCommand() : IRequest<MediatR.Unit>;

public sealed class VerificarFilaBancoHandler(
    ISenhaBancoRepository repository,
    IOptions<FilaBancoOptions> options) : IRequestHandler<VerificarFilaBancoCommand, MediatR.Unit>
{
    public async Task<MediatR.Unit> Handle(VerificarFilaBancoCommand command, CancellationToken ct = default)
    {
        var opts = options.Value;
        var agora = DateTime.UtcNow;

        var naFila = await repository.SenhasEmStatus(SenhaBancoStatus.NaFila, ct);
        foreach (var senha in naFila)
        {
            var preferencial = senha.Categoria != CategoriaBanco.Normal;
            var teto = TimeSpan.FromSeconds(preferencial ? opts.TetoSlaPreferencialSegundos : opts.TetoSlaNormalSegundos);

            senha.VerificarSla(agora, teto);
            if (senha.Changes.Count > 0)
                await repository.SaveAsync(senha, ct);
        }

        return MediatR.Unit.Value;
    }
}
