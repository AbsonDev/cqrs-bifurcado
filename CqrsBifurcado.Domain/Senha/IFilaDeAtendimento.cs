namespace CqrsBifurcado.Domain;

/// <summary>Contrato do domain service da fila: DI por interface, scoped por request/tenant.</summary>
public interface IFilaDeAtendimento
{
    Task<Senha?> ProximaDaFila(Guid setorId, CancellationToken ct = default);

    Task GarantirGuicheLivre(Guid guicheId, CancellationToken ct = default);

    Task GarantirLimiteTransferencias(Guid senhaId, CancellationToken ct = default);

    Task GarantirSemAgendadoDevido(Guid setorId, DateTime agora, CancellationToken ct = default);

    Task<int> ProfundidadeCadeia(Guid senhaId, CancellationToken ct = default);

    /// <summary>Fonte única da ordem da fila: mesma política para domínio e projeções.</summary>
    IReadOnlyList<TSenha> OrdenarElegiveis<TSenha>(IEnumerable<TSenha> elegiveis) where TSenha : ISenhaOrdenavel;

    /// <summary>Número sequencial do setor: Max+1 num lugar só.</summary>
    Task<int> ProximoNumero(Guid setorId, CancellationToken ct = default);
}
