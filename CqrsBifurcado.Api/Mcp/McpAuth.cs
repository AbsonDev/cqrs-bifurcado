using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.AspNetCore.Authentication;
using ModelContextProtocol.Authentication;

namespace CqrsBifurcado.Api.Mcp;

/// <summary>
/// Wires the MCP resource server auth: agnóstico do AS (config-driven issuer/metadata),
/// Bearer tokens validados por audience = URI canônico do servidor MCP, issuer pinado exato,
/// JWKS via metadata do AS e ClockSkew curto.
/// </summary>
public static class McpAuth
{
    public const string Scheme = "McpBearer";
    public const string PolicyBase = "mcp:tools";

    public static string Issuer(IConfiguration config) =>
        config["MCP:Issuer"] ?? "https://idp.local/realms/cqrs";

    public static string ServerUri(IConfiguration config) =>
        config["MCP:ServerUri"] ?? "https://mcp.local/mcp";

    public static void ConfigureJwtBearer(JwtBearerOptions o, IConfiguration config)
    {
        var issuer = Issuer(config);
        var serverUri = ServerUri(config);
        o.Authority = issuer;
        o.MetadataAddress = config["MCP:MetadataAddress"] ?? $"{issuer.TrimEnd('/')}/.well-known/openid-configuration";
        o.BackchannelTimeout = TimeSpan.FromSeconds(5);
        o.RefreshInterval = TimeSpan.FromSeconds(30);
        o.MapInboundClaims = false;
        o.RequireHttpsMetadata = config.GetValue<bool>("MCP:RequireHttpsMetadata", true);
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidAudience = serverUri,
            IgnoreTrailingSlashWhenValidatingAudience = false,
            ValidIssuer = issuer,
            IssuerValidatorUsingConfiguration = (tokenIssuer, _, _, configuration) =>
                tokenIssuer == issuer && configuration?.Issuer == issuer
                    ? tokenIssuer
                    : throw new SecurityTokenInvalidIssuerException("Issuer inesperado"),
            ValidAlgorithms = (config["MCP:ValidAlgorithms"] ?? SecurityAlgorithms.RsaSha256).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries),
            ClockSkew = TimeSpan.FromSeconds(config.GetValue<int>("MCP:ClockSkewSeconds", 30)),
            NameClaimType = "sub",
            RoleClaimType = config["MCP:RoleClaimType"] ?? "roles",
        };
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = McpAuthEvents.OnTokenValidated,
            OnChallenge = McpAuthEvents.OnChallenge,
            OnForbidden = McpAuthEvents.OnForbidden,
        };
    }

    public static void ConfigureResourceMetadata(McpAuthenticationOptions options, IConfiguration config)
    {
        options.ResourceMetadata = new ProtectedResourceMetadata
        {
            Resource = ServerUri(config),
            AuthorizationServers = { Issuer(config) },
            ScopesSupported = { PolicyBase },
        };
        options.ForwardChallenge = Scheme;
        options.ForwardForbid = Scheme;
    }

    public static string ResourceMetadataUrl(HttpContext ctx) =>
        $"{ctx.Request.Scheme}://{ctx.Request.Host.ToUriComponent()}{ctx.Request.PathBase}/.well-known/oauth-protected-resource{ctx.Request.Path}";
}
