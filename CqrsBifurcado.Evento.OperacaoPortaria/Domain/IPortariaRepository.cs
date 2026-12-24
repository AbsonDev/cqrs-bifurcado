namespace CqrsBifurcado.Evento.OperacaoPortaria.Domain;

public interface IPortariaRepository
{
    Task<Portaria?> GetAsync(Guid salaId, CancellationToken cancellationToken = default);
    Task SaveAsync(Portaria portaria, CancellationToken cancellationToken = default);
}
