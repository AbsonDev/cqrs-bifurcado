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
public sealed class AdminTools
{
    [McpServerTool, Description("Cadastra serviço do catálogo.")]
    public static async Task<CadastrarServicoResult> servico_cadastrar(Guid unidadeId, string nome, int duracaoMinutos, string? especialidade, string? sala, string? categoria, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new CadastrarServicoCommand(unidadeId, nome, duracaoMinutos, especialidade, sala, categoria));

    [McpServerTool, Description("Edita serviço do catálogo.")]
    public static async Task<EditarServicoResult> servico_editar(Guid servicoId, string nome, int duracaoMinutos, string? especialidade, string? sala, string? categoria, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new EditarServicoCommand(servicoId, nome, duracaoMinutos, especialidade, sala, categoria));

    [McpServerTool, Description("Desativa serviço.")]
    public static async Task<DesativarServicoResult> servico_desativar(Guid servicoId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new DesativarServicoCommand(servicoId));

    [McpServerTool, Description("Reativa serviço.")]
    public static async Task<ReativarServicoResult> servico_reativar(Guid servicoId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new ReativarServicoCommand(servicoId));

    [McpServerTool, Description("Cadastra atendente no setor.")]
    public static async Task<CadastrarAtendenteResult> atendente_cadastrar(Guid setorId, string nome, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new CadastrarAtendenteCommand(setorId, nome));

    [McpServerTool, Description("Aloca atendente no guichê.")]
    public static async Task<AlocarAtendenteResult> atendente_alocar(Guid atendenteId, Guid guicheId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new AlocarAtendenteCommand(atendenteId, guicheId));

    [McpServerTool, Description("Desaloca atendente do guichê.")]
    public static async Task<DesalocarAtendenteResult> atendente_desalocar(Guid atendenteId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new DesalocarAtendenteCommand(atendenteId));

    [McpServerTool, Description("Escala turno do atendente.")]
    public static async Task<EscalarAtendenteResult> atendente_escalar(Guid atendenteId, Turno turno, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new EscalarAtendenteCommand(atendenteId, turno));

    [McpServerTool, Description("Desescala turno do atendente.")]
    public static async Task<DesescalarAtendenteResult> atendente_desescalar(Guid atendenteId, Turno turno, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new DesescalarAtendenteCommand(atendenteId, turno));

    [McpServerTool, Description("Lista atendentes por setor.")]
    public static async Task<IReadOnlyList<AtendenteDto>> atendente_listar(Guid? setorId, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new ListarAtendentesQuery(setorId));

    [McpServerTool, Description("Cria unidade extra da empresa.")]
    public static async Task<CriarUnidadeResult> unidade_criar(string nome, string logradouro, string numero, string cidade, string uf, string cep, IMediator mediator, ClaimsPrincipal user)
        => await mediator.Send(new CriarUnidadeCommand(nome, logradouro, numero, cidade, uf, cep));
}
