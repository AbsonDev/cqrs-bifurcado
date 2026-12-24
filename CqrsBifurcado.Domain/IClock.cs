namespace CqrsBifurcado.Domain;

/// <summary>Borda temporal do domínio: "agora" passa só por esta seam, nunca DateTime.UtcNow direto.</summary>
public interface IClock
{
    DateTime Agora();
}

/// <summary>Relógio padrão: UTC do sistema — mesmo valor de DateTime.UtcNow.</summary>
public sealed class SystemClock : IClock
{
    public static readonly SystemClock Instancia = new();

    public DateTime Agora() => DateTime.UtcNow;
}

/// <summary>Resolve o relógio: o injetado, ou o padrão quando omitido (default SystemClock UtcNow).</summary>
public static class Relogio
{
    public static DateTime AgoraDe(IClock? relogio) => (relogio ?? SystemClock.Instancia).Agora();
}
