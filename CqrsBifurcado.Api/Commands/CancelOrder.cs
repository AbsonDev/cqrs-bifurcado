using CqrsBifurcado.Api.Domain;
using CqrsBifurcado.Api.Persistence;

namespace CqrsBifurcado.Api.Commands;

public sealed record CancelOrderCommand(Guid OrderId) : ICommand<CancelOrderResult>;

public sealed record CancelOrderResult(bool Success, string Reason);

public sealed class CancelOrderHandler(
    InMemoryOrderStore writeStore,
    OrderReadModel readModel) : ICommandHandler<CancelOrderCommand, CancelOrderResult>
{
    public Task<CancelOrderResult> HandleAsync(CancelOrderCommand command, CancellationToken ct = default)
    {
        var order = writeStore.Get(command.OrderId);

        if (order is null)
            return Task.FromResult(new CancelOrderResult(false, "Pedido não encontrado."));

        // regra de negócio do lado da escrita: só cancela rascunho ou confirmado
        if (order.Status is not (OrderStatus.Draft or OrderStatus.Confirmed))
            return Task.FromResult(new CancelOrderResult(false,
                $"Pedido {order.Status} não pode ser cancelado."));

        order.Cancel();
        readModel.Apply(order);

        return Task.FromResult(new CancelOrderResult(true, "Pedido cancelado."));
    }
}
