using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Net.Http.Headers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using CqrsBifurcado.Api;
using CqrsBifurcado.Api.Behaviors;
using CqrsBifurcado.Api.Mcp;
using CqrsBifurcado.Api.Jobs;
using CqrsBifurcado.Application;
using MediatR;
using CqrsBifurcado.Application.Commands;
using CqrsBifurcado.Application.Queries;
using CqrsBifurcado.Domain;
using CqrsBifurcado.Infrastructure;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.AspNetCore.Authentication;
using ModelContextProtocol.Server;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Fila SaaS API";
        document.Info.Version = "v1";
        document.Info.Description = "Engine único de fila de atendimento multitenant. Tenant no header X-Tenant; auth JWT bearer.";

        var bearerRef = new OpenApiSecuritySchemeReference("Bearer", document, null);
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        document.Security ??= new List<OpenApiSecurityRequirement>();
        document.Security.Add(new OpenApiSecurityRequirement { [bearerRef] = new List<string>() });

        foreach (var pathItem in document.Paths)
        {
            foreach (var op in pathItem.Value.Operations.Values)
            {
                if (pathItem.Key.StartsWith("/auth"))
                {
                    op.Security = new List<OpenApiSecurityRequirement>();
                }

                op.Responses ??= new OpenApiResponses();
                op.Responses["400"] = new OpenApiResponse { Description = "Validação/entrada inválida" };
                op.Responses["401"] = new OpenApiResponse { Description = "Não autenticado" };
                op.Responses["403"] = new OpenApiResponse { Description = "Tenant diverge ou role insuficiente" };
                op.Responses["409"] = new OpenApiResponse { Description = "Regra de negócio" };
                op.Tags = new HashSet<OpenApiTagReference>();
                var grupo = pathItem.Key.Trim('/').Split('/')[0];
                op.Tags.Add(new OpenApiTagReference($"#/tags/{grupo}"));
            }
        }
        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, _) =>
    {
        operation.Parameters = new List<IOpenApiParameter>();
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-Tenant",
            In = ParameterLocation.Header,
            Required = true,
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            Description = "Tenant da empresa (default, acme ou tenantId da empresa)"
        });

        var docProp = context.GetType().GetProperty("Document");
        var doc = docProp?.GetValue(context) as Microsoft.OpenApi.OpenApiDocument;
        if (doc?.Paths is not null)
        {
            foreach (var pathItem in doc.Paths)
            {
                foreach (var op2 in pathItem.Value.Operations.Values)
                {
                    if (pathItem.Key.StartsWith("/auth"))
                    {
                        op2.Security = new List<OpenApiSecurityRequirement>();
                    }

                    op2.Responses ??= new OpenApiResponses();
                    op2.Responses["400"] = new OpenApiResponse { Description = "Validação/entrada inválida" };
                    op2.Responses["401"] = new OpenApiResponse { Description = "Não autenticado" };
                    op2.Responses["403"] = new OpenApiResponse { Description = "Tenant diverge ou role insuficiente" };
                    op2.Responses["409"] = new OpenApiResponse { Description = "Regra de negócio" };
                    op2.Tags = new HashSet<OpenApiTagReference> { new OpenApiTagReference($"#/tags/{pathItem.Key.Trim('/').Split('/')[0]}") };
                }
            }
        }
        return Task.CompletedTask;
    });
});
builder.Services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase("auth"));
builder.Services.AddIdentity<AppUser, IdentityRole>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    o.AddPolicy(McpAuth.PolicyBase, policy => policy
        .RequireAuthenticatedUser()
        .AddAuthenticationSchemes(McpAuth.Scheme)
        .RequireAssertion(context => context.User.FindAll("scope")
            .SelectMany(claim => (claim.Value ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Contains(McpAuth.PolicyBase)));
});
builder.Services.AddAuthentication(o =>
{
    o.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    o.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
}).AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
                ObterChaveJwt(builder.Configuration)))
        };
    })
  .AddJwtBearer(McpAuth.Scheme, o => McpAuth.ConfigureJwtBearer(o, builder.Configuration))
  .AddMcp(options => McpAuth.ConfigureResourceMetadata(options, builder.Configuration));
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(EmitirSenhaHandler).Assembly);
    cfg.AddOpenBehavior(typeof(GateBehavior<,>));
});
builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
builder.Services.AddScoped<ITenantAccessor>(sp => sp.GetRequiredService<TenantContext>());
builder.Services.AddScoped<ITenantPolicyResolver, TenantPolicyResolver>();
builder.Services.AddSingleton<IClock>(CqrsBifurcado.Domain.SystemClock.Instancia);
builder.Services.AddScoped<IPainelReadModel>(sp =>
{
    var store = sp.GetRequiredService<InMemoryEventStore>();
    var tenant = sp.GetRequiredService<ITenantContext>().TenantId;
    var events = store.TodasAsStreams(tenant);
    var modelo = new SenhaReadModel(sp.GetRequiredService<IFilaDeAtendimento>());
    modelo.Replay(events);
    return modelo;
});
builder.Services.AddSingleton<InMemoryEventStore>();
builder.Services.AddScoped<ISenhaRepository, EventSourcedSenhaRepository>();
builder.Services.AddScoped<ISetorRepository, EventSourcedSetorRepository>();
builder.Services.AddScoped<IFilaDeAtendimento>(sp =>
{
    var opts = sp.GetRequiredService<ITenantPolicyResolver>().ParaTenant();
    return new FilaDeAtendimento(
        sp.GetRequiredService<ISenhaRepository>(),
        sp.GetRequiredService<IAgendamentoRepository>(),
        opts.CategoriaOrdem,
        opts.PrecedenciaAgendadoMinutos);
});
builder.Services.AddScoped<IAtendenteReadModel>(sp =>
{
    var store = sp.GetRequiredService<InMemoryEventStore>();
    var tenant = sp.GetRequiredService<ITenantContext>().TenantId;
    var events = store.TodasAsStreams(tenant);
    var modelo = new AtendenteReadModel();
    modelo.Replay(events);
    return modelo;
});
builder.Services.AddScoped<IAtendenteRepository, EventSourcedAtendenteRepository>();
builder.Services.AddScoped<IAgendamentoRepository, EventSourcedAgendamentoRepository>();
builder.Services.AddScoped<IServicoRepository, EventSourcedServicoRepository>();
builder.Services.AddScoped<IEmpresaRepository, EventSourcedEmpresaRepository>();
builder.Services.AddScoped<IClienteRepository, EventSourcedClienteRepository>();
builder.Services.Configure<FilaOptions>(builder.Configuration.GetSection("Fila"));
builder.Services.AddHostedService<FilaJob>();
builder.Services.AddHostedService<FilaAgendaJob>();

// ─── MCP server (Streamable HTTP stateless) ────────────────────────────
const string McpProtocolHeader = "MCP-Protocol-Version";
var mcpCorsOrigins = builder.Configuration.GetSection("MCP:CorsOrigins").Get<string[]>()
    ?? ["https://claude.ai", "https://chatgpt.com", "https://vscode.dev", "http://localhost"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpBrowserClient", policy =>
    {
        policy.WithOrigins(mcpCorsOrigins)
            .WithMethods("POST")
            .WithHeaders(HeaderNames.ContentType, HeaderNames.Authorization, McpProtocolHeader)
            .WithExposedHeaders(HeaderNames.WWWAuthenticate);
    });
});
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithToolsFromAssembly();

var app = builder.Build();

app.MapOpenApi().AllowAnonymous();
app.MapScalarApiReference().AllowAnonymous();

// seed multitenant: setores com guichês por tenant (streams chaveadas tenant|id)
var tenants = new[] { "default", "acme" };

foreach (var tenant in tenants)
{
    using var seedScope = app.Services.CreateScope();
    var seedTenant = seedScope.ServiceProvider.GetRequiredService<TenantContext>();
    seedTenant.TenantId = tenant;
    var mediator = seedScope.ServiceProvider.GetRequiredService<IMediator>();
    var nomeDemo = tenant == "default" ? "Empresa Padrão" : "Acme Ltda";
    await mediator.Send(new SeedCommand(tenant, nomeDemo));
}

using (var initScope = app.Services.CreateScope())
{
    var db = initScope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    var roleManager = initScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var tenant in new[] { "default", "acme" })
    {
        foreach (var role in new[] { "Admin", "Operador", "LeitorPainel" })
            await roleManager.CreateAsync(new IdentityRole($"{role}@{tenant}"));
    }
}

// demo admin: rotas admin (/atendentes*, /empresas/{tenant}/unidades, /servicos*) so sao testaveis com Admin@{tenant}.
// Seed so em Development/Demo, nunca producao (gate de ambiente); senha via config do ambiente
// DemoAdmin:Password (variavel DemoAdmin__Password, user-secrets ou appsettings local), nunca literal na fonte;
// credencial publica de teste/demo documentada no README por decisao.
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Demo"))
{
    using var demoScope = app.Services.CreateScope();
    var userManager = demoScope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    var configDemo = demoScope.ServiceProvider.GetRequiredService<IConfiguration>();
    const string emailDemo = "admin@acme.com";
    const string tenantDemo = "acme";
    const string papelDemo = "Admin@acme";
    var senhaDemo = configDemo["DemoAdmin:Password"];
    if (string.IsNullOrWhiteSpace(senhaDemo))
    {
        app.Logger.LogWarning("DemoAdmin:Password nao configurado: seed admin demo ignorado ({ambiente}).",
            app.Environment.EnvironmentName);
    }
    else
    {
        var existente = await userManager.FindByEmailAsync(emailDemo);
        if (existente is not null && existente.TenantId != tenantDemo)
        {
            app.Logger.LogWarning("Email {email} ja existe no tenant {tenant}: seed admin demo ignorado.",
                emailDemo, existente.TenantId);
        }
        else
        {
            AppUser? demoAdmin = existente;
            if (demoAdmin is null)
            {
                var novo = new AppUser { UserName = emailDemo, Email = emailDemo, TenantId = tenantDemo };
                var criado = await userManager.CreateAsync(novo, senhaDemo);
                if (!criado.Succeeded)
                {
                    foreach (var erro in criado.Errors)
                        app.Logger.LogWarning("Seed admin demo falhou: {descricao}", erro.Description);
                }
                else
                {
                    demoAdmin = novo;
                }
            }
            if (demoAdmin is not null && !await userManager.IsInRoleAsync(demoAdmin, papelDemo))
            {
                var papel = await userManager.AddToRoleAsync(demoAdmin, papelDemo);
                if (!papel.Succeeded)
                {
                    foreach (var erro in papel.Errors)
                        app.Logger.LogWarning("Seed papel {papel} falhou: {descricao}", papelDemo, erro.Description);
                }
            }
        }
    }
}

app.Use(async (context, next) =>
{
    // /mcp leva tenant exclusivamente do access token: header X-Tenant nao existe la.
    if (!context.Request.Path.StartsWithSegments("/mcp"))
    {
        var tenant = context.Request.Headers["X-Tenant"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(tenant)) tenant = "default";
        var tc = context.RequestServices.GetRequiredService<TenantContext>();
        tc.TenantId = tenant.Trim();
    }
    await next();
});

app.UseCors();
// DNS rebinding: browser requests de outras origens sao rejeitadas no /mcp (espec Streamable HTTP).
app.Use(async (context, next) =>
{
    var origin = context.Request.Headers.Origin.ToString();
    if (origin.Length > 0 && context.Request.Path.StartsWithSegments("/mcp")
        && !mcpCorsOrigins.Contains(origin))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    await next();
});

app.UseMcpScopeGate();
app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var endpoint = context.GetEndpoint();
    var allowAnon = endpoint?.Metadata.GetMetadata<IAllowAnonymous>() is not null;
    if (!allowAnon && context.User.Identity?.IsAuthenticated == true && !context.Request.Path.StartsWithSegments("/mcp"))
    {
        var tokenTenant = context.User.FindFirst("tenant")?.Value;
        var headerTenant = context.Request.Headers["X-Tenant"].FirstOrDefault() ?? "default";
        if (tokenTenant != headerTenant)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "Tenant do token diverge do header." });
            return;
        }

        var roles = context.User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();
        var roleTenant = (string prefix) => roles.Contains($"{prefix}@{headerTenant}");

        var pedeAdmin = context.Request.Path.StartsWithSegments("/atendentes")
            || context.Request.Path.StartsWithSegments("/empresas")
            || context.Request.Path.StartsWithSegments("/servicos");
        var pedeOperador = context.Request.Path.StartsWithSegments("/senhas")
            || context.Request.Path.StartsWithSegments("/guiches")
            || context.Request.Path.StartsWithSegments("/agendamentos");

        if (pedeAdmin && !roleTenant("Admin"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "Acesso admin do tenant requerido." });
            return;
        }
        if (pedeOperador && !roleTenant("Admin") && !roleTenant("Operador"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "Acesso operador do tenant requerido." });
            return;
        }
    }
    await next();
});

// /mcp: tenant exclusivamente do claim do access token; nunca header, nunca fallback default silencioso.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/mcp") && context.User.Identity?.IsAuthenticated == true)
    {
        var tenant = context.User.FindFirst(McpAuthEvents.TenantClaim)?.Value;
        if (string.IsNullOrWhiteSpace(tenant))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.ChallengeAsync(McpAuth.Scheme);
            return;
        }
        var tc = context.RequestServices.GetRequiredService<TenantContext>();
        tc.TenantId = tenant.Trim();
    }
    await next();
});


// ─── COMMANDS ──────────────────────────────────────────────────────

app.MapPost("/senhas", async (EmitirSenhaCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/senhas/{result.SenhaId}", result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/guiches/{guicheId:guid}/chamar", async (Guid guicheId, ChamarProximaBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new ChamarProximaCommand(body.SetorId, guicheId));
        return Results.Ok(result);
    }
    catch (FilaVaziaException)
    {
        return Results.NoContent();
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/senhas/{senhaId:guid}/comparecer", async (Guid senhaId, ComparecerBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new RegistrarComparecimentoCommand(senhaId, body.GuicheId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/senhas/{senhaId:guid}/encerrar", async (Guid senhaId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new EncerrarAtendimentoCommand(senhaId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/senhas/{senhaId:guid}/desistir", async (Guid senhaId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new DesistirDaFilaCommand(senhaId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/senhas/{senhaId:guid}/transferir", async (Guid senhaId, TransferirBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new TransferirSenhaCommand(senhaId, body.SetorDestino));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/atendentes", async (CadastrarAtendenteCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/atendentes/{result.AtendenteId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/atendentes/{atendenteId:guid}/alocar", async (Guid atendenteId, AlocarBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new AlocarAtendenteCommand(atendenteId, body.GuicheId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/atendentes/{atendenteId:guid}/desalocar", async (Guid atendenteId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new DesalocarAtendenteCommand(atendenteId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/atendentes/{atendenteId:guid}/escalar", async (Guid atendenteId, EscalarBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new EscalarAtendenteCommand(atendenteId, body.Turno));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/atendentes/{atendenteId:guid}/desescalar", async (Guid atendenteId, EscalarBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new DesescalarAtendenteCommand(atendenteId, body.Turno));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

// ─── QUERIES ────────────────────────────────────────────────────────

app.MapGet("/setores", async (IMediator mediator) =>
{
    var setores = await mediator.Send(new SetoresQuery());
    return Results.Ok(setores);
}).AllowAnonymous();

app.MapGet("/atendentes", async (Guid? setorId, IMediator mediator) =>
{
    var lista = await mediator.Send(new ListarAtendentesQuery(setorId));
    return Results.Ok(lista);
});

app.MapGet("/painel/{setorId:guid}", async (Guid setorId, IMediator mediator) =>
{
    var painel = await mediator.Send(new PainelDoSetorQuery(setorId));
    return Results.Ok(painel);
}).AllowAnonymous();

app.MapPost("/auth/register", async (AuthBody body, UserManager<AppUser> userManager, ITenantContext tenant) =>
{
    var user = new AppUser { UserName = body.Email, Email = body.Email, TenantId = tenant.TenantId };
    var result = await userManager.CreateAsync(user, body.Password);
    if (!result.Succeeded)
        return Results.BadRequest(result.Errors.Select(e => e.Description));

    if (result.Succeeded)
        await userManager.AddToRoleAsync(user, $"Operador@{tenant.TenantId}");

    return Results.Ok(new { user.Id, tenant.TenantId });
}).AllowAnonymous();

app.MapPost("/auth/login", async (AuthBody body, UserManager<AppUser> userManager) =>
{
    var user = await userManager.FindByEmailAsync(body.Email);
    if (user is null)
    {
        var fake = new AppUser { UserName = body.Email };
        await userManager.CheckPasswordAsync(fake, body.Password);
        return Results.Unauthorized();
    }
    if (!await userManager.CheckPasswordAsync(user, body.Password))
        return Results.Unauthorized();

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id),
        new(ClaimTypes.Email, user.Email!),
        new("tenant", user.TenantId)
    };
    foreach (var role in await userManager.GetRolesAsync(user))
        claims.Add(new(ClaimTypes.Role, role));

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ObterChaveJwt(builder.Configuration)));
    var token = new JwtSecurityToken(
        expires: DateTime.UtcNow.AddHours(1),
        signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        claims: claims);
    var escrita = new JwtSecurityTokenHandler().WriteToken(token);

    return Results.Ok(new { token = escrita });
}).AllowAnonymous();

app.MapPost("/auth/change-password", async (ChangeBody body, UserManager<AppUser> userManager, ClaimsPrincipal usuario) =>
{
    var user = await userManager.GetUserAsync(usuario);
    if (user is null) return Results.Unauthorized();

    var result = await userManager.ChangePasswordAsync(user, body.Atual, body.Nova);
    if (!result.Succeeded)
        return Results.BadRequest(result.Errors.Select(e => e.Description));

    return Results.Ok(new { ok = true });
});

app.MapPost("/auth/forgot-password", async (EmailBody body, UserManager<AppUser> userManager) =>
{
    var user = await userManager.FindByEmailAsync(body.Email);
    if (user is null)
        return Results.Ok(new { ok = true, token = DummyToken() });

    var token = await userManager.GeneratePasswordResetTokenAsync(user);
    return Results.Ok(new { ok = true, token });
}).AllowAnonymous();

app.MapPost("/auth/reset-password", async (ResetBody body, UserManager<AppUser> userManager) =>
{
    var user = await userManager.FindByEmailAsync(body.Email);
    if (user is null) return Results.BadRequest(new[] { "Falha ao resetar senha." });

    var result = await userManager.ResetPasswordAsync(user, body.Token, body.Nova);
    if (!result.Succeeded)
        return Results.BadRequest(new[] { "Falha ao resetar senha." });

    return Results.Ok(new { ok = true });
}).AllowAnonymous();

app.MapPost("/empresas", async (EmpresaBody body) =>
{
    try
    {
        using var scope = app.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<TenantContext>();
        var tenantId = Guid.NewGuid().ToString();
        tc.TenantId = tenantId;
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new CriarEmpresaCommand(body.Nome, body.Cnpj, body.Logradouro, body.Numero, body.Cidade, body.Uf, body.Cep));
        return Results.Created($"/empresas/{tenantId}", new { tenantId, unidadeId = result.UnidadeId, empresaId = result.EmpresaId });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).AllowAnonymous();

app.MapPost("/empresas/{tenantId}/unidades", async (string tenantId, UnidadeBody body) =>
{
    try
    {
        using var scope = app.Services.CreateScope();
        var tc = scope.ServiceProvider.GetRequiredService<TenantContext>();
        tc.TenantId = tenantId;
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new CriarUnidadeCommand(body.Nome, body.Logradouro, body.Numero, body.Cidade, body.Uf, body.Cep));
        return Results.Created($"/empresas/{tenantId}/unidades/{result.UnidadeId}", new { tenantId, unidadeId = result.UnidadeId });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/clientes", async (ClienteBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new CadastrarClienteCommand(body.Nome, body.Email, body.Telefone));
        return Results.Created($"/clientes/{result.ClienteId}", new { clienteId = result.ClienteId });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).AllowAnonymous();

app.MapPost("/agendamentos", async (MarcarAgendamentoCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/agendamentos/{result.AgendamentoId}", result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/agendamentos/{agendamentoId:guid}/cancelar", async (Guid agendamentoId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new CancelarAgendamentoCommand(agendamentoId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/agendamentos/{agendamentoId:guid}/atender", async (Guid agendamentoId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new AtenderAgendamentoCommand(agendamentoId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/agendamentos/{agendamentoId:guid}/no-show", async (Guid agendamentoId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new MarcarNoShowCommand(agendamentoId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});





app.MapPost("/servicos", async (CadastrarServicoCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/servicos/{result.ServicoId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/servicos", async (IMediator mediator) =>
{
    var lista = await mediator.Send(new ListarServicosQuery());
    return Results.Ok(lista);
});

app.MapPut("/servicos/{servicoId:guid}", async (Guid servicoId, EditarServicoBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new EditarServicoCommand(servicoId, body.Nome, body.DuracaoMinutos, body.Especialidade, body.Sala, body.Categoria));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/servicos/{servicoId:guid}/desativar", async (Guid servicoId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new DesativarServicoCommand(servicoId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/servicos/{servicoId:guid}/reativar", async (Guid servicoId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new ReativarServicoCommand(servicoId));
        return Results.Ok(result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/quiosque/agendamentos", async (MarcarAgendamentoCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/quiosque/agendamentos/{result.AgendamentoId}", result);
    }
    catch (RegraDeNegocioException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}).AllowAnonymous();

static string ObterChaveJwt(IConfiguration config)
{
    var chave = config["Jwt:Key"];
    if (string.IsNullOrWhiteSpace(chave))
        throw new InvalidOperationException("Jwt:Key obrigatório (appsettings/ambiente).");
    return chave;
}

static string DummyToken()
{
    var bytes = new byte[64];
    Random.Shared.NextBytes(bytes);
    return Convert.ToBase64String(bytes);
}

// ─── MCP Streamable HTTP ─────────────────────────────────────────────
app.MapMcp("/mcp")
    .RequireAuthorization(McpAuth.PolicyBase)
    .RequireCors("McpBrowserClient");

// só 2026-07-28: GET/DELETE do endpoint MCP -> 405 (espec Streamable HTTP, revisões anteriores).
app.MapGet("/mcp", () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed)).AllowAnonymous();
app.MapDelete("/mcp", () => Results.StatusCode(StatusCodes.Status405MethodNotAllowed)).AllowAnonymous();

app.Run();

public record ChamarProximaBody(Guid SetorId);
public record ComparecerBody(Guid GuicheId);
public record TransferirBody(Guid SetorDestino);
public record AlocarBody(Guid GuicheId);
public record EscalarBody(Turno Turno);
public record AuthBody(string Email, string Password);
public record EditarServicoBody(string Nome, int DuracaoMinutos, string? Especialidade, string? Sala, string? Categoria);
public record EmpresaBody(string Nome, string? Cnpj, string Logradouro, string Numero, string Cidade, string Uf, string Cep);
public record ClienteBody(string Nome, string Email, string? Telefone);
public record UnidadeBody(string Nome, string Logradouro, string Numero, string Cidade, string Uf, string Cep);
public record ChangeBody(string Atual, string Nova);
public record EmailBody(string Email);
public record ResetBody(string Email, string Token, string Nova);
