using CqrsBifurcado.Infrastructure;

namespace CqrsBifurcado.Api;

public sealed class TenantContext : ITenantContext
{
    public string TenantId { get; set; } = "default";
}
