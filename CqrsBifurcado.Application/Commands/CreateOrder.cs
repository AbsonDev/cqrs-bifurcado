using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record OrderItemInput(string Sku, int Quantity, decimal UnitPrice);

public sealed record CreateOrderCommand(string Customer, IReadOnlyList<OrderItemInput> Items) : ICommand<CreateOrderResult>;

public sealed record CreateOrderResult(Guid OrderId, decimal Total);

/// <summary>
/// Application Service (caso de uso): coordena, não decide regra de negócio.
/// O aggregate emite o evento; o repositório event-sourced persiste os fatos.
/// </summary>
public sealed class CreateOrderHandler(IOrderRepository repository)
    : ICommandHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        var customer = new CustomerName(command.Customer);

        var items = command.Items
            .Select(i => new OrderItem(i.Sku, i.Quantity, i.UnitPrice))
            .ToList();

        var order = Order.Create(customer, items); // invariantes + evento dentro do aggregate

        await repository.SaveAsync(order, ct);

        return new CreateOrderResult(order.Id, order.Total);
    }
}
