namespace CqrsBifurcado.Application;

public sealed record AtendenteDto(Guid Id, Guid SetorId, string Nome, Guid? GuicheId, IReadOnlyList<string> Turnos);

public interface IAtendenteReadModel
{
    IReadOnlyList<AtendenteDto> Listar(Guid? setorId);
}
