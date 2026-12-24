using CqrsBifurcado.Domain;
using Microsoft.Extensions.Configuration;

namespace CqrsBifurcado.Application;

public interface ITenantAccessor
{
    string TenantId { get; }
}

public interface ITenantPolicyResolver
{
    FilaOptions ParaTenant();
}

/// <summary>Políticas da fila em escopo tenant: configuração Tenants:{tenant} sobrescreve o global Fila.</summary>
public sealed class TenantPolicyResolver(
    IConfiguration configuration,
    ITenantAccessor tenantAccessor) : ITenantPolicyResolver
{
    public string TenantAtual => tenantAccessor.TenantId;

    public FilaOptions ParaTenant()
    {
        var tenant = tenantAccessor.TenantId;
        var global = new FilaOptions
        {
            TimeoutChamadaSegundos = configuration.GetValue<int>("Fila:TimeoutChamadaSegundos", 30),
            CategoriaOrdem = configuration.GetValue<List<Categoria>>("Fila:CategoriaOrdem") ?? new List<Categoria> { Categoria.Preferencial, Categoria.Normal },
            SlaPorCategoria = configuration.GetSection("Fila:SlaPorCategoria").Get<Dictionary<string, int>>() ?? new Dictionary<string, int> { ["Normal"] = 900, ["Preferencial"] = 600 }
        };

        var tenantSection = configuration.GetSection($"Tenants:{tenant}");
        if (tenantSection.Exists())
        {
            var ordemSec = tenantSection.GetSection("CategoriaOrdem").Get<List<string>>();
            if (ordemSec is { Count: > 0 })
                global.CategoriaOrdem = ordemSec.Select(Enum.Parse<Categoria>).ToList();

            var slaSec = tenantSection.GetSection("SlaPorCategoria").Get<Dictionary<string, int>>();
            if (slaSec is { Count: > 0 })
                global.SlaPorCategoria = slaSec;
        }

        return global;
    }
}
