using CqrsBifurcado.Domain;

namespace CqrsBifurcado.Application;

public sealed class FilaOptions
{
    public int TimeoutChamadaSegundos { get; set; } = 30;

    /// <summary>Ordem das categorias na fila (política customizável): primeira = maior prioridade.</summary>
    public List<Categoria> CategoriaOrdem { get; set; } = new() { Categoria.Preferencial, Categoria.Normal };

    /// <summary>Tetos de SLA por categoria (nome do enum -> segundos); fallback 900.</summary>
    public Dictionary<string, int> SlaPorCategoria { get; set; } = new()
    {
        ["Normal"] = 900,
        ["Preferencial"] = 600
    };

    public int TickSegundos { get; set; } = 1;
}
