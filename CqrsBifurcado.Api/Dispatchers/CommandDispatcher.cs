using System.Reflection;
using CqrsBifurcado.Application.Commands;

namespace CqrsBifurcado.Api.Dispatchers;

public interface ICommandDispatcher
{
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default);
}

/// <summary>Roteia o comando até o handler registrado (camada de Application).</summary>
public sealed class CommandDispatcher(IServiceProvider provider) : ICommandDispatcher
{
    public async Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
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
}
