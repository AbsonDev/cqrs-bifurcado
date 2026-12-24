using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application;

public sealed class FilaOptions
{
    public int TimeoutChamadaSegundos { get; set; } = 30;

    /// <summary>Ordem das prioridades na fila (política customizável): primeira = maior prioridade.</summary>
    public List<Prioridade> CategoriaOrdem { get; set; } = new() { Prioridade.Preferencial, Prioridade.Normal };

    /// <summary>Tetos de SLA por prioridade (nome do valor do enum -> segundos); fallback 900.</summary>
    public Dictionary<string, int> SlaPorCategoria { get; set; } = new()
    {
        ["Normal"] = 900,
        ["Preferencial"] = 600
    };

    public int TickSegundos { get; set; } = 1;
}
