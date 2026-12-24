namespace CqrsBifurcado.Domain;

/// <summary>Contrato do domain service da fila: DI por interface, scoped por request/tenant.</summary>
public interface IFilaDeAtendimento
{
    Task<Senha?> ProximaDaFila(Guid setorId, CancellationToken ct = default);

    Task GarantirGuicheLivre(Guid guicheId, CancellationToken ct = default);

    Task GarantirLimiteTransferencias(Guid senhaId, CancellationToken ct = default);

    Task GarantirSemAgendadoDevido(Guid setorId, DateTime agora, CancellationToken ct = default);

    Task<int> ProfundidadeCadeia(Guid senhaId, CancellationToken ct = default);
}
