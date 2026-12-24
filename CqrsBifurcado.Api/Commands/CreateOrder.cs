using CqrsBifurcado.Api.Domain;
using CqrsBifurcado.Api.Persistence;

namespace CqrsBifurcado.Api.Commands;

public sealed record OrderItemInput(string Sku, int Quantity, decimal UnitPrice);

public sealed record CreateOrderCommand(string Customer, IReadOnlyList<OrderItemInput> Items) : ICommand<CreateOrderResult>;

public sealed record CreateOrderResult(Guid OrderId, decimal Total);

public sealed class CreateOrderHandler(
    InMemoryOrderStore writeStore,
    OrderReadModel readModel) : ICommandHandler<CreateOrderCommand, CreateOrderResult>
{
    public Task<CreateOrderResult> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        // ---- lado da escrita: validação + regras de negócio ----
        if (string.IsNullOrWhiteSpace(command.Customer))
            throw new InvalidOperationException("Cliente é obrigatório.");

        if (command.Items.Count == 0)
            throw new InvalidOperationException("O pedido precisa de ao menos um item.");

        foreach (var item in command.Items)
        {
            if (item.Quantity <= 0) throw new InvalidOperationException($"Quantidade inválida para {item.Sku}.");
            if (item.UnitPrice < 0) throw new InvalidOperationException($"Preço inválido para {item.Sku}.");
        }

        var items = command.Items
            .Select(i => new OrderItem(i.Sku, i.Quantity, i.UnitPrice))
            .ToList();

        var order = new Order(
            Id: Guid.NewGuid(),
            Customer: command.Customer.Trim(),
            Items: items,
            Status: OrderStatus.Draft,
            CreatedAt: DateTime.UtcNow);

        writeStore.Add(order);
        readModel.Apply(order); // projeta o estado no modelo de leitura

        return Task.FromResult(new CreateOrderResult(order.Id, order.Total));
    }
}
