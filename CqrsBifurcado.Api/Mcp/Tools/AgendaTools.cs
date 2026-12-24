using System.Security.Claims;
using System.ComponentModel;
using CqrsBifurcado.Application.Commands;
using MediatR;
using ModelContextProtocol.Server;

namespace CqrsBifurcado.Api.Mcp.Tools;

[McpServerToolType]
public sealed class AgendaTools
{
    [McpServerTool, Description("Marca agendamento para cliente/serviço.")]
    public static async Task<MarcarAgendamentoResult> agendamento_marcar(Guid unidadeId, Guid clienteId, DateTime dataHora, Guid servicoId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new MarcarAgendamentoCommand(unidadeId, clienteId, dataHora, servicoId));

    [McpServerTool, Description("Cancela agendamento dentro da antecedência.")]
    public static async Task<CancelarAgendamentoResult> agendamento_cancelar(Guid agendamentoId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new CancelarAgendamentoCommand(agendamentoId));

    [McpServerTool, Description("Atende agendamento marcado.")]
    public static async Task<AtenderAgendamentoResult> agendamento_atender(Guid agendamentoId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new AtenderAgendamentoCommand(agendamentoId));

    [McpServerTool, Description("Marca no-show do agendamento (operador/admin).")]
    public static async Task<MarcarNoShowResult> agendamento_no_show(Guid agendamentoId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new MarcarNoShowCommand(agendamentoId));
}
