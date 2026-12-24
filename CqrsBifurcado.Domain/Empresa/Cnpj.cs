namespace CqrsBifurcado.Domain;

/// <summary>Value Object: CNPJ da empresa (14 dígitos, validação básica de formato).</summary>
public sealed class Cnpj
{
    public string Valor { get; }

    public Cnpj(string valor)
    {
        var digitos = new string((valor ?? string.Empty).Where(char.IsDigit).ToArray());
        if (digitos.Length != 14)
            throw new InvalidOperationException("CNPJ inválido.");

        Valor = digitos;
    }
}
