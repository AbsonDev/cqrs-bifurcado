using System.Reflection;
using CqrsBifurcado.Api.Commands;

namespace CqrsBifurcado.Api.Dispatchers;

public interface ICommandDispatcher
{
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default);
}

/// <summary>
/// Roteia o comando até o handler registrado. Sem MediatR: o padrão explícito.
/// </summary>
public sealed class CommandDispatcher(IServiceProvider provider) : ICommandDispatcher
{
    public async Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        var handler = provider.GetRequiredService(handlerType);

        var handle = handler.GetType().GetMethod(nameof(ICommandHandler<ICommand<object>, object>.HandleAsync),
            BindingFlags.Public | BindingFlags.Instance)!;

        Task<TResult> task;
        try
        {
            task = (Task<TResult>)handle.Invoke(handler, [command, ct])!;
        }
        catch (TargetInvocationException tie)
        {
            // o handler falhou antes do primeiro await: desembrulha a exceção real
            throw tie.InnerException ?? tie;
        }
        return await task;
    }
}
