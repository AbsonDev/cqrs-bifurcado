using CqrsBifurcado.Banco.Domain;

namespace CqrsBifurcado.Banco.Domain;

/// <summary>Policy da fila do banco: preferenciais na ordem legal antes de normais; FIFO por emissão (Q2).</summary>
public sealed class FilaBanco(ISenhaBancoRepository senhas)
{
    public async Task<SenhaBanco?> ProximaDaFila(Guid setorId, CancellationToken ct = default)
    {
        var todas = await senhas.SenhasDoSetor(setorId, ct);
        var elegiveis = todas.Where(s => s.Status == SenhaBancoStatus.NaFila).ToList();

        return elegiveis
            .OrderBy(s => s.Categoria == CategoriaBanco.Normal ? 1 : 0)
            .ThenBy(s => s.Categoria)
            .ThenBy(s => s.EmitidaEm)
            .ThenBy(s => s.Numero)
            .FirstOrDefault();
    }
}
