using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record ChamarProximaCommand(Guid SetorId, Guid GuicheId) : IRequest<ChamarProximaResult>;

public sealed record ChamarProximaResult(Guid SenhaId, int Numero, Guid GuicheId);

public sealed class ChamarProximaHandler(
    ISenhaRepository senhas,
    ISetorRepository setores,
    FilaDeAtendimento fila,
    IAgendamentoRepository agenda) : IRequestHandler<ChamarProximaCommand, ChamarProximaResult>
{
    public async Task<ChamarProximaResult> Handle(ChamarProximaCommand command, CancellationToken ct = default)
    {
        var setor = await setores.GetAsync(command.SetorId, ct)
            ?? throw new InvalidOperationException("Setor não encontrado.");

        if (!setor.TemGuicho(command.GuicheId))
            throw new RegraDeNegocioException("Guichê não pertence ao setor.");

        var vivas = await senhas.SenhasPorGuiche(command.GuicheId, ct);
        if (vivas.Count > 0)
            throw new RegraDeNegocioException($"Guichê ocupado com a senha {vivas[0].Numero}.");

        var devidos = await agenda.AgendamentosDevidos(command.SetorId, DateTime.UtcNow, TimeSpan.FromMinutes(15), ct);
        if (devidos.Count > 0)
            throw new RegraDeNegocioException($"Aguardar agendado das {devidos[0].DataHora:HH:mm}.");

        var senha = await fila.ProximaDaFila(command.SetorId, ct);
        if (senha is null) throw new FilaVaziaException();

        senha.Chamar(command.GuicheId);
        await senhas.SaveAsync(senha, ct);

        return new ChamarProximaResult(senha.Id, senha.Numero, command.GuicheId);
    }
}
