namespace CqrsBifurcado.Domain;

/// <summary>Value Object imutável: protege a regra "cliente é obrigatório".</summary>
public sealed record CustomerName
{
    public string Value { get; }

    public CustomerName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException("Cliente é obrigatório.");

        Value = value.Trim();
    }
}
