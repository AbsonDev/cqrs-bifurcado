namespace CqrsBifurcado.Evento.EsperaVirtual.Domain;

public sealed class RegraEsperaException : InvalidOperationException
{
    public RegraEsperaException(string message) : base(message) { }
}
