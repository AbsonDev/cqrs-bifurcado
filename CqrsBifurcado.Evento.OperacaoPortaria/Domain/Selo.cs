namespace CqrsBifurcado.Evento.OperacaoPortaria.Domain;

/// <summary>Value Object: pulseira de reentrada do setor (Q6).</summary>
public sealed class Selo
{
    public string Setor { get; }

    public Selo(string setor)
    {
        if (string.IsNullOrWhiteSpace(setor))
            throw new InvalidOperationException("Selo inválido.");

        Setor = setor.Trim().ToUpperInvariant();
    }
}
