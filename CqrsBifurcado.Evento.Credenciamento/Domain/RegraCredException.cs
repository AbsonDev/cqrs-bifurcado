namespace CqrsBifurcado.Evento.Credenciamento.Domain;

public sealed class RegraCredException : InvalidOperationException
{
    public RegraCredException(string message) : base(message) { }
}
