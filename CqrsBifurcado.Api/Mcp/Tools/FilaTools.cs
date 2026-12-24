using System.Security.Claims;
using System.ComponentModel;
using CqrsBifurcado.Application.Commands;
using CqrsBifurcado.Domain;
using MediatR;
using ModelContextProtocol.Server;

namespace CqrsBifurcado.Api.Mcp.Tools;

[McpServerToolType]
public sealed class FilaTools
{
    [McpServerTool, Description("Emite senha na fila do setor.")]
    public static async Task<EmitirSenhaResult> senha_emitir(Guid setorId, Prioridade prioridade, IMediator mediator, ClaimsPrincipal user)
    {
        var tenant = user.FindFirst("tenant")?.Value ?? throw new InvalidOperationException("Tenant ausente do token.");
        _ = tenant;
        return await mediator.Send(new EmitirSenhaCommand(setorId, prioridade));
    }

    [McpServerTool, Description("Chama a próxima senha no guichê.")]
    public static async Task<ChamarProximaResult> fila_chamar_proxima(Guid setorId, Guid guicheId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new ChamarProximaCommand(setorId, guicheId));

    [McpServerTool, Description("Registra comparecimento da senha no guichê que chamou.")]
    public static async Task<RegistrarComparecimentoResult> senha_comparecer(Guid senhaId, Guid guicheId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new RegistrarComparecimentoCommand(senhaId, guicheId));

    [McpServerTool, Description("Encerra o atendimento da senha.")]
    public static async Task<EncerrarAtendimentoResult> senha_encerrar(Guid senhaId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new EncerrarAtendimentoCommand(senhaId));

    [McpServerTool, Description("Registra desistência da senha na fila/chamada.")]
    public static async Task<DesistirDaFilaResult> senha_desistir(Guid senhaId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new DesistirDaFilaCommand(senhaId));

    [McpServerTool, Description("Transfere atendimento para outro setor (senha vinculada).")]
    public static async Task<TransferirSenhaResult> senha_transferir(Guid senhaId, Guid setorDestino, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new TransferirSenhaCommand(senhaId, setorDestino));
}
