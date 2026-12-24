using CqrsBifurcado.Evento.EsperaVirtual.Domain;
using MediatR;

namespace CqrsBifurcado.Evento.EsperaVirtual.Application.Commands;

public sealed record EntrarNaEsperaCommand(Guid LoteId, string Email) : IRequest<EntrarNaEsperaResult>;

public sealed record EntrarNaEsperaResult(Guid LoteId, int Posicao);

public sealed class EntrarNaEsperaHandler(IEsperaRepository repository)
    : IRequestHandler<EntrarNaEsperaCommand, EntrarNaEsperaResult>
{
    public async Task<EntrarNaEsperaResult> Handle(EntrarNaEsperaCommand command, CancellationToken ct = default)
    {
        var espera = await repository.GetAsync(command.LoteId, ct);
        if (espera is null)
            throw new InvalidOperationException("Espera não encontrada para o lote.");

        var comprador = new Comprador(command.Email);
        espera.Entrar(comprador);
        await repository.SaveAsync(espera, ct);

        var posicao = espera.PosicaoDo(comprador.Email);
        return new EntrarNaEsperaResult(espera.Id, posicao.Numero);
    }
}
