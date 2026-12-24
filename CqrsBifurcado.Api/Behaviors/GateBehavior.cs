using MediatR;

namespace CqrsBifurcado.Api.Behaviors;

/// <summary>
/// Gate global de commands/queries: serializa o read-modify-write entre handler e
/// event store, mantendo o fix de concorrência que vivia no dispatcher antigo
/// (ADR 0003, emenda). Comportamento compartilhado via static: uma instância
/// por tipo fechado, um semáforo só.
/// </summary>
public sealed class GateBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>, IDisposable
    where TRequest : IRequest<TResponse>
{
    private static readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await next();
        }
        finally
        {
            _gate.Release();
        }
    }

    private static int _disposed;

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
            _gate.Dispose();
    }
}
