namespace CqrsBifurcado.Domain;

/// <summary>Value Object: localização da unidade (Q3).</summary>
public sealed class Endereco
{
    public string Logradouro { get; }
    public string Numero { get; }
    public string Cidade { get; }
    public string Uf { get; }
    public string Cep { get; }

    public Endereco(string logradouro, string numero, string cidade, string uf, string cep)
    {
        if (string.IsNullOrWhiteSpace(logradouro)) throw new InvalidOperationException("Logradouro obrigatório.");
        if (string.IsNullOrWhiteSpace(cidade)) throw new InvalidOperationException("Cidade obrigatória.");
        if (string.IsNullOrWhiteSpace(uf) || uf.Trim().Length != 2) throw new InvalidOperationException("UF inválida.");
        if (string.IsNullOrWhiteSpace(cep) || cep.Trim().Length != 8 || !cep.All(char.IsDigit))
            throw new InvalidOperationException("CEP inválido.");

        Logradouro = logradouro.Trim();
        Numero = numero?.Trim() ?? string.Empty;
        Cidade = cidade.Trim();
        Uf = uf.Trim().ToUpperInvariant();
        Cep = cep.Trim();
    }
}
