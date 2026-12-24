using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record CancelOrderCommand(Guid OrderId) : ICommand<CancelOrderResult>;

public sealed record CancelOrderResult(bool Success, string Reason);

public sealed class CancelOrderHandler(
    IOrderRepository repository,
    IOrderProjection projection) : ICommandHandler<CancelOrderCommand, CancelOrderResult>
{
    public async Task<CancelOrderResult> HandleAsync(CancelOrderCommand command, CancellationToken ct = default)
    {
        var order = await repository.GetAsync(command.OrderId, ct);

        if (order is null)
            return new CancelOrderResult(false, "Pedido não encontrado.");

        try
        {
            order.Cancel(); // transição protegida pelo aggregate
        }
        catch (InvalidOperationException ex)
        {
            return new CancelOrderResult(false, ex.Message);
        }

        await repository.SaveAsync(order, ct);
        await projection.ProjectCancelledAsync(new OrderCancelledEvent(order.Id), ct);

        return new CancelOrderResult(true, "Pedido cancelado.");
    }
}
