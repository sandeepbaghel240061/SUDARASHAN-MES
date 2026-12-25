using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.ReasonCodes;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the shared reason catalog: codes with hierarchy, contexts, severity, translations and quality
    /// rules; the recorder every module calls where a reason is asked for; Pareto analysis across modules;
    /// reasons for machine stops; import of old free-text scrap reasons. Configure <see cref="ReasonCodeOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesReasonCodes(this IServiceCollection services)
    {
        services.AddScoped<IReasonCodeCatalogService, ReasonCodeCatalogService>();
        services.AddScoped<MES.Application.Spreadsheets.IExcelImportDefinition, ReasonCodeImportDefinition>();
        services.AddScoped<IReasonAnalysisService, ReasonAnalysisService>();
        services.AddScoped<IDowntimeReasonService, DowntimeReasonService>();
        services.AddScoped<ILegacyReasonImporter, LegacyReasonImporter>();
        services.AddScoped<IReasonCodeHousekeeping, ReasonCodeHousekeeping>();
        services.Replace(ServiceDescriptor.Scoped<IReasonCodeRecorder, ReasonCodeRecorder>());
        return services;
    }

    /// <summary>Runs the archiving of old recorded reasons to the historical database in this host.</summary>
    public static IServiceCollection AddMesReasonCodeHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<ReasonCodeHousekeepingService>();
        }
        return services;
    }
}
