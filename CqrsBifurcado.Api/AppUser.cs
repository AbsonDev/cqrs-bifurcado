using Microsoft.AspNetCore.Identity;

namespace CqrsBifurcado.Api;

public sealed class AppUser : IdentityUser
{
    public string TenantId { get; set; } = "default";
}
