using Microsoft.Extensions.DependencyInjection;

namespace MES.ElectronicRecords;

public static class DependencyInjection
{
    /// <summary>Registers electronic manufacturing records: designs, reports, signatures and sign-off.</summary>
    public static IServiceCollection AddMesElectronicRecords(this IServiceCollection services)
    {
        services.AddScoped<IEmrDefinitionService, EmrDefinitionService>();
        services.AddScoped<IEmrReportService, EmrReportService>();
        return services;
    }
}
