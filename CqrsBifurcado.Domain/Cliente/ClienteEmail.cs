namespace CqrsBifurcado.Domain;

/// <summary>Value Object: email do cliente (formato básico).</summary>
public sealed class ClienteEmail
{
    public string Valor { get; }

    public ClienteEmail(string valor)
    {
        var email = (valor ?? string.Empty).Trim();
        var partes = email.Split('@');
        if (partes.Length != 2 || partes[0].Length == 0 || partes[1].Length == 0 || !partes[1].Contains('.'))
            throw new InvalidOperationException("Email inválido.");

        Valor = email;
    }
}
