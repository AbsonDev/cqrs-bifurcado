using CqrsBifurcado.Api.Behaviors;
using CqrsBifurcado.Api.Jobs;
using CqrsBifurcado.Application;
using MediatR;
using CqrsBifurcado.Application.Commands;
using CqrsBifurcado.Application.Queries;
using CqrsBifurcado.Domain;
using CqrsBifurcado.Evento.EsperaVirtual.Application.Commands;
using CqrsBifurcado.Evento.EsperaVirtual.Domain;
using CqrsBifurcado.Evento.EsperaVirtual.Infrastructure;
using CqrsBifurcado.Evento.OperacaoPortaria.Application.Commands;
using CqrsBifurcado.Evento.OperacaoPortaria.Domain;
using CqrsBifurcado.Evento.OperacaoPortaria.Infrastructure;
using CqrsBifurcado.Evento.Credenciamento.Application.Commands;
using CqrsBifurcado.Evento.Credenciamento.Domain;
using CqrsBifurcado.Evento.Credenciamento.Infrastructure;
using CqrsBifurcado.Banco.Application;
using CqrsBifurcado.Banco.Application.Commands;
using CqrsBifurcado.Banco.Domain;
using CqrsBifurcado.Banco.Infrastructure;
using CqrsBifurcado.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(EmitirSenhaHandler).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(CriarEsperaHandler).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(AbrirPortariaHandler).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(CarregarListaHandler).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(EmitirBancoSenhaHandler).Assembly);
    cfg.AddOpenBehavior(typeof(GateBehavior<,>));
});
builder.Services.AddSingleton<SenhaReadModel>();
builder.Services.AddSingleton<IPainelReadModel>(sp => sp.GetRequiredService<SenhaReadModel>());
builder.Services.AddSingleton<IEventSubscriber>(sp => sp.GetRequiredService<SenhaReadModel>());
builder.Services.AddSingleton<InMemoryEventStore>();
builder.Services.AddSingleton<ISenhaRepository, EventSourcedSenhaRepository>();
builder.Services.AddSingleton<ISetorRepository, EventSourcedSetorRepository>();
builder.Services.AddSingleton<FilaDeAtendimento>();
builder.Services.AddSingleton<AtendenteReadModel>();
builder.Services.AddSingleton<IAtendenteReadModel>(sp => sp.GetRequiredService<AtendenteReadModel>());
builder.Services.AddSingleton<IEventSubscriber>(sp => sp.GetRequiredService<AtendenteReadModel>());
builder.Services.AddSingleton<IAtendenteRepository, EventSourcedAtendenteRepository>();
builder.Services.AddSingleton<InMemoryEsperaStore>();
builder.Services.AddSingleton<IEsperaRepository, EventSourcedEsperaRepository>();
builder.Services.AddSingleton<InMemoryPortariaStore>();
builder.Services.AddSingleton<IPortariaRepository, EventSourcedPortariaRepository>();
builder.Services.AddSingleton<InMemoryCredStore>();
builder.Services.AddSingleton<ICredenciamentoRepository, EventSourcedCredRepository>();
builder.Services.AddSingleton<InMemoryBancoStore>();
builder.Services.AddSingleton<ISenhaBancoRepository, EventSourcedSenhaBancoRepository>();
builder.Services.AddSingleton<ISetorBancoRepository, EventSourcedSetorBancoRepository>();
builder.Services.AddSingleton<FilaBanco>();
builder.Services.Configure<FilaBancoOptions>(builder.Configuration.GetSection("Banco"));
builder.Services.AddHostedService<BancoSlaJob>();
builder.Services.Configure<FilaOptions>(builder.Configuration.GetSection("Fila"));
builder.Services.AddHostedService<FilaJob>();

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
    new Guiche(Guid.Parse("20000000-0000-0000-0000-000000000001"), "P1"),
    new Guiche(Guid.Parse("20000000-0000-0000-0000-000000000002"), "P2")
}));
await setorRepo.SaveAsync(Setor.Criar(suporte, "Suporte", new[]
{
    new Guiche(Guid.Parse("20000000-0000-0000-0000-000000000003"), "S1")
}));

// seed banco
var setorBancoRepo = app.Services.GetRequiredService<ISetorBancoRepository>();
await setorBancoRepo.SaveAsync(SetorBanco.Criar(Guid.Parse("80000000-0000-0000-0000-000000000001"), "Atendimento", new[]
{
    Guid.Parse("81000000-0000-0000-0000-000000000001"),
    Guid.Parse("81000000-0000-0000-0000-000000000002")
}));

// ─── COMMANDS ──────────────────────────────────────────────────────

app.MapPost("/senhas", async (EmitirSenhaCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/senhas/{result.SenhaId}", result);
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

app.MapPost("/espera-virtual/lotes", async (CriarEsperaCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/espera-virtual/lotes/{result.LoteId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/espera-virtual/lotes/{loteId:guid}/entrar", async (Guid loteId, EntrarBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new EntrarNaEsperaCommand(loteId, body.Email));
        return Results.Ok(result);
    }
    catch (RegraEsperaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/espera-virtual/lotes/{loteId:guid}/liberar", async (Guid loteId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new LiberarLoteCommand(loteId));
        return Results.Ok(result);
    }
    catch (RegraEsperaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/espera-virtual/lotes/{loteId:guid}/checkout", async (Guid loteId, EntrarBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new CheckoutCommand(loteId, body.Email));
        return Results.Ok(result);
    }
    catch (RegraEsperaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/portaria/salas", async (AbrirPortariaCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/portaria/salas/{result.SalaId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/portaria/salas/{salaId:guid}/entrada", async (Guid salaId, IngressoBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new RegistrarEntradaCommand(salaId, body.IngressoId));
        return Results.Ok(result);
    }
    catch (RegraPortariaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/portaria/salas/{salaId:guid}/saida", async (Guid salaId, IngressoBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new RegistrarSaidaCommand(salaId, body.IngressoId));
        return Results.Ok(result);
    }
    catch (RegraPortariaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/portaria/salas/{salaId:guid}/reentrada", async (Guid salaId, ReentradaBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new RegistrarReentradaCommand(salaId, body.IngressoId, body.SeloSetor));
        return Results.Ok(result);
    }
    catch (RegraPortariaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/portaria/salas/{salaId:guid}/lotes/liberar", async (Guid salaId, LoteBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new LiberarLoteEntradaCommand(salaId, body.Lote));
        return Results.Ok(result);
    }
    catch (RegraPortariaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/portaria/salas/{salaId:guid}/lotes/encerrar", async (Guid salaId, LoteBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new EncerrarLoteEntradaCommand(salaId, body.Lote));
        return Results.Ok(result);
    }
    catch (RegraPortariaException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/credenciamento/eventos/{eventoId:guid}/lista", async (Guid eventoId, PassesBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new CarregarListaCommand(eventoId, body.Passes));
        return Results.Created($"/credenciamento/eventos/{result.EventoId}/lista", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/credenciamento/eventos/{eventoId:guid}/credenciar", async (Guid eventoId, PassIdBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new CredenciarCommand(eventoId, body.PassId));
        return Results.Ok(result);
    }
    catch (RegraCredException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/credenciamento/eventos/{eventoId:guid}/reemitir", async (Guid eventoId, ReemitirBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new ReemitirPassCommand(eventoId, body.PassAntigo, body.PassNovo));
        return Results.Ok(result);
    }
    catch (RegraCredException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/banco/senhas", async (EmitirBancoSenhaCommand command, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(command);
        return Results.Created($"/banco/senhas/{result.SenhaId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/banco/guiches/{guicheId:guid}/chamar", async (Guid guicheId, BancoSetorBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new ChamarBancoCommand(body.SetorId, guicheId));
        return Results.Ok(result);
    }
    catch (RegraBancoException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/banco/senhas/{senhaId:guid}/comparecer", async (Guid senhaId, BancoGuicheBody body, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new RegistrarComparecimentoBancoCommand(senhaId, body.GuicheId));
        return Results.Ok(result);
    }
    catch (RegraBancoException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/banco/senhas/{senhaId:guid}/encerrar", async (Guid senhaId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new EncerrarAtendimentoBancoCommand(senhaId));
        return Results.Ok(result);
    }
    catch (RegraBancoException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/banco/senhas/{senhaId:guid}/desistir", async (Guid senhaId, IMediator mediator) =>
{
    try
    {
        var result = await mediator.Send(new DesistirDaFilaBancoCommand(senhaId));
        return Results.Ok(result);
    }
    catch (RegraBancoException ex)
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
});

app.MapGet("/atendentes", async (Guid? setorId, IMediator mediator) =>
{
    var lista = await mediator.Send(new ListarAtendentesQuery(setorId));
    return Results.Ok(lista);
});

app.MapGet("/painel/{setorId:guid}", async (Guid setorId, IMediator mediator) =>
{
    var painel = await mediator.Send(new PainelDoSetorQuery(setorId));
    return Results.Ok(painel);
});

app.Run();

public record ChamarProximaBody(Guid SetorId);
public record ComparecerBody(Guid GuicheId);
public record TransferirBody(Guid SetorDestino);
public record AlocarBody(Guid GuicheId);
public record EscalarBody(Turno Turno);
public record EntrarBody(string Email);
public record IngressoBody(Guid IngressoId);
public record ReentradaBody(Guid IngressoId, string SeloSetor);
public record LoteBody(int Lote);
public record PassesBody(IReadOnlyList<Guid> Passes);
public record PassIdBody(Guid PassId);
public record ReemitirBody(Guid PassAntigo, Guid PassNovo);
public record BancoSetorBody(Guid SetorId);
public record BancoGuicheBody(Guid GuicheId);
