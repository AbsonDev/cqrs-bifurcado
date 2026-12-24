using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using CqrsBifurcado.Api.Mcp;

namespace CqrsBifurcado.Api.Mcp;

/// <summary>Eventos JwtBearer do resource server MCP: tenant claim obrigatório no token, challenge com scope, 403 insufficient_scope.</summary>
public static class McpAuthEvents
{
    public const string TenantClaim = "tenant";
    public const string RequiredScopesItem = "mcp.required_scopes";

    public static Task OnTokenValidated(TokenValidatedContext context)
    {
        var tenant = context.Principal?.FindFirst(TenantClaim)?.Value;
        if (string.IsNullOrWhiteSpace(tenant))
        {
            throw new SecurityTokenValidationException(
                $"Token sem claim '{TenantClaim}': o servidor MCP exige tenant exclusivamente do access token.");
        }
        return Task.CompletedTask;
    }

    public static Task OnChallenge(JwtBearerChallengeContext context)
    {
        context.HandleResponse();
        var error = context.AuthenticateFailure is null ? "" : "error=\"invalid_token\", ";
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.Headers.WWWAuthenticate =
            $"Bearer {error}scope=\"mcp:tools\", resource_metadata=\"{McpAuth.ResourceMetadataUrl(context.HttpContext)}\"";
        return Task.CompletedTask;
    }

    public static Task OnForbidden(ForbiddenContext context)
    {
        var scopes = context.HttpContext.Items.TryGetValue(RequiredScopesItem, out var raw) && raw is string s && s.Length > 0
            ? s
            : "mcp:tools";
        context.Response.Headers.WWWAuthenticate =
            $"Bearer error=\"insufficient_scope\", scope=\"{scopes}\", resource_metadata=\"{McpAuth.ResourceMetadataUrl(context.HttpContext)}\"";
        return Task.CompletedTask;
    }
}
