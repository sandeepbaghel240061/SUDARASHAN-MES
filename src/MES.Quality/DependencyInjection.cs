using MES.Shared.Security;
using MES.Application.Spreadsheets;
using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Quality;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the quality module: defect catalog, sampling plans, inspection plans, inspection lots, operation
    /// checkpoints (and the completion gate of production), nonconformances, CAPA / 8D, SPC and the dashboard.
    /// Configure <see cref="QualityOptions"/> in the host.
    /// </summary>
    public static IServiceCollection AddMesQuality(this IServiceCollection services)
    {
        services.AddScoped<QualityData>();
        services.AddScoped<InspectionLotFactory>();
        services.AddScoped<MeasurementReader>();
        services.AddScoped<IQualitySetupService, QualitySetupService>();
        services.AddScoped<IInspectionPlanService, InspectionPlanService>();
        services.AddScoped<IInspectionService, InspectionService>();
        services.AddScoped<CheckpointService>();
        services.AddScoped<ICheckpointService>(serviceProvider => serviceProvider.GetRequiredService<CheckpointService>());
        services.AddScoped<INonconformanceService, NonconformanceService>();
        services.AddScoped<ICorrectiveActionService, CorrectiveActionService>();
        services.AddExcelListExport<NonconformanceSummaryDto>("nonconformances", "Nonconformances", "Quality", Permissions.Quality.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<INonconformanceService>().ListAsync(page, new NonconformanceFilter(), cancellationToken));
        services.AddExcelListExport<InspectionLotSummaryDto>("inspection-lots", "Inspection lots", "Quality", Permissions.Quality.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IInspectionService>().ListAsync(page, new InspectionLotFilter(), cancellationToken));
        services.AddExcelListExport<CapaSummaryDto>("corrective-actions", "Corrective actions (CAPA)", "Quality", Permissions.Quality.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<ICorrectiveActionService>().ListAsync(page, new CapaFilter(), cancellationToken));
        services.AddExcelListExport<InspectionPlanSummaryDto>("inspection-plans", "Inspection plans", "Quality", Permissions.Quality.Read,
            (serviceProvider, page, cancellationToken) => serviceProvider.GetRequiredService<IInspectionPlanService>().ListAsync(page, new InspectionPlanFilter(null, null, null), cancellationToken));
        services.AddScoped<ISpcService, SpcService>();
        services.AddScoped<IQualityDashboardService, QualityDashboardService>();
        services.AddScoped<IQualityHousekeeping, QualityHousekeeping>();
        services.Replace(ServiceDescriptor.Scoped<IQualityInspectionRequests, InspectionRequests>());
        services.Replace(ServiceDescriptor.Scoped<IDeviationReporter, DeviationReporter>());
        services.Replace(ServiceDescriptor.Scoped<IReasonQualityActions, ReasonQualityActions>());
        services.Replace(ServiceDescriptor.Scoped<IOperationQualityGate>(
            serviceProvider => serviceProvider.GetRequiredService<CheckpointService>()));
        return services;
    }

    /// <summary>Runs the quality housekeeping (archiving of old measurements to the historical database) in this host.</summary>
    public static IServiceCollection AddMesQualityHousekeeping(this IServiceCollection services, bool runHousekeeping)
    {
        if (runHousekeeping)
        {
            services.AddHostedService<QualityHousekeepingService>();
        }
        return services;
    }
}
