using CqrsBifurcado.Api.Dispatchers;
using CqrsBifurcado.Application;
using CqrsBifurcado.Application.Commands;
using CqrsBifurcado.Application.Queries;
using CqrsBifurcado.Application.ReadModels;
using CqrsBifurcado.Domain;
using CqrsBifurcado.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCqrs(typeof(CreateOrderHandler).Assembly);
builder.Services.AddSingleton<OrderReadModelProjection>();
builder.Services.AddSingleton<IOrderReadModel>(sp => sp.GetRequiredService<OrderReadModelProjection>());
builder.Services.AddSingleton<IEventSubscriber>(sp => sp.GetRequiredService<OrderReadModelProjection>());
builder.Services.AddSingleton<InMemoryEventStore>();
builder.Services.AddSingleton<IOrderRepository, EventSourcedOrderRepository>();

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
        var result = await bus.Send(command);
        return Results.Created($"/orders/{result.OrderId}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapPost("/orders/{orderId:guid}/cancel", async (Guid orderId, ICommandDispatcher bus) =>
{
    var result = await bus.Send(new CancelOrderCommand(orderId));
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
