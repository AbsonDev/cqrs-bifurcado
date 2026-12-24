using CqrsBifurcado.Api.Commands;
using CqrsBifurcado.Api.Domain;
using CqrsBifurcado.Api.Dispatchers;
using CqrsBifurcado.Api.Persistence;
using CqrsBifurcado.Api.Queries;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCqrs(typeof(Program).Assembly);
builder.Services.AddSingleton<InMemoryOrderStore>();
builder.Services.AddSingleton<OrderReadModel>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// ─── LADO DOS COMMANDS (escrita) ─────────────────────────────────────

app.MapPost("/orders", async (CreateOrderCommand command, ICommandDispatcher bus) =>
{
    try
    {
        var result = await bus.Send(command); // CreateOrderResult
        return Results.Created($"/orders/{result.OrderId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/orders/{orderId:guid}/cancel", async (Guid orderId, ICommandDispatcher bus) =>
{
    var result = await bus.Send(new CancelOrderCommand(orderId)); // CancelOrderResult
    return result.Success ? Results.Ok(result) : Results.Conflict(result);
});

// ─── LADO DAS QUERIES (leitura) ──────────────────────────────────────

app.MapGet("/orders", async (string? status, IQueryDispatcher bus) =>
{
    OrderStatus? parsed = status is null
        ? null
        : Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var s) ? s : null;

    var orders = await bus.Execute(new ListOrdersQuery(parsed));
    return Results.Ok(orders);
});

app.MapGet("/orders/{orderId:guid}", async (Guid orderId, IQueryDispatcher bus) =>
{
    var order = await bus.Execute(new GetOrderByIdQuery(orderId));
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.MapGet("/orders/dashboard", async (IQueryDispatcher bus) =>
{
    var dashboard = await bus.Execute(new DashboardQuery());
    return Results.Ok(dashboard);
});

app.Run();
