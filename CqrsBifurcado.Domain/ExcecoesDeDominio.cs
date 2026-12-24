namespace CqrsBifurcado.Domain;

/// <summary>Violação de invariante/regra de negócio: 409 para o cliente.</summary>
public sealed class RegraDeNegocioException : InvalidOperationException
{
    public RegraDeNegocioException(string message) : base(message) { }
}

/// <summary>Fila vazia no momento da chamada: 204 para o cliente.</summary>
public sealed class FilaVaziaException : Exception
{
    public FilaVaziaException() : base("Fila vazia.") { }
}
