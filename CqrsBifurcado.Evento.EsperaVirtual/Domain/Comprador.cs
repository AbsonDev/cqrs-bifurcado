namespace CqrsBifurcado.Evento.EsperaVirtual.Domain;

/// <summary>Value Object: comprador na espera (Q2).</summary>
public sealed class Comprador
{
    public string Email { get; }

    public Comprador(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new InvalidOperationException("Email do comprador inválido.");

        Email = email.Trim();
    }
}
