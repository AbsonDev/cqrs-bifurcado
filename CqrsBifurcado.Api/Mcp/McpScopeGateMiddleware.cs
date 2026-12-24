using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace CqrsBifurcado.Api.Mcp;

public static class McpScopeGateExtensions
{
    public static IApplicationBuilder UseMcpScopeGate(this IApplicationBuilder app) => app.UseMiddleware<McpScopeGateMiddleware>();
}

/// <summary>
/// Porta HTTP de scopes granulares no /mcp: qualquer chamada fora do scope da tool responde
/// 403 com challenge insufficient_scope (WWW-Authenticate) antes de executar a tool.
/// Bearer sempre no header Authorization; token em query ou header malformado -> 400 invalid_request.
/// </summary>
public sealed class McpScopeGateMiddleware(RequestDelegate next, IConfiguration config)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.Equals("/mcp") || !HttpMethods.IsPost(context.Request.Method))
        {
            await next(context);
            return;
        }

        if (!await ValidarTransporteBearer(context)) return;

        var tool = await LerToolDoCorpo(context);
        if (tool is null)
        {
            await next(context);
            return;
        }

        var req = McpToolScopes.ParaTool(tool);
        if (req is null)
        {
            await next(context);
            return;
        }

        var auth = await context.AuthenticateAsync(McpAuth.Scheme);
        var user = auth.Succeeded ? auth.Principal : null;
        if (user is null || user.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var scopes = McpToolScopes.ScopesDoPrincipal(user);
        var faltando = req.Scopes.Where(s => !scopes.Contains(s)).ToList();
        var tenant = user.FindFirst(McpAuthEvents.TenantClaim)?.Value ?? string.Empty;
        var roleClaimType = config["MCP:RoleClaimType"] ?? "roles";
        var semRole = req.Roles.Length > 0 && !req.Roles.Any(r => McpToolScopes.TemRole(user, r, tenant, roleClaimType));

        if (faltando.Count > 0 || semRole)
        {
            var required = string.Join(" ", req.Scopes);
            context.Items[McpAuthEvents.RequiredScopesItem] = required;
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.ForbidAsync(McpAuth.Scheme);
            return;
        }

        await next(context);
    }

    private static async Task<bool> ValidarTransporteBearer(HttpContext context)
    {
        if (context.Request.Query.ContainsKey("access_token") || context.Request.Query.ContainsKey("token"))
        {
            return await Recusar400(context, "access_token na query string: Bearer somente no header Authorization.");
        }
        var auths = context.Request.Headers.Authorization;
        if (auths.Count == 0) return true; // fluxo anonimo: policy gera 401 com challenge
        if (auths.Count > 1)
        {
            return await Recusar400(context, "Multiplos headers Authorization.");
        }
        var valor = auths.ToString();
        var partes = valor.Split(' ', 2);
        if (partes.Length != 2 || !string.Equals(partes[0].Trim(), "Bearer", StringComparison.OrdinalIgnoreCase))
        {
            return await Recusar400(context, "Authorization deve ser Bearer <token>.");
        }
        return true;
    }

    private static async Task<bool> Recusar400(HttpContext context, string mensagem)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.Headers.WWWAuthenticate = "Bearer error=\"invalid_request\"";
        await context.Response.WriteAsJsonAsync(new { error = "invalid_request", mensagem });
        return false;
    }

    private static async Task<string?> LerToolDoCorpo(HttpContext context)
    {
        try
        {
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
            var corpo = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
            using var doc = JsonDocument.Parse(corpo);
            var raiz = doc.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object) return null;
            if (!raiz.TryGetProperty("method", out var metodo) || metodo.GetString() != "tools/call") return null;
            if (!raiz.TryGetProperty("params", out var parametros) || parametros.ValueKind != JsonValueKind.Object) return null;
            if (!parametros.TryGetProperty("name", out var nome)) return null;
            return nome.GetString();
        }
        catch
        {
            return null;
        }
    }
}
