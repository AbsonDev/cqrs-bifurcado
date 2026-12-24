namespace CqrsBifurcado.Banco.Domain;

public sealed class RegraBancoException : InvalidOperationException
{
    public RegraBancoException(string message) : base(message) { }
}
