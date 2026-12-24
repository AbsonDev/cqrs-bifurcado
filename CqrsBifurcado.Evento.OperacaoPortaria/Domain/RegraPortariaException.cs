namespace CqrsBifurcado.Evento.OperacaoPortaria.Domain;

public sealed class RegraPortariaException : InvalidOperationException
{
    public RegraPortariaException(string message) : base(message) { }
}
