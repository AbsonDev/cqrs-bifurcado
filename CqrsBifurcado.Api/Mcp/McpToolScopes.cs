using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace CqrsBifurcado.Api.Mcp;

/// <summary>Requisitos por tool MCP: scopes granulares fechados antes de codar.</summary>
public static class McpToolScopes
{
    public sealed record Requirements(string[] Scopes, string[] Roles);

    public static IReadOnlyDictionary<string, Requirements> Map { get; } = new Dictionary<string, Requirements>
    {
        // leitura: setores, painel, consulta agenda, servicos
        ["setores_listar"] = new(["mcp:read"], []),
        ["painel_setor"] = new(["mcp:read"], []),
        ["agenda_consultar"] = new(["mcp:read"], []),
        ["servicos_listar"] = new(["mcp:read"], []),
        // operacao fila: emitir chamar comparecer encerrar desistir transferir
        ["senha_emitir"] = new(["mcp:fila"], ["Operador", "Admin"]),
        ["fila_chamar_proxima"] = new(["mcp:fila"], ["Operador", "Admin"]),
        ["senha_comparecer"] = new(["mcp:fila"], ["Operador", "Admin"]),
        ["senha_encerrar"] = new(["mcp:fila"], ["Operador", "Admin"]),
        ["senha_desistir"] = new(["mcp:fila"], ["Operador", "Admin"]),
        ["senha_transferir"] = new(["mcp:fila"], ["Operador", "Admin"]),
        // operacao agenda: marcar cancelar atender no-show
        ["agendamento_marcar"] = new(["mcp:agenda"], ["Operador", "Admin"]),
        ["agendamento_cancelar"] = new(["mcp:agenda"], ["Operador", "Admin"]),
        ["agendamento_atender"] = new(["mcp:agenda"], ["Operador", "Admin"]),
        ["agendamento_no_show"] = new(["mcp:agenda"], ["Operador", "Admin"]),
        // administracao: servicos atendentes unidades (Admin, fora do consentimento)
        ["servico_cadastrar"] = new(["mcp:admin"], ["Admin"]),
        ["servico_editar"] = new(["mcp:admin"], ["Admin"]),
        ["servico_desativar"] = new(["mcp:admin"], ["Admin"]),
        ["servico_reativar"] = new(["mcp:admin"], ["Admin"]),
        ["atendente_cadastrar"] = new(["mcp:admin"], ["Admin"]),
        ["atendente_alocar"] = new(["mcp:admin"], ["Admin"]),
        ["atendente_desalocar"] = new(["mcp:admin"], ["Admin"]),
        ["atendente_escalar"] = new(["mcp:admin"], ["Admin"]),
        ["atendente_desescalar"] = new(["mcp:admin"], ["Admin"]),
        ["atendente_listar"] = new(["mcp:admin"], ["Admin"]),
        ["unidade_criar"] = new(["mcp:admin"], ["Admin"]),
    };

    public static Requirements? ParaTool(string tool) => Map.TryGetValue(tool, out var r) ? r : null;

    public static IReadOnlyList<string> ScopesDoPrincipal(ClaimsPrincipal user)
    {
        var lista = new List<string>();
        foreach (var claim in user.FindAll("scope"))
        {
            if (claim.Value is null) continue;
            lista.AddRange(claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        foreach (var claim in user.FindAll("scp"))
        {
            if (claim.Value is null) continue;
            lista.AddRange(claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
        return lista;
    }

    public static bool TemRole(ClaimsPrincipal user, string role, string tenant, string roleClaimType)
    {
        foreach (var claim in user.FindAll(roleClaimType))
        {
            if (claim.Value == $"{role}@{tenant}" || claim.Value == role) return true;
        }
        foreach (var claim in user.FindAll(ClaimTypes.Role))
        {
            if (claim.Value == $"{role}@{tenant}" || claim.Value == role) return true;
        }
        return false;
    }
}
