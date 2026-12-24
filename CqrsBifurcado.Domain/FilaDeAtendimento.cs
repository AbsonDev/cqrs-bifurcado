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
}
