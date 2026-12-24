namespace CqrsBifurcado.Api.Queries;

/// <summary>
/// Marca uma consulta: leitura pura, sem efeitos colaterais.
/// Devolve DTOs prontos para a tela, nunca entidades de domínio.
/// </summary>
public interface IQuery<TResult>;

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
