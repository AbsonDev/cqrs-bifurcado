using CqrsBifurcado.Api.Dispatchers;
using CqrsBifurcado.Application;
using CqrsBifurcado.Application.Commands;
using CqrsBifurcado.Application.Queries;
using CqrsBifurcado.Domain;
using CqrsBifurcado.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCqrs(typeof(EmitirSenhaHandler).Assembly);
builder.Services.AddSingleton<SenhaReadModel>();
builder.Services.AddSingleton<IPainelReadModel>(sp => sp.GetRequiredService<SenhaReadModel>());
builder.Services.AddSingleton<IEventSubscriber>(sp => sp.GetRequiredService<SenhaReadModel>());
builder.Services.AddSingleton<InMemoryEventStore>();
builder.Services.AddSingleton<ISenhaRepository, EventSourcedSenhaRepository>();
builder.Services.AddSingleton<ISetorRepository, EventSourcedSetorRepository>();
builder.Services.AddSingleton<FilaDeAtendimento>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// seed: setores com guichês
var setorRepo = app.Services.GetRequiredService<ISetorRepository>();
var caixa = Guid.Parse("10000000-0000-0000-0000-000000000001");
var suporte = Guid.Parse("10000000-0000-0000-0000-000000000002");
await setorRepo.SaveAsync(Setor.Criar(caixa, "Caixa", new[]
{
    Guid.Parse("20000000-0000-0000-0000-000000000001"),
    Guid.Parse("20000000-0000-0000-0000-000000000002")
}));
await setorRepo.SaveAsync(Setor.Criar(suporte, "Suporte", new[]
{
    Guid.Parse("20000000-0000-0000-0000-000000000003")
}));

// ─── COMMANDS ──────────────────────────────────────────────────────

app.MapPost("/senhas", async (EmitirSenhaCommand command, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(command);
        return Results.Created($"/senhas/{result.SenhaId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/guiches/{guicheId:guid}/chamar", async (Guid guicheId, ChamarProximaBody body, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(new ChamarProximaCommand(body.SetorId, guicheId));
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

app.MapPost("/senhas/{senhaId:guid}/comparecer", async (Guid senhaId, ComparecerBody body, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(new RegistrarComparecimentoCommand(senhaId, body.GuicheId));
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

app.MapPost("/senhas/{senhaId:guid}/encerrar", async (Guid senhaId, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(new EncerrarAtendimentoCommand(senhaId));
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

app.MapPost("/senhas/{senhaId:guid}/desistir", async (Guid senhaId, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(new DesistirDaFilaCommand(senhaId));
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

app.MapPost("/senhas/{senhaId:guid}/transferir", async (Guid senhaId, TransferirBody body, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(new TransferirSenhaCommand(senhaId, body.SetorDestino));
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

app.MapGet("/setores", async (IQueryDispatcher bus) =>
{
    var setores = await bus.Execute(new SetoresQuery());
    return Results.Ok(setores);
});

app.MapGet("/painel/{setorId:guid}", async (Guid setorId, IQueryDispatcher bus) =>
{
    var painel = await bus.Execute(new PainelDoSetorQuery(setorId));
    return Results.Ok(painel);
});

app.Run();

public record ChamarProximaBody(Guid SetorId);
public record ComparecerBody(Guid GuicheId);
public record TransferirBody(Guid SetorDestino);
