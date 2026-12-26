using Microsoft.Extensions.DependencyInjection;

namespace MES.Operations;

public static class DependencyInjection
{
    /// <summary>Registers the operations cockpit, containment cases and the compliance (GDPR and Part 11) reports.</summary>
    public static IServiceCollection AddMesOperations(this IServiceCollection services)
    {
        services.AddScoped<ICockpitService, CockpitService>();
        services.AddScoped<IContainmentService, ContainmentService>();
        services.AddScoped<IComplianceReportService, ComplianceReportService>();
        return services;
    }
}
