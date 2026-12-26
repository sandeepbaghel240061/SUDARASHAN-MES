using MES.Reporting.Datasets;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Reporting;

public static class DependencyInjection
{
    /// <summary>Registers the reporting engine with its built-in datasets and the saved report definitions.</summary>
    public static IServiceCollection AddMesReporting(this IServiceCollection services)
    {
        services.AddOptions<ReportingOptions>();
        services.AddSingleton<IReportDataset, ProductionOrderDataset>();
        services.AddSingleton<IReportDataset, MaterialLotDataset>();
        services.AddSingleton<IReportDataset, NonconformanceDataset>();
        services.AddSingleton<IReportDataset, MaintenanceWorkOrderDataset>();
        services.AddSingleton<IReportDataset, AndonCallDataset>();
        services.AddScoped<IReportDataset, ReasonEventDataset>();
        services.AddScoped<IReportDataset, MachineStateDataset>();
        services.AddScoped<IReportDataset, MachineAlarmDataset>();
        services.AddScoped<IReportDataset, InventoryMovementDataset>();
        services.AddScoped<IReportDataset, QualityMeasurementDataset>();
        services.AddScoped<ReportService>();
        services.AddScoped<IReportService>(serviceProvider => serviceProvider.GetRequiredService<ReportService>());
        services.AddScoped<IReportScheduleService, ReportScheduleService>();
        return services;
    }

    /// <summary>Sends saved reports by e-mail on their schedules. Run it in exactly one host.</summary>
    public static IServiceCollection AddMesReportDelivery(this IServiceCollection services, bool runDelivery)
    {
        if (runDelivery)
        {
            services.AddHostedService<ReportDeliveryService>();
        }
        return services;
    }
}
