using CqrsBifurcado.Domain;
using MediatR;

namespace CqrsBifurcado.Application.Commands;

public sealed record TransferirSenhaCommand(Guid SenhaId, Guid SetorDestino) : IRequest<TransferirSenhaResult>;

public sealed record TransferirSenhaResult(Guid NovaSenhaId, int Numero);

public sealed class TransferirSenhaHandler(ISenhaRepository repository, ISetorRepository setores, FilaDeAtendimento fila)
    : IRequestHandler<TransferirSenhaCommand, TransferirSenhaResult>
{
    public async Task<TransferirSenhaResult> Handle(TransferirSenhaCommand command, CancellationToken ct = default)
    {
        var senha = await repository.GetAsync(command.SenhaId, ct)
            ?? throw new InvalidOperationException("Senha não encontrada.");

        if (await setores.GetAsync(command.SetorDestino, ct) is null)
            throw new InvalidOperationException("Setor destino não encontrado.");

        var profundidade = await fila.ProfundidadeCadeia(senha.Id, ct);
        if (profundidade + 1 > 2)
            throw new RegraDeNegocioException("Limite de transferências excedido.");

        senha.Transferir(command.SetorDestino);
        var fatos = senha.Changes.ToList();
        await repository.SaveAsync(senha, ct);

        var transferencia = fatos.OfType<SenhaTransferida>().FirstOrDefault()
            ?? throw new InvalidOperationException("Fato de transferência ausente.");
        var todas = await repository.SenhasDoSetor(command.SetorDestino, ct);
        var numero = todas.Count == 0 ? 1 : todas.Max(s => s.Numero) + 1;

        var nova = Senha.Emitir(command.SetorDestino, senha.Prioridade, numero, vinculadaA: senha.Id);
        await repository.SaveAsync(nova, ct);

        return new TransferirSenhaResult(nova.Id, nova.Numero);
    }
}
