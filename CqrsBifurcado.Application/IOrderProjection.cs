using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application;

/// <summary>
/// Projeção do lado da leitura: consome fatos de domínio e denormaliza.
/// Implementação (memória, listener de fila...) mora na Infrastructure.
/// </summary>
public interface IOrderProjection
{
    Task ProjectCreatedAsync(OrderCreatedEvent e, CancellationToken ct = default);
    Task ProjectCancelledAsync(OrderCancelledEvent e, CancellationToken ct = default);
}
