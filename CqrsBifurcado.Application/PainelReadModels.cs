namespace CqrsBifurcado.Application;

public sealed record SenhaPainelDto(int Numero, string Prioridade, string Status, bool SlaEstourado);

public sealed record ChamadaPainelDto(int Numero, string Prioridade, string GuicheCodigo);

public sealed record PainelDto(Guid SetorId, int NaFila, IReadOnlyList<SenhaPainelDto> Proximas, ChamadaPainelDto? ChamadaAtual);

public sealed record SetorDto(Guid Id, string Nome, int Guiches, IReadOnlyList<string> Codigos);

public interface IPainelReadModel
{
    PainelDto PainelDoSetor(Guid setorId);
    IReadOnlyList<SetorDto> Setores();
}
