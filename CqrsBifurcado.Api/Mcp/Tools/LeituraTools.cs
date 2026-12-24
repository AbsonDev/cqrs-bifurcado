using System.Security.Claims;
using System.ComponentModel;
using CqrsBifurcado.Application.Commands;
using CqrsBifurcado.Application;
using CqrsBifurcado.Application.Queries;
using CqrsBifurcado.Domain;
using MediatR;
using ModelContextProtocol.Server;

namespace CqrsBifurcado.Api.Mcp.Tools;

[McpServerToolType]
public sealed class LeituraTools
{
    [McpServerTool, Description("Lista os setores do tenant.")]
    public static async Task<IReadOnlyList<SetorDto>> setores_listar(IMediator mediator, ClaimsPrincipal user)
    {
        _ = user.FindFirst("tenant")?.Value;
        return await mediator.Send(new SetoresQuery());
    }

    [McpServerTool, Description("Painel do setor: fila, chamada atual e alertas SLA.")]
    public static async Task<PainelDto> painel_setor(Guid setorId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new PainelDoSetorQuery(setorId));

    [McpServerTool, Description("Catálogo de serviços do tenant.")]
    public static async Task<IReadOnlyList<ServicoDto>> servicos_listar(IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new ListarServicosQuery());

    [McpServerTool, Description("Consulta a agenda: agendamentos marcados na janela ao redor de agora.")]
    public static async Task<IReadOnlyList<object>> agenda_consultar(Guid unidadeId, IAgendamentoRepository agenda, IClock relogio, int janelaMinutos = 120)
    {
        var agora = relogio.Agora();
        var devidos = await agenda.AgendamentosDevidos(unidadeId, agora, TimeSpan.FromMinutes(janelaMinutos));
        var lista = new List<object>();
        foreach (var a in devidos)
        {
            lista.Add(new
            {
                a.Id,
                a.UnidadeId,
                a.ClienteId,
                a.DataHora,
                a.ServicoId,
                Status = a.Status.ToString()
            });
        }
        return lista;
    }
}
