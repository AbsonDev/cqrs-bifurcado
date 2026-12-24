using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application.Commands;

public sealed record OrderItemInput(string Sku, int Quantity, decimal UnitPrice);

public sealed record CreateOrderCommand(string Customer, IReadOnlyList<OrderItemInput> Items) : ICommand<CreateOrderResult>;

public sealed record CreateOrderResult(Guid OrderId, decimal Total);

/// <summary>
/// Application Service (caso de uso): coordena, não decide regra de negócio.
/// Traduz o payload da borda para Value Objects do domínio e publica o evento.
/// </summary>
public sealed class CreateOrderHandler(
    IOrderRepository repository,
    IOrderProjection projection) : ICommandHandler<CreateOrderCommand, CreateOrderResult>
{
    public async Task<CreateOrderResult> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        var customer = new CustomerName(command.Customer);

        var items = command.Items
            .Select(i => new OrderItem(i.Sku, i.Quantity, i.UnitPrice))
            .ToList();

        var order = Order.Create(customer, items); // invariantes dentro do aggregate

        await repository.SaveAsync(order, ct);
        await projection.ProjectCreatedAsync(
            new OrderCreatedEvent(order.Id, order.Customer.Value, order.Total, order.Status, order.Items.ToList(), order.CreatedAt), ct);

        return new CreateOrderResult(order.Id, order.Total);
    }
}
