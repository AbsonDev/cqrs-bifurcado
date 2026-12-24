namespace CqrsBifurcado.Domain;

/// <summary>Entidade Guichê dentro do aggregate Setor: identidade + código de totem.</summary>
public sealed class Guiche
{
    public Guid Id { get; }
    public string Codigo { get; }

    public Guiche(Guid id, string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new InvalidOperationException("Código do guichê é obrigatório.");

        Id = id;
        Codigo = codigo.Trim().ToUpperInvariant();
    }
}
