namespace CqrsBifurcado.Domain;

/// <summary>
/// Domain Service: operação que envolve várias senhas (política da fila)
/// e não pertence naturalmente a uma única entidade.
/// </summary>
public sealed class FilaDeAtendimento(ISenhaRepository senhas)
{
    /// <summary>Política: preferenciais antes de normais; FIFO por emissão dentro da categoria.</summary>
    public async Task<Senha?> ProximaDaFila(Guid setorId, CancellationToken ct = default)
    {
        var todas = await senhas.SenhasDoSetor(setorId, ct);
        var elegiveis = todas.Where(s => s.Status == SenhaStatus.NaFila).ToList();

        return elegiveis
            .OrderBy(s => s.Categoria == Categoria.Preferencial ? 0 : 1)
            .ThenBy(s => s.EmitidaEm)
            .ThenBy(s => s.Numero)
            .FirstOrDefault();
    }

    /// <summary>Saltos de transferência até a raiz da cadeia de vinculadas (replayável).</summary>
    public async Task<int> ProfundidadeCadeia(Guid senhaId, CancellationToken ct = default)
    {
        var profundidade = 0;
        var atual = senhaId;
        var visitados = new HashSet<Guid>();

        while (true)
        {
            if (!visitados.Add(atual)) break;
            if (profundidade > 10) break;

            var senha = await senhas.GetAsync(atual, ct);
            if (senha is null || senha.VinculadaA is null) break;

            atual = senha.VinculadaA.Value;
            profundidade++;
        }

        return profundidade;
    }
}
