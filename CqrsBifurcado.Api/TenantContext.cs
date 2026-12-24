using CqrsBifurcado.Application;
using CqrsBifurcado.Infrastructure;

namespace CqrsBifurcado.Api;

public sealed class TenantContext : ITenantContext, ITenantAccessor
{
    public string TenantId { get; set; } = "default";
}
