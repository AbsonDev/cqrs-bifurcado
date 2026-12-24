using System.Reflection;
using CqrsBifurcado.Api.Queries;

namespace CqrsBifurcado.Api.Dispatchers;

public interface IQueryDispatcher
{
    Task<TResult> Execute<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}

/// <summary>
/// Roteia a consulta até o handler registrado.
/// </summary>
public sealed class QueryDispatcher(IServiceProvider provider) : IQueryDispatcher
{
    public async Task<TResult> Execute<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        var handler = provider.GetRequiredService(handlerType);

        var handle = handler.GetType().GetMethod(nameof(IQueryHandler<IQuery<object>, object>.HandleAsync),
            BindingFlags.Public | BindingFlags.Instance)!;

        Task<TResult> task;
        try
        {
            task = (Task<TResult>)handle.Invoke(handler, [query, ct])!;
        }
        catch (TargetInvocationException tie)
        {
            // o handler falhou antes do primeiro await: desembrulha a exceção real
            throw tie.InnerException ?? tie;
        }
        return await task;
    }
}
