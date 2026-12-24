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
            CategoriaOrdem = configuration.GetValue<List<Prioridade>>("Fila:CategoriaOrdem") ?? new List<Prioridade> { Prioridade.Preferencial, Prioridade.Normal },
            SlaPorCategoria = configuration.GetSection("Fila:SlaPorCategoria").Get<Dictionary<string, int>>() ?? new Dictionary<string, int> { ["Normal"] = 900, ["Preferencial"] = 600 },
            PrecedenciaAgendadoMinutos = configuration.GetValue<int>("Fila:PrecedenciaAgendadoMinutos", 15),
            TetoAgendamentosPorHorario = configuration.GetValue<int>("Fila:TetoAgendamentosPorHorario", 5),
            CancelamentoAntecedenciaMinutos = configuration.GetValue<int>("Fila:CancelamentoAntecedenciaMinutos", 120),
            CiclosMaximosRechamadas = configuration.GetValue<int>("Fila:CiclosMaximosRechamadas", 2),
            NoShowGraceMinutos = configuration.GetValue<int>("Fila:NoShowGraceMinutos", 15)
        };

        var tenantSection = configuration.GetSection($"Tenants:{tenant}");
        if (tenantSection.Exists())
        {
            var ordemSec = tenantSection.GetSection("CategoriaOrdem").Get<List<string>>();
            if (ordemSec is { Count: > 0 })
                global.CategoriaOrdem = ordemSec.Select(Enum.Parse<Prioridade>).ToList();

            var slaSec = tenantSection.GetSection("SlaPorCategoria").Get<Dictionary<string, int>>();
            if (slaSec is { Count: > 0 })
                global.SlaPorCategoria = slaSec;

            var precSec = tenantSection.GetValue<int?>("PrecedenciaAgendadoMinutos");
            if (precSec.HasValue)
                global.PrecedenciaAgendadoMinutos = precSec.Value;

            var tetoSec = tenantSection.GetValue<int?>("TetoAgendamentosPorHorario");
            if (tetoSec.HasValue)
                global.TetoAgendamentosPorHorario = tetoSec.Value;

            var cancSec = tenantSection.GetValue<int?>("CancelamentoAntecedenciaMinutos");
            if (cancSec.HasValue)
                global.CancelamentoAntecedenciaMinutos = cancSec.Value;

            var cicSec = tenantSection.GetValue<int?>("CiclosMaximosRechamadas");
            if (cicSec.HasValue)
                global.CiclosMaximosRechamadas = cicSec.Value;
        }

        return global;
    }
}
