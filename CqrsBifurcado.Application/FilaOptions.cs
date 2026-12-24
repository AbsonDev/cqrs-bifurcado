namespace CqrsBifurcado.Application;

public sealed class FilaOptions
{
    public int TimeoutChamadaSegundos { get; set; } = 30;
    public int SlaNormalSegundos { get; set; } = 900;
    public int SlaPreferencialSegundos { get; set; } = 600;
    public int TickSegundos { get; set; } = 1;
}
