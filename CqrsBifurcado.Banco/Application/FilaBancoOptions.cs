namespace CqrsBifurcado.Banco.Application;

public sealed class FilaBancoOptions
{
    public int TetoSlaNormalSegundos { get; set; } = 900;
    public int TetoSlaPreferencialSegundos { get; set; } = 600;
}
