using System.Reflection;
using CqrsBifurcado.Application.Commands;

namespace CqrsBifurcado.Api.Dispatchers;

public interface ICommandDispatcher
{
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default);
}

/// <summary>
/// Roteia o comando até o handler registrado (camada de Application).
/// Gate global: serializa commands em memória, eliminando a corrida
/// chama-próxima/emissão (fix OCR medium #1) e tornando a sequência
/// origem->vinculada da transferência atômica contra concorrência.
/// </summary>
public sealed class CommandDispatcher(IServiceProvider provider) : ICommandDispatcher
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
            var handler = provider.GetRequiredService(handlerType);

            var handle = handler.GetType().GetMethod("HandleAsync",
                BindingFlags.Public | BindingFlags.Instance)!;

            Task<TResult> task;
            try
            {
                task = (Task<TResult>)handle.Invoke(handler, [command, ct])!;
            }
            catch (TargetInvocationException tie)
            {
                throw tie.InnerException ?? tie;
            }
            return await task;
        }
        finally
        {
            _gate.Release();
        }
    }
}
