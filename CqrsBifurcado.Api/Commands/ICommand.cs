namespace CqrsBifurcado.Api.Commands;

/// <summary>
/// Marca um comando: uma intenção de mudar o estado do sistema.
/// Commands retornam pouco (ou nada) e nunca expõem dados de consulta.
/// </summary>
public interface ICommand<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
