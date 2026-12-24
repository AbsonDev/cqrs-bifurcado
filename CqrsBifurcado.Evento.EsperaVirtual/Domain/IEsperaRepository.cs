namespace CqrsBifurcado.Evento.EsperaVirtual.Domain;

public interface IEsperaRepository
{
    Task<Espera?> GetAsync(Guid loteId, CancellationToken cancellationToken = default);
    Task SaveAsync(Espera espera, CancellationToken cancellationToken = default);
}
